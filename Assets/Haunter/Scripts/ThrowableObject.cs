using UnityEngine;

namespace Haunter
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ThrowableObject : MonoBehaviour
    {
        internal const float NominalReleaseDistance = .7f;
        const int ReleaseLayers = ~(1 << 9);
        const float DropDistance = .6f;
        public string DisplayName = "FOUND OBJECT";
        public bool IsHeld { get; private set; }
        public Rigidbody Body { get { EnsureComponents(); return body; } }
        public float HoldRadius { get { EnsureComponents(); return holdRadius; } }

        Rigidbody body;
        Collider[] shapeColliders;
        bool[] colliderStates;
        Collider carrierCollider;
        Camera carrierCamera;
        Transform roomParent;
        bool releasedByPlayer;
        bool ignoringCarrier;
        float lastImpact = -10f;
        float releaseTime;
        float safeRadius = .18f;
        float holdRadius = .22f;
        Vector3 originalWorldScale = Vector3.one;

        void Awake() { EnsureComponents(); }

        void EnsureComponents()
        {
            if (body != null) return;
            body = GetComponent<Rigidbody>();
            shapeColliders = GetComponentsInChildren<Collider>();
            colliderStates = new bool[shapeColliders.Length];
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 16f;
            foreach (Transform child in GetComponentsInChildren<Transform>()) child.gameObject.layer = 8;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            foreach (Collider shape in shapeColliders) if (shape.enabled) bounds.Encapsulate(shape.bounds);
            safeRadius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z), .08f, .3f);
            holdRadius = Mathf.Max(.08f, bounds.extents.magnitude + Vector3.Distance(bounds.center, transform.position));
        }

        public void Pickup(Transform anchor, Collider playerCollider)
        {
            EnsureComponents();
            if (IsHeld || anchor == null) return;
            RestoreCarrierCollision();
            // Runtime-built props may have had temporary visual colliders removed
            // after Awake. Cache only the live colliders at the point of pickup.
            shapeColliders = GetComponentsInChildren<Collider>();
            colliderStates = new bool[shapeColliders.Length];
            originalWorldScale = transform.lossyScale;
            carrierCollider = playerCollider;
            carrierCamera = anchor.GetComponentInParent<Camera>();
            roomParent = transform.parent;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            // Physics interpolation otherwise reapplies a stale world pose after the camera
            // parent moves, defeating viewmodel pullback and potentially hiding it in a wall.
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            for (int i = 0; i < shapeColliders.Length; i++)
            {
                colliderStates[i] = shapeColliders[i].enabled;
                shapeColliders[i].enabled = false;
            }
            IsHeld = true;
            transform.SetParent(anchor, true);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(-12f, -15f, -14f);
            body.position = transform.position;
            body.rotation = transform.rotation;
            EchoMaterial.SetPersistent(gameObject, true);
        }

        int impactEventId;

        public void Throw(Vector3 velocity)
        {
            if (!IsHeld) return;
            Physics.SyncTransforms();
            if (TryGetThrowReleasePosition(out Vector3 position)) Release(position, velocity);
        }

        public void Drop()
        {
            if (!IsHeld) return;
            Physics.SyncTransforms();
            if (carrierCollider == null)
            {
                Release(transform.position, Vector3.down * .35f);
                return;
            }

            Transform carrier = carrierCollider.transform;
            Vector3 origin = carrier.position + Vector3.up * (safeRadius + .25f);
            float distance = ClearReleaseDistance(origin, carrier.forward, DropDistance);
            Vector3 forward = carrier.forward * distance;
            if ((distance >= .35f && TryReleaseOffset(origin, forward, out Vector3 position))
                || TryDropAtSide(origin, carrier.right, out position)
                || TryDropAtSide(origin, -carrier.right, out position)
                || TryReleaseOffset(origin, forward, out position))
                Release(position, Vector3.down * .35f);
        }

        bool TryDropAtSide(Vector3 origin, Vector3 direction, out Vector3 position)
        {
            position = origin;
            float distance = ClearReleaseDistance(origin, direction, DropDistance);
            return distance >= .35f && TryReleaseOffset(origin, direction * distance, out position);
        }

        internal bool TryGetThrowReleasePosition(out Vector3 position)
        {
            position = transform.position;
            if (!IsHeld) return false;
            if (carrierCamera == null) return true;

            Transform view = carrierCamera.transform;
            Vector3 origin = view.position;
            Vector3 forward = view.forward;
            float distance = ClearReleaseDistance(origin, forward, NominalReleaseDistance);
            // If the release point is blocked, keep the prop on the carrier's side of the obstacle.
            return TryReleaseOffset(origin, forward * distance, out position)
                || TryReleaseOffset(origin, Vector3.zero, out position)
                || TryReleaseOffset(origin, -forward * .35f, out position)
                || TryReleaseOffset(origin, view.right * .35f, out position)
                || TryReleaseOffset(origin, -view.right * .35f, out position)
                || TryReleaseOffset(origin, Vector3.down * .4f, out position);
        }

        float ClearReleaseDistance(Vector3 origin, Vector3 direction, float distance)
        {
            if (Physics.SphereCast(origin, safeRadius, direction, out RaycastHit hit, distance,
                ReleaseLayers, QueryTriggerInteraction.Ignore)) distance = Mathf.Max(.02f, hit.distance - .04f);
            // A sphere sweep may start overlapped. Stop a center ray from crossing that surface.
            if (Physics.Raycast(origin, direction, out hit, distance, ReleaseLayers, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, hit.distance - safeRadius - .04f);
            return distance;
        }

        bool TryReleaseOffset(Vector3 origin, Vector3 offset, out Vector3 position)
        {
            position = origin + offset;
            if (Physics.CheckSphere(position, safeRadius, ReleaseLayers, QueryTriggerInteraction.Ignore)) return false;
            return offset.sqrMagnitude <= .001f || !Physics.Raycast(origin, offset.normalized, offset.magnitude,
                ReleaseLayers, QueryTriggerInteraction.Ignore);
        }

        internal bool SweepFlight(Vector3 from, Vector3 to, out RaycastHit hit)
        {
            Vector3 step = to - from;
            return Physics.SphereCast(from, safeRadius, step.normalized, out hit, step.magnitude,
                ReleaseLayers, QueryTriggerInteraction.Ignore);
        }

        void Release(Vector3 position, Vector3 velocity)
        {
            Quaternion releaseRotation = transform.rotation;
            transform.SetParent(roomParent, true);
            // Viewmodel pullback scales only its presentation; physics retains its original size.
            transform.localScale = originalWorldScale;
            transform.SetPositionAndRotation(position, releaseRotation);
            IsHeld = false;
            for (int i = 0; i < shapeColliders.Length; i++) shapeColliders[i].enabled = colliderStates[i];
            body.isKinematic = false;
            body.position = position;
            body.rotation = releaseRotation;
            Physics.SyncTransforms();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.velocity = velocity;
            impactEventId = NoiseSystem.NewEventId();
            releasedByPlayer = true;
            body.angularVelocity = Random.onUnitSphere * Random.Range(3f, 9f);
            body.WakeUp();
            releaseTime = Time.time;
            lastImpact = Time.time - .2f;
            EchoMaterial.SetPersistent(gameObject, false);
            if (carrierCollider != null)
            {
                foreach (Collider shape in shapeColliders)
                    if (shape.enabled) Physics.IgnoreCollision(shape, carrierCollider, true);
                ignoringCarrier = true;
            }
        }

        void Update()
        {
            if (!ignoringCarrier || IsHeld || Time.time - releaseTime < .2f) return;
            bool separated = true;
            if (carrierCollider != null)
                foreach (Collider shape in shapeColliders)
                    if (shape.enabled && shape.bounds.Intersects(carrierCollider.bounds)) separated = false;
            if (separated) RestoreCarrierCollision();
        }

        void RestoreCarrierCollision()
        {
            if (ignoringCarrier && carrierCollider != null && shapeColliders != null)
                foreach (Collider shape in shapeColliders)
                    if (shape != null) Physics.IgnoreCollision(shape, carrierCollider, false);
            ignoringCarrier = false;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsHeld || Time.time - lastImpact < .18f) return;
            if (GameSession.Instance != null && (GameSession.Instance.State != SessionState.Playing
                || GameSession.Instance.ElapsedSeconds < 1f)) return;
            float speed = collision.relativeVelocity.magnitude;
            if (speed < .65f) return;
            lastImpact = Time.time;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            var other = collision.collider.GetComponentInParent<ThrowableObject>();
            if (other && releasedByPlayer && !other.releasedByPlayer) other.impactEventId = impactEventId;
            if (other && other.releasedByPlayer && !releasedByPlayer) impactEventId = other.impactEventId;
            if (impactEventId == 0)
            {
                impactEventId = other && other.impactEventId > 0 ? other.impactEventId : NoiseSystem.NewEventId();
                if (other && other.impactEventId == 0) other.impactEventId = impactEventId;
            }
            NoiseSystem.Emit(point, Mathf.Clamp(.18f + speed * .1f, .28f, 1.5f), NoiseKind.Impact, gameObject, impactEventId);
        }

        void OnDestroy() { RestoreCarrierCollision(); }
    }
}
