using UnityEngine;

namespace YesterdaysMe
{
    /// <summary>Temporary camera image effect used only during a signal-loss sequence.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SignalLostGrade : MonoBehaviour
    {
        static readonly int ElapsedId = Shader.PropertyToID("_Elapsed");
        static readonly int CoverId = Shader.PropertyToID("_Cover");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int DesaturationId = Shader.PropertyToID("_Desaturation");
        static readonly int SnowId = Shader.PropertyToID("_Snow");
        static readonly int ReconnectId = Shader.PropertyToID("_Reconnect");
        Material material;
        float elapsed, cover, exposure = 1f, desaturation, snow, reconnect;
        bool effectActive;

        void OnEnable()
        {
            var shader = Resources.Load<Shader>("SignalLostCRT");
            if (!shader) shader = Shader.Find("Yesterday/Signal Lost CRT");
            if (shader) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Configure(float time, float coverAmount, float brightness, float desaturate,
            float staticAmount, float reconnectProgress = 0f)
        {
            effectActive = true;
            elapsed = time;
            cover = coverAmount;
            exposure = brightness;
            desaturation = desaturate;
            snow = staticAmount;
            reconnect = reconnectProgress;
        }

        public void ResetEffect()
        {
            effectActive = false;
            elapsed = cover = desaturation = snow = reconnect = 0f;
            exposure = 1f;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // The CRT shader includes a moving scan warp even at zero cover. Bypass it
            // completely outside the death/reconnect sequence to prevent a lingering ripple.
            if (!effectActive || !material) { Graphics.Blit(source, destination); return; }
            material.SetFloat(ElapsedId, elapsed);
            material.SetFloat(CoverId, cover);
            material.SetFloat(ExposureId, exposure);
            material.SetFloat(DesaturationId, desaturation);
            material.SetFloat(SnowId, snow);
            material.SetFloat(ReconnectId, reconnect);
            Graphics.Blit(source, destination, material);
        }

        void OnDestroy() { if (material) Destroy(material); }
    }
}
