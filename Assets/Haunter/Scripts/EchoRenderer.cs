using UnityEngine;

namespace Haunter
{
    [RequireComponent(typeof(Camera))]
    public sealed class EchoRenderer : MonoBehaviour
    {
        static readonly int RedVision = Shader.PropertyToID("_HaunterRedVision");
        public Shader OutlineShader;
        [Range(.5f, 3f)] public float LineWidth = 1.15f;
        [Range(.1f, 2f)] public float Brightness = 1.2f;
        Material composite;
        HaunterMode? mode;
        float previousVision;
        bool visionApplied;

        // The optional developer camera follows the same session mode as the player camera.
        bool Sighted => (mode ?? (GameSession.Instance ? GameSession.Instance.Mode : HaunterMode.Classic)) == HaunterMode.Daredevil;

        public void ConfigureMode(HaunterMode next) => mode = next;

        void OnEnable()
        {
            var view = GetComponent<Camera>();
            view.depthTextureMode |= DepthTextureMode.DepthNormals;
            view.backgroundColor = Color.black;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.allowHDR = false;
            view.allowMSAA = false;
        }

        void OnPreRender()
        {
            previousVision = Shader.GetGlobalFloat(RedVision);
            Shader.SetGlobalFloat(RedVision, Sighted ? 1f : 0f);
            visionApplied = true;
        }

        void OnPostRender() => RestoreVision();

        void RestoreVision()
        {
            if (!visionApplied) return;
            Shader.SetGlobalFloat(RedVision, previousVision);
            visionApplied = false;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // In red vision the source already contains the scene's final colors.
            if (Sighted) { Graphics.Blit(source, destination); return; }
            if (!OutlineShader) OutlineShader = Shader.Find("Hidden/Haunter/OutlineComposite");
            if (!composite && OutlineShader) composite = new Material(OutlineShader) { hideFlags = HideFlags.HideAndDontSave };
            if (!composite) { Graphics.Blit(source, destination); return; }
            composite.SetFloat("_LineWidth", LineWidth);
            composite.SetFloat("_Brightness", Brightness);
            Graphics.Blit(source, destination, composite);
        }

        void OnDisable()
        {
            RestoreVision();
            if (!composite) return;
            if (Application.isPlaying) Destroy(composite); else DestroyImmediate(composite);
        }
    }

    public static class EchoMaterial
    {
        public static void SetPersistent(GameObject root, bool persistent)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_AlwaysVisible", persistent ? 1f : 0f);
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
