using UnityEngine;

namespace Haunter
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        const string DesktopCrouchKeys = "SHIFT / C";
        const string DesktopSprintKeys = "R";
#else
        const string DesktopCrouchKeys = "CTRL / C";
        const string DesktopSprintKeys = "SHIFT";
#endif
        public static string CrouchKeys => TouchControls.Enabled ? "CROUCH" : DesktopCrouchKeys;
        public static string SprintKeys => TouchControls.Enabled ? "SPRINT" : DesktopSprintKeys;
        [Header("Movement")]
        public float WalkSpeed = 2.8f;
        public float CrouchSpeed = 1.35f;
        public float SprintSpeed = 4.4f;
        public float MouseSensitivity = 1.8f;
        [Header("Interaction")]
        public float PickupReach = 2.6f;
        const float PickupAssistRadius = .14f;
        const int PickupLayers = ~(1 << 9);
        public float CaneCooldown = .85f;

        public Camera ViewCamera;
        // Runtime test/input handoff; deliberately not serialized into the playable scene.
        public bool AcceptInput { get; set; } = true;
        ThrowableObject heldObject;
        public ThrowableObject HeldObject
        {
            get
            {
                if (heldObject != null && !heldObject.IsHeld) heldObject = null;
                return heldObject;
            }
            private set { heldObject = value; }
        }
        public ThrowableObject NearbyObject { get; private set; }
        public float ThrowCharge { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool ChargingThrow { get; private set; }
        public bool IsReaching => Time.unscaledTime - reachStarted < ReachAnimationDuration;
        public string TactileTarget => feltSurface && feltSurface.IsRevealed ? feltSurface.gameObject.name : echoSurfaceContact.Target;
        public float CaneReady { get { return Mathf.Clamp01((Time.time - lastTap) / CaneCooldown); } }
        TutorialDirector Tutorial => GameSession.Instance != null ? GameSession.Instance.Tutorial : null;
        internal Vector3 NominalThrowOrigin => ViewCamera.transform.position
            + ViewCamera.transform.forward * ThrowableObject.NominalReleaseDistance;
        internal Vector3 PreviewThrowVelocity => Tutorial != null && Tutorial.Stage == TutorialStage.Throw
            ? Tutorial.GetThrowVelocity() : ChargedThrowVelocity();

        internal bool TryGetSightedThrowOrigin(out Vector3 origin)
        {
            origin = Vector3.zero;
            return HeldObject != null && HeldObject.TryGetThrowReleasePosition(out origin);
        }

        internal bool TryGetThrowGuideImpact(Vector3 from, Vector3 to, out RaycastHit hit)
        {
            hit = default;
            return HeldObject != null && HeldObject.SweepFlight(from, to, out hit);
        }
        public PlayerActions AllowedActions
        {
            get
            {
                var actions = Tutorial != null ? Tutorial.Actions : PlayerActions.All;
                return GameSession.Instance?.Mode == HaunterMode.Daredevil ? actions & ~PlayerActions.Feel : actions;
            }
        }
        bool Allows(PlayerActions action) => (AllowedActions & action) != 0;

        CharacterController controller;
        [SerializeField] Transform handAnchor;
        [SerializeField] Transform cane;
        [SerializeField] Vector3 caneRestPosition;
        [SerializeField] Quaternion caneRestRotation = Quaternion.identity;
        float pitch;
        float gravityVelocity;
        float walkedDistance;
        float gait;
        float lastTap = -10f;
        float tapAnimation;
        float chargeStart;
        float currentEyeHeight = 1.62f;
        float handScale = 1f;
        const float ReachAnimationDuration = .74f;
        const float FeelRange = 1.15f;
        float reachStarted = -10f;
        float reachDepth;
        Transform reachingHand;
        TouchableSurface feltSurface;
        readonly EchoSurfaceContact echoSurfaceContact = new EchoSurfaceContact();
        Vector3 contactMove;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (ViewCamera == null) ViewCamera = GetComponentInChildren<Camera>();
            if (ViewCamera != null) Initialize(ViewCamera);
            if (cane != null) EchoMaterial.SetPersistent(cane.gameObject, true);
        }

        public void Initialize(Camera camera)
        {
            ViewCamera = camera;
            controller = GetComponent<CharacterController>();
            controller.height = 1.8f;
            controller.center = new Vector3(0f, .9f, 0f);
            controller.radius = .3f;
            controller.skinWidth = .025f;
            controller.stepOffset = .22f;
            controller.slopeLimit = 45f;
            gameObject.layer = 9;
            if (handAnchor == null && ViewCamera != null) handAnchor = ViewCamera.transform.Find("Held object anchor");
            if (handAnchor == null && ViewCamera != null)
            {
                GameObject anchor = new GameObject("Held object anchor");
                handAnchor = anchor.transform;
                handAnchor.SetParent(ViewCamera.transform, false);
                handAnchor.localPosition = new Vector3(.36f, -.3f, .65f);
            }
        }

        public void SetCane(Transform caneTransform)
        {
            cane = caneTransform;
            if (cane == null) return;
            caneRestPosition = cane.localPosition;
            caneRestRotation = cane.localRotation;
            EchoMaterial.SetPersistent(cane.gameObject, true);
        }

        void Update()
        {
            if (ViewCamera == null || GameSession.Instance == null || GameSession.Instance.State != SessionState.Playing)
            {
                ChargingThrow = false;
                ThrowCharge = 0f;
                CancelFeel();
                return;
            }
            if (AcceptInput)
            {
                if (Allows(PlayerActions.Look)) Look();
                Move();
                Interact();
            }
            AnimateHands();
        }

        void Look()
        {
            if (TouchControls.Enabled)
            {
                // Deltas are CSS pixels, independent of render resolution and frame duration.
                Vector2 drag = TouchControls.Look * .16f;
                transform.Rotate(0f, drag.x, 0f);
                pitch = Mathf.Clamp(pitch + drag.y, -82f, 82f);
                ViewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;
            transform.Rotate(0f, Input.GetAxisRaw("Mouse X") * MouseSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * MouseSensitivity, -82f, 82f);
            ViewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Ctrl + movement keys can trigger browser shortcuts such as closing the tab.
            bool crouchRequested = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.C);
            bool sprintRequested = Input.GetKey(KeyCode.R);
#else
            bool crouchRequested = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            bool sprintRequested = Input.GetKey(KeyCode.LeftShift);
#endif
            Vector2 movement = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (TouchControls.Enabled)
            {
                Vector2 stick = TouchControls.Move;
                if (stick.sqrMagnitude > 0f) movement = stick;
                crouchRequested |= TouchControls.Pressed(TouchControls.Crouch);
                sprintRequested |= TouchControls.Pressed(TouchControls.Sprint);
            }
            ApplyMovement(movement, crouchRequested, sprintRequested);
        }

        public void ApplyMovement(Vector2 moveInput, bool crouchRequested, bool sprintRequested)
        {
            if (!Allows(PlayerActions.Move) || GameSession.Instance == null || GameSession.Instance.State != SessionState.Playing) return;
            crouchRequested &= Allows(PlayerActions.Crouch);
            sprintRequested &= Allows(PlayerActions.Sprint);
            bool blockedAbove = IsCrouching && Physics.SphereCast(transform.position + Vector3.up * .9f,
                .29f, Vector3.up, out _, .6f, ~(1 << 9), QueryTriggerInteraction.Ignore);
            IsCrouching = crouchRequested || blockedAbove;
            IsSprinting = !IsCrouching && sprintRequested;
            float height = IsCrouching ? 1.15f : 1.8f;
            controller.height = height;
            controller.center = Vector3.up * height * .5f;
            if (Tutorial != null && Tutorial.RequiresCrouch && !IsCrouching) moveInput = Vector2.zero;
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            float speed = IsCrouching ? CrouchSpeed : IsSprinting ? SprintSpeed : WalkSpeed;
            Vector3 movement = (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;
            bool groundedBefore = controller.isGrounded;
            if (groundedBefore && gravityVelocity < 0f) gravityVelocity = -2f;
            gravityVelocity = Mathf.Max(gravityVelocity - 24f * Time.deltaTime, -25f);
            Vector3 oldPosition = transform.position;
            contactMove = movement;
            controller.Move((movement + Vector3.up * gravityVelocity) * Time.deltaTime);
            contactMove = Vector3.zero;
            Vector3 displacement = transform.position - oldPosition;
            displacement.y = 0f;
            float travelled = displacement.magnitude;
            if (controller.isGrounded && travelled > .000001f)
            {
                walkedDistance += travelled;
                gait += travelled * (IsCrouching ? 5f : 6.5f);
                float stride = IsCrouching ? 1f : IsSprinting ? 1.1f : .85f;
                if (walkedDistance >= stride)
                {
                    walkedDistance %= stride;
                    NoiseSystem.Emit(transform.position + Vector3.up * .04f,
                        IsCrouching ? .25f : IsSprinting ? .9f : .48f, NoiseKind.Footstep, gameObject);
                }
            }
            // Preserve partial strides across stops: short bursts of walking still make footsteps.
            currentEyeHeight = Mathf.Lerp(currentEyeHeight, IsCrouching ? 1.02f : 1.62f, Time.deltaTime * 12f);
            float bob = travelled > .001f ? Mathf.Sin(gait) * (IsCrouching ? .009f : .018f) : 0f;
            ViewCamera.transform.localPosition = new Vector3(0f, currentEyeHeight + bob, 0f);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > .45f || Vector3.Dot(contactMove, hit.normal) >= -.05f) return;
            GameSession.Instance?.Campaign?.QuietRoomIntro?.NotifyBump(hit.collider);
        }

        ThrowableObject FindPickup()
        {
            Vector3 origin = ViewCamera.transform.position;
            Vector3 forward = ViewCamera.transform.forward;
            float assistReach = PickupReach;
            if (Physics.Raycast(origin, forward, out RaycastHit directHit, PickupReach, PickupLayers, QueryTriggerInteraction.Ignore))
            {
                ThrowableObject directItem = directHit.collider.GetComponentInParent<ThrowableObject>();
                if (directItem != null && !directItem.IsHeld) return directItem;
                assistReach = directHit.distance;
            }

            if (Tutorial != null && Tutorial.Active) return null;
            if (!Physics.SphereCast(origin, PickupAssistRadius, forward, out RaycastHit nearbyHit,
                assistReach, PickupLayers, QueryTriggerInteraction.Ignore)) return null;
            ThrowableObject nearbyItem = nearbyHit.collider.GetComponentInParent<ThrowableObject>();
            if (nearbyItem == null || nearbyItem.IsHeld) return null;
            if (Physics.Linecast(origin, nearbyHit.point, out RaycastHit obstruction, PickupLayers, QueryTriggerInteraction.Ignore)
                && obstruction.collider.GetComponentInParent<ThrowableObject>() != nearbyItem) return null;
            return nearbyItem;
        }

        void Interact()
        {
            bool touch = TouchControls.Enabled;
            NearbyObject = HeldObject == null ? FindPickup() : null;
            if (touch ? TouchControls.Pressed(TouchControls.Pickup) : Input.GetKeyDown(KeyCode.E))
            {
                if (Allows(PlayerActions.Pickup) && HeldObject == null && NearbyObject != null) PickUp(NearbyObject);
                else if (Allows(PlayerActions.Exit) && GameSession.Instance.PlayerNearExit(1.9f))
                    GameSession.Instance.ReachExit();
            }
            if (touch ? TouchControls.Pressed(TouchControls.Cane) : Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(1)) TapCane();
            if (touch ? TouchControls.Pressed(TouchControls.Feel) : Input.GetKeyDown(KeyCode.G)) FeelAhead();
            if (HeldObject == null)
            {
                ChargingThrow = false;
                ThrowCharge = 0f;
                return;
            }
            if (!Allows(PlayerActions.Throw)) { CancelThrow(); return; }
            if (touch && TouchControls.Pressed(TouchControls.CancelThrow)) { CancelThrow(); return; }
            if (touch ? TouchControls.Pressed(TouchControls.Drop) : Input.GetKeyDown(KeyCode.Q))
            {
                DropHeld();
                return;
            }
            bool startThrow = touch ? !ChargingThrow && (TouchControls.Pressed(TouchControls.ThrowHeld) || TouchControls.Pressed(TouchControls.ThrowReleased)) : Input.GetMouseButtonDown(0);
            if (startThrow) { ChargingThrow = true; chargeStart = Time.unscaledTime; }
            if (ChargingThrow) ThrowCharge = Mathf.Clamp01((Time.unscaledTime - chargeStart) / .8f);
            if (ChargingThrow && (touch ? TouchControls.Pressed(TouchControls.ThrowReleased) : Input.GetMouseButtonUp(0)))
                ThrowHeld(ChargedThrowVelocity());
        }

        Vector3 ChargedThrowVelocity()
        {
            Vector3 direction = (ViewCamera.transform.forward + Vector3.up * .14f).normalized;
            return direction * Mathf.Lerp(7.2f, 15f, ThrowCharge);
        }

        public void PickUp(ThrowableObject item)
        {
            if (!Allows(PlayerActions.Pickup) || (Tutorial != null && Tutorial.Active && item != Tutorial.TargetObject)) return;
            if (item == null || HeldObject != null || item.IsHeld || handAnchor == null) return;
            handScale = 1f;
            handAnchor.localScale = Vector3.one;
            item.Pickup(handAnchor, controller);
            if (item.IsHeld)
            {
                HeldObject = item;
                AnimateHands();
            }
        }

        public void ThrowHeld(Vector3 velocity)
        {
            if (!Allows(PlayerActions.Throw)) return;
            ThrowableObject item = HeldObject;
            if (item == null) return;
            if (Tutorial != null && Tutorial.Stage == TutorialStage.Throw) velocity = Tutorial.GetThrowVelocity();
            item.Throw(velocity);
            if (!item.IsHeld) HeldObject = null;
            ChargingThrow = false;
            ThrowCharge = 0f;
            if (Tutorial != null) Tutorial.NotifyThrown(item);
        }

        public void DropHeld()
        {
            if (!Allows(PlayerActions.Drop)) return;
            ThrowableObject item = HeldObject;
            if (item == null) return;
            item.Drop();
            if (!item.IsHeld) HeldObject = null;
            ChargingThrow = false;
            ThrowCharge = 0f;
        }

        public void TapCane()
        {
            if (!Allows(PlayerActions.Cane)) return;
            if (Time.time - lastTap < CaneCooldown) return;
            lastTap = Time.time;
            tapAnimation = 1f;
            Vector3 tapPoint = transform.position + transform.forward * .7f + Vector3.up * .035f;
            // A cane cannot tap through a nearby wall.
            if (Physics.Raycast(transform.position + Vector3.up * .2f, transform.forward,
                out RaycastHit hit, .7f, ~(1 << 9), QueryTriggerInteraction.Ignore)) tapPoint = hit.point;
            NoiseSystem.Emit(tapPoint, .9f, NoiseKind.Cane, gameObject);
        }

        /// <summary>Reaches for a nearby surface without producing an echo or attracting a listener.</summary>
        public bool FeelAhead()
        {
            var session = GameSession.Instance;
            if (!session || session.State != SessionState.Playing || !Allows(PlayerActions.Feel) || !ViewCamera)
                return false;
            CancelFeel();
            reachStarted = Time.unscaledTime;
            reachDepth = .72f;
            var view = ViewCamera.transform;
            Vector3 handHeight = view.position - view.up * .26f;
            int mask = ~(1 << 9);
            if (!Physics.Raycast(view.position, view.forward, out RaycastHit hit, FeelRange, mask, QueryTriggerInteraction.Ignore)
                && !Physics.SphereCast(handHeight, .14f, view.forward, out hit, FeelRange - .14f,
                    mask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.collider.GetComponentInParent<ListenerCreature>()) return false;

            reachDepth = Mathf.Clamp(hit.distance * .62f, .32f, .72f);
            feltSurface = hit.collider.GetComponentInParent<TouchableSurface>();
            if (!feltSurface) return echoSurfaceContact.Reveal(hit);
            feltSurface.Reveal(hit.point);
            if (!feltSurface.IsRevealed) return false;
            session.Campaign.QuietRoomIntro?.NotifyTouch(hit.collider);
            return true;
        }

        void CancelFeel()
        {
            if (feltSurface) feltSurface.Hide();
            feltSurface = null;
            echoSurfaceContact.Clear();
            reachStarted = -10f;
            if (reachingHand && reachingHand.gameObject.activeSelf) reachingHand.gameObject.SetActive(false);
        }

        public void CancelThrow()
        {
            ChargingThrow = false;
            ThrowCharge = 0f;
        }

        public void EnterLevel(Vector3 position)
        {
            CancelFeel();
            if (HeldObject)
            {
                HeldObject.gameObject.SetActive(false);
                Destroy(HeldObject.gameObject);
            }
            HeldObject = null;
            NearbyObject = null;
            CancelThrow();
            controller.enabled = false;
            transform.SetPositionAndRotation(position + Vector3.up * .04f, Quaternion.identity);
            controller.height = 1.8f;
            controller.center = Vector3.up * .9f;
            controller.enabled = true;
            pitch = gravityVelocity = walkedDistance = gait = tapAnimation = 0f;
            lastTap = -10f;
            IsCrouching = IsSprinting = false;
            currentEyeHeight = 1.62f;
            ViewCamera.transform.localPosition = Vector3.up * currentEyeHeight;
            ViewCamera.transform.localRotation = Quaternion.identity;
        }

        public void GuideLookAt(Vector3 point, float blend)
        {
            if (ViewCamera == null) return;
            Vector3 direction = point - ViewCamera.transform.position;
            float horizontal = new Vector2(direction.x, direction.z).magnitude;
            if (direction.sqrMagnitude < .0001f) return;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float targetPitch = Mathf.Clamp(-Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg, -82f, 82f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), blend);
            pitch = Mathf.LerpAngle(pitch, targetPitch, blend);
            ViewCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        void AnimateHands()
        {
            AnimateReach();
            echoSurfaceContact.Draw(ViewCamera);
            tapAnimation = Mathf.Max(0f, tapAnimation - Time.deltaTime * 3.8f);
            if (cane != null)
            {
                float sweep = Mathf.Sin(tapAnimation * Mathf.PI);
                cane.localPosition = caneRestPosition + Vector3.down * sweep * .07f;
                cane.localRotation = caneRestRotation * Quaternion.Euler(sweep * -15f, sweep * 9f, 0f);
            }
            if (handAnchor != null)
            {
                float sway = Mathf.Sin(gait * .5f) * .012f;
                float windUp = Mathf.SmoothStep(0f, 1f, ThrowCharge);
                float handRight = Mathf.Min(.36f, ViewCamera.aspect * .27f);
                Vector3 offset = new Vector3(handRight + sway - windUp * .06f,
                    -.3f + windUp * .11f, .65f - windUp * .19f);
                if (HeldObject != null)
                {
                    float safeScale = GetSafeHandScale(offset, HeldObject.HoldRadius);
                    // Snap away from approaching surfaces, then ease back to the normal hand pose.
                    handScale = safeScale < handScale ? safeScale : Mathf.MoveTowards(handScale, safeScale, Time.deltaTime * 3f);
                }
                else handScale = 1f;
                // Scaling both distance and geometry preserves its apparent size in perspective.
                handAnchor.localPosition = offset * handScale;
                handAnchor.localScale = Vector3.one * handScale;
                handAnchor.localRotation = Quaternion.Euler(-44f * windUp, -22f * windUp, sway * 40f + 27f * windUp);
            }
        }

        void OnDestroy() => echoSurfaceContact.Destroy();

        void AnimateReach()
        {
            if (!IsReaching)
            {
                if (reachingHand && reachingHand.gameObject.activeSelf) reachingHand.gameObject.SetActive(false);
                return;
            }
            if (!reachingHand) BuildReachingHand();
            if (!reachingHand) return;

            float elapsed = Time.unscaledTime - reachStarted;
            float extension = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed / .18f, (ReachAnimationDuration - elapsed) / .21f));
            float side = Mathf.Min(.24f, ViewCamera.aspect * .2f);
            Vector3 pose = new Vector3(-side, Mathf.Lerp(-.39f, -.18f, extension),
                Mathf.Lerp(.37f, reachDepth, extension));
            float safeScale = GetSafeHandScale(pose, .18f);
            reachingHand.localPosition = pose * safeScale;
            reachingHand.localScale = Vector3.one * safeScale;
            reachingHand.localRotation = Quaternion.Euler(0f, 8f, Mathf.Lerp(35f, 12f, extension));
            if (!reachingHand.gameObject.activeSelf) reachingHand.gameObject.SetActive(true);
        }

        void BuildReachingHand()
        {
            var caneMesh = cane ? cane.GetComponentInChildren<Renderer>() : null;
            if (!caneMesh || !caneMesh.sharedMaterial) return;
            Material material = caneMesh.sharedMaterial;
            reachingHand = new GameObject("Reaching hand").transform;
            reachingHand.SetParent(ViewCamera.transform, false);
            PrototypeWorld.Rod("Sleeve", reachingHand, new Vector3(-.02f, -.12f, -.30f),
                new Vector3(0f, -.021f, -.05f), .038f, material, 9);
            PrototypeWorld.Primitive("Palm", PrimitiveType.Sphere, reachingHand, Vector3.zero,
                new Vector3(.126f, .071f, .151f), material, false);
            for (int i = 0; i < 4; i++)
            {
                float x = -.045f + .03f * i;
                float length = .112f + .019f * Mathf.Sin((i + 1) * Mathf.PI / 5f);
                PrototypeWorld.Rod("Finger", reachingHand, new Vector3(x, .015f, .04f),
                    new Vector3(x * 1.08f, .025f, length), .012f, material, 9);
            }
            PrototypeWorld.Rod("Thumb", reachingHand, new Vector3(.044f, -.006f, -.021f),
                new Vector3(.10f, .006f, .044f), .017f, material, 9);
            EchoMaterial.SetPersistent(reachingHand.gameObject, true);
        }

        float GetSafeHandScale(Vector3 offset, float radius)
        {
            Vector3 origin = ViewCamera.transform.position;
            Vector3 worldOffset = ViewCamera.transform.TransformDirection(offset);
            float distance = worldOffset.magnitude;
            Vector3 direction = worldOffset / distance;
            int mask = ~(1 << 9);
            float scale = 1f;
            float extent = distance + radius;
            const float margin = .035f;
            if (Physics.SphereCast(origin, radius, direction, out RaycastHit hit, distance,
                mask, QueryTriggerInteraction.Ignore))
                scale = Mathf.Min(scale, (hit.distance + radius - margin) / extent);
            // Shape casts miss initial overlaps; center rays still catch nearby thin walls.
            if (Physics.Raycast(origin, direction, out hit, extent, mask, QueryTriggerInteraction.Ignore))
                scale = Mathf.Min(scale, (hit.distance - margin) / extent);
            float forwardExtent = offset.z + radius;
            if (Physics.Raycast(origin, ViewCamera.transform.forward, out hit, forwardExtent,
                mask, QueryTriggerInteraction.Ignore))
                scale = Mathf.Min(scale, (hit.distance - margin) / forwardExtent);
            scale = Mathf.Clamp(scale, .12f, 1f);
            // A glancing wall can touch the prop's side even when its center ray is clear.
            // Find the largest collision-free scaled sphere entirely on the camera side.
            if (Physics.CheckSphere(origin + worldOffset * scale, radius * scale + .01f,
                mask, QueryTriggerInteraction.Ignore))
            {
                float lower = .12f;
                float upper = scale;
                for (int i = 0; i < 7; i++)
                {
                    float middle = (lower + upper) * .5f;
                    if (Physics.CheckSphere(origin + worldOffset * middle, radius * middle + .01f,
                        mask, QueryTriggerInteraction.Ignore)) upper = middle;
                    else lower = middle;
                }
                scale = lower;
            }
            return scale;
        }

        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
