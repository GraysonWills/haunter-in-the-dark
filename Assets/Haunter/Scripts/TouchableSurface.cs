using UnityEngine;

namespace Haunter
{
    /// <summary>Hides an obstacle from the echo renderer while retaining its physical colliders.</summary>
    [DisallowMultipleComponent]
    public sealed class TouchableSurface : MonoBehaviour
    {
        Renderer[] surfaces;
        Material material;
        MaterialPropertyBlock properties;
        float revealedUntil;

        public bool IsRevealed { get; private set; }

        void Awake()
        {
            surfaces = GetComponentsInChildren<Renderer>();
            foreach (var surface in surfaces) surface.enabled = false;
            enabled = false;
        }

        public void Reveal(Vector3 contact)
        {
            if (!material)
            {
                material = TactilePatch.CreateMaterial();
                if (!material) return;
                properties = new MaterialPropertyBlock();
                foreach (var surface in surfaces)
                {
                    var materials = surface.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = material;
                    surface.sharedMaterials = materials;
                }
            }
            revealedUntil = Time.unscaledTime + TactilePatch.RevealDuration;
            TactilePatch.SetCenter(properties, contact);
            DrawPatch(1f);
            foreach (var surface in surfaces) surface.enabled = true;
            IsRevealed = true;
            enabled = true;
        }

        public void Hide()
        {
            if (!IsRevealed) return;
            foreach (var surface in surfaces) surface.enabled = false;
            IsRevealed = false;
            enabled = false;
        }

        void Update()
        {
            float remaining = revealedUntil - Time.unscaledTime;
            if (remaining <= 0f)
            {
                Hide();
                return;
            }
            DrawPatch(TactilePatch.Strength(remaining));
        }

        void DrawPatch(float strength)
        {
            TactilePatch.SetStrength(properties, strength);
            foreach (var surface in surfaces) surface.SetPropertyBlock(properties);
        }

        void OnDestroy()
        {
            if (material) Destroy(material);
        }
    }

    /// <summary>Draws a contact patch over an ordinary object without changing its echo renderer.</summary>
    sealed class EchoSurfaceContact
    {
        Material material;
        MaterialPropertyBlock properties;
        MeshFilter[] surfaces;
        Transform target;
        Vector3 localContact;
        float revealedUntil;

        public string Target => target && Time.unscaledTime < revealedUntil ? target.name : "";

        public bool Reveal(RaycastHit hit)
        {
            Transform contact = hit.collider.transform;
            var meshes = System.Array.FindAll(contact.GetComponentsInChildren<MeshFilter>(),
                mesh => mesh.sharedMesh && mesh.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled);
            if (meshes.Length == 0) return false;
            if (!material)
            {
                material = TactilePatch.CreateMaterial(true);
                if (!material) return false;
                properties = new MaterialPropertyBlock();
            }
            surfaces = meshes;
            target = contact;
            localContact = target.InverseTransformPoint(hit.point);
            revealedUntil = Time.unscaledTime + TactilePatch.RevealDuration;
            return true;
        }

        public void Draw(Camera camera)
        {
            if (!target) return;
            float remaining = revealedUntil - Time.unscaledTime;
            if (remaining <= 0f)
            {
                Clear();
                return;
            }
            TactilePatch.SetCenter(properties, target.TransformPoint(localContact));
            TactilePatch.SetStrength(properties, TactilePatch.Strength(remaining));
            foreach (var surface in surfaces)
            {
                if (!surface || !surface.gameObject.activeInHierarchy) continue;
                var mesh = surface.sharedMesh;
                var matrix = surface.transform.localToWorldMatrix;
                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    Graphics.DrawMesh(mesh, matrix, material, surface.gameObject.layer, camera, submesh, properties,
                        UnityEngine.Rendering.ShadowCastingMode.Off, false, null, UnityEngine.Rendering.LightProbeUsage.Off);
            }
        }

        public void Clear()
        {
            target = null;
            surfaces = null;
        }

        public void Destroy()
        {
            if (material) Object.Destroy(material);
        }
    }

    static class TactilePatch
    {
        public const float RevealDuration = 1.05f;
        const float Radius = .66f;
        static readonly int Center = Shader.PropertyToID("_PatchCenter");
        static readonly int Opacity = Shader.PropertyToID("_PatchStrength");

        public static Material CreateMaterial(bool overlay = false)
        {
            var shader = Resources.Load<Shader>("TactileSurfacePatch");
            if (!shader) return null;
            var material = new Material(shader);
            if (overlay)
            {
                material.SetFloat("_PatchBlend", (float)UnityEngine.Rendering.BlendMode.One);
                material.SetFloat("_PatchDepthWrite", 0f);
                material.SetFloat("_PatchDepthOffset", -1f);
            }
            return material;
        }

        public static void SetCenter(MaterialPropertyBlock properties, Vector3 contact) =>
            properties.SetVector(Center, new Vector4(contact.x, contact.y, contact.z, Radius));

        public static void SetStrength(MaterialPropertyBlock properties, float strength) =>
            properties.SetFloat(Opacity, strength);

        public static float Strength(float remaining) => Mathf.Clamp01(remaining / .42f);
    }
}
