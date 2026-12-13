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
        [Header("First person / Layer3 (L0 to L3)")]
        [SerializeField] ClarityValues[] levels = {
            new ClarityValues(1,1,-45,.35f,.25f,.06f,1,1),
            new ClarityValues(.75f,.78f,-38,.30f,.23f,.05f,.60f,1.08f),
            new ClarityValues(.45f,.50f,-28,.22f,.20f,.035f,.35f,1.18f),
            new ClarityValues(.20f,.25f,-14,.10f,.17f,.02f,.15f,1.28f)
        };
        [SerializeField, Min(.01f)] float transitionSeconds = 1.6f;
        bool FirstPerson => focusTarget && transform.IsChildOf(focusTarget);
        ClarityDoors doors;
        int target;
        float elapsed, level, startLevel, previousFog;
        Color previousSky;
        bool transitioning, overrideFog;
        ClarityValues start, blended;
        public ClarityValues Current => transitioning ? blended : levels[target];

        void Awake()
        {
            if (!Application.isPlaying || !FirstPerson) return;
            doors = gameObject.AddComponent<ClarityDoors>();
            doors.Advanced += BeginTransition;
            ClaritySound.SetLevel(0);
        }

        void OnDestroy() { if (doors) doors.Advanced -= BeginTransition; }

        void BeginTransition(int next)
        {
            if (doors && !doors.Initialized)
            {
                level = target = next;
                ClaritySound.SetLevel(level);
                return;
            }
            start = blended = Current;
            startLevel = level;
            target = next;
            elapsed = 0;
            transitioning = true;
        }

        void Update() { if (doors) StepClarity(Time.deltaTime); }

#if UNITY_EDITOR
        public void PreviewLevel(int next) => BeginTransition(next);
#endif
        public void StepClarity(float dt)
        {
            if (!transitioning) return;
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(.01f, transitionSeconds));
            float weight = t*t*t*(10 + t*(-15 + 6*t));
            blended = ClarityValues.Blend(start, levels[target], weight);
            level = Mathf.Lerp(startLevel, target, weight);
            if (doors) ClaritySound.SetLevel(level);
            transitioning = t < 1;
        }

        void OnPreCull()
        {
            if (!FirstPerson || overrideFog) return;
            previousFog = RenderSettings.fogDensity;
            previousSky = RenderSettings.ambientSkyColor;
            RenderSettings.ambientSkyColor = previousSky * Current.sky;
            RenderSettings.fogDensity = previousFog * Current.fog;
            overrideFog = true;
        }

        void OnPostRender()
        {
            if (!overrideFog) return;
            RenderSettings.fogDensity = previousFog;
            RenderSettings.ambientSkyColor = previousSky;
            overrideFog = false;
        }

        void OnEnable()
        {
            view = GetComponent<Camera>();
            view.depthTextureMode |= DepthTextureMode.Depth;
            var shader = Resources.Load<Shader>("WorldLens");
            if (shader && shader.isSupported) lens = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        void OnDisable()
        {
            OnPostRender();
            if (Application.isPlaying) Destroy(lens); else DestroyImmediate(lens);
        }
        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!lens || !gradingLut) { Graphics.Blit(source, destination); return; }
            float focus = !focusTarget || transform.IsChildOf(focusTarget) ? firstPersonFocus : Mathf.Max(1, Vector3.Dot(focusTarget.position-transform.position, transform.forward));
            lens.SetFloat("_Focus", focus);
            lens.SetFloat("_FirstPerson", FirstPerson ? 1f : 0f);
            var value = FirstPerson ? Current : new ClarityValues(1,1,-45,vignette,grain,chromaticAberration,1,1);
            lens.SetVector("_Clarity", new Vector4(value.heightFog, (100+value.saturation)/55f, value.blur, value.sky));
            lens.SetFloat("_Temperature", temperature);
            lens.SetFloat("_Phase", fixedPhase >= 0 ? fixedPhase : Time.time);
            lens.SetVector("_ViewOrigin", view.transform.position);
            lens.SetMatrix("_InvProjection", view.projectionMatrix.inverse);
            lens.SetMatrix("_CamToWorld", view.cameraToWorldMatrix);
            float sensorHeight = .024f;
            float focal = sensorHeight / (2 * Mathf.Tan(Mathf.Deg2Rad * view.fieldOfView * .5f));
            lens.SetVector("_ClipPlanes", new Vector4(view.nearClipPlane, view.farClipPlane, focal, sensorHeight));
            lens.SetVector("_HeightFog", new Vector4(baseHeight, groundDensity*value.heightFog, Mathf.Max(.01f,falloff), drift));
            lens.SetVector("_Lens", new Vector4(bloomThreshold,bloomIntensity,bloomScatter,aperture));
            lens.SetVector("_Film", new Vector4(value.vignette,vignetteSmoothness,value.grain,value.fringe));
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
