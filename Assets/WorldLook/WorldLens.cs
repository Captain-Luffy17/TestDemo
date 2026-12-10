using UnityEngine;

namespace YesterdaysMe.Art
{
    [ExecuteAlways, RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class WorldLens : MonoBehaviour
    {
        public Transform focusTarget;
        [Header("Ground fog (metres)")]
        public float baseHeight = 0, groundDensity = .35f, falloff = 8, drift = .02f;
        [Header("Lens")]
        public float aperture = 2.8f, firstPersonFocus = 5, bloomThreshold = 1.1f, bloomIntensity = .25f, bloomScatter = .6f;
        public float vignette = .35f, vignetteSmoothness = .6f, grain = .25f, chromaticAberration = .06f;
        [Range(-1,1)] public float temperature;
        public Texture3D gradingLut;
        [System.NonSerialized] public float fixedPhase = -1;
        Camera view;
        Material lens;

        void OnEnable()
        {
            view = GetComponent<Camera>();
            view.depthTextureMode |= DepthTextureMode.Depth;
            var shader = Resources.Load<Shader>("WorldLens");
            if (shader && shader.isSupported) lens = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        void OnDisable()
        {
            if (Application.isPlaying) Destroy(lens); else DestroyImmediate(lens);
        }
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!lens || !gradingLut) { Graphics.Blit(source, destination); return; }
            float focus = !focusTarget || transform.IsChildOf(focusTarget) ? firstPersonFocus : Mathf.Max(1, Vector3.Dot(focusTarget.position-transform.position, transform.forward));
            lens.SetFloat("_Focus", focus);
            lens.SetFloat("_FirstPerson", focusTarget && transform.IsChildOf(focusTarget) ? 1f : 0f);
            lens.SetFloat("_Temperature", temperature);
            lens.SetFloat("_Phase", fixedPhase >= 0 ? fixedPhase : Time.time);
            lens.SetVector("_ViewOrigin", view.transform.position);
            lens.SetMatrix("_InvProjection", view.projectionMatrix.inverse);
            lens.SetMatrix("_CamToWorld", view.cameraToWorldMatrix);
            float sensorHeight = .024f;
            float focal = sensorHeight / (2 * Mathf.Tan(Mathf.Deg2Rad * view.fieldOfView * .5f));
            lens.SetVector("_ClipPlanes", new Vector4(view.nearClipPlane, view.farClipPlane, focal, sensorHeight));
            lens.SetVector("_HeightFog", new Vector4(baseHeight, groundDensity, Mathf.Max(.01f,falloff), drift));
            lens.SetVector("_Lens", new Vector4(bloomThreshold,bloomIntensity,bloomScatter,aperture));
            lens.SetVector("_Film", new Vector4(vignette,vignetteSmoothness,grain,chromaticAberration));
            lens.SetColor("_FogTint", RenderSettings.fogColor.linear);
            lens.SetTexture("_LookLut", gradingLut);
            var bloom = RenderTexture.GetTemporary(Mathf.Max(1,source.width/4),Mathf.Max(1,source.height/4),0,RenderTextureFormat.DefaultHDR);
            var spread = RenderTexture.GetTemporary(bloom.width,bloom.height,0,RenderTextureFormat.DefaultHDR);
            try {
                bloom.filterMode = spread.filterMode = FilterMode.Bilinear;
                Graphics.Blit(source,bloom,lens,0);
                Graphics.Blit(bloom,spread,lens,1);
                lens.SetTexture("_BloomTex",spread);
                Graphics.Blit(source,destination,lens,2);
            } finally { RenderTexture.ReleaseTemporary(spread); RenderTexture.ReleaseTemporary(bloom); }
        }
    }
}
