using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YesterdaysMe.Art;

namespace YesterdaysMe
{
    /// <summary>Owns the two-part ending presentation. All changes are visual or input locks.</summary>
    [DisallowMultipleComponent]
    public sealed class TapeEndingSequence : MonoBehaviour
    {
        [Header("Ending timing")]
        [Min(0f)] public float uiExitSeconds = .3f;
        [Min(0f)] public float silenceBeforeExtraction = .8f;
        [Min(.1f)] public float extractionSeconds = 1.6f;
        [Min(0f)] public float stillBeforeCredits = 2f;
        public KeyCode shutdownKey = KeyCode.X;
        public Color phosphor = new Color(157f/255f, 191f/255f, 180f/255f, 1f);

        bool started, shuttingDown;
        PlayerController player;
        PlayerInteractor interactor;
        MistInterface ui;
        Camera[] cameras;
        CameraState[] cameraStates;
        Light[] lights;
        LightState[] lightStates;
        AudioSource[] audioSources;
        float[] audioVolumes;
        float fogDensity, ambientIntensity, reflectionIntensity;
        Color fogColor;
        bool fogEnabled;
        Material skyboxInstance;
        float skyExposure = 1f;
        Color skyTint = Color.white;
        readonly List<WorldPiece> pieces = new List<WorldPiece>();
        readonly List<BeamOptics> beams = new List<BeamOptics>();
        readonly List<GameObject> compositeBeamOwners = new List<GameObject>();
        bool usesCompositeME;
        Canvas overlayCanvas;
        RectTransform overlayRect;
        TapeEndingLineGraphic marks;
        TextMeshProUGUI theEnd, theEndGhostA, theEndGhostB, exitPrompt, focusStatus, recStatus;
        TapeShutdownEffect shutdownEffect;
        Vector2 titleCenter;
        bool acceptingExit, exitRequested;
        WorldLens lens;
        float groundFog;
        AudioLowPassFilter ambienceLowPass;
        Rect beamScreenBounds;
        bool hasBeamBounds;

        struct CameraState { public CameraClearFlags flags; public Color color; }
        struct LightState { public float intensity; public LightShadows shadows; }
        sealed class WorldPiece
        {
            public Renderer source;
            public Renderer proxy;
            public Mesh bakedMesh;
            public MaterialPropertyBlock block;
            public float delay;
            public bool large;
            public bool hidden;
        }

        public void Begin(MistInterface interfaceRoot, PlayerController controlledPlayer, PlayerInteractor hand)
        {
            if (started) return;
            started = true;
            ui = interfaceRoot;
            player = controlledPlayer;
            interactor = hand;
            if (player) player.SetEndingInputLock(true);
            if (interactor) interactor.enabled = false;
            CaptureBeams();
            if (ui) ui.PrepareForEnding();
            FinalSceneAudio.PlayEnding(this);
            StartCoroutine(RunEnding());
        }

        IEnumerator RunEnding()
        {
            yield return WaitVisual(uiExitSeconds);
            if (ui) ui.HideAllForEnding();
            yield return WaitVisual(silenceBeforeExtraction);
            CaptureEnvironment();
            PrepareWorldPieces();
            float elapsed = 0f;
            while (elapsed < extractionSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(elapsed / extractionSeconds);
                ApplyExtraction(p);
                yield return null;
            }
            ApplyExtraction(1f);
            SetBeamPresentation(0f, 1.15f, .4f);
            // Keep the light paths alone for the full still interval before the second ending passage.
            yield return WaitVisual(stillBeforeCredits);
            BuildCreditsUI();
            yield return CreditsReveal();
            yield return Shutdown();
        }

        static IEnumerator WaitVisual(float seconds)
        {
            for(float elapsed=0;elapsed<seconds;elapsed+=Time.unscaledDeltaTime) yield return null;
        }

        void CaptureEnvironment()
        {
            cameras = FindObjectsOfType<Camera>(true);
            cameraStates = new CameraState[cameras.Length];
            for (int i = 0; i < cameras.Length; i++)
            {
                cameraStates[i] = new CameraState { flags = cameras[i].clearFlags, color = cameras[i].backgroundColor };
                
            }
            lens = EndingCamera() ? EndingCamera().GetComponent<WorldLens>() : null;
            if (lens) groundFog = lens.groundDensity;
            lights = FindObjectsOfType<Light>(true);
            lightStates = new LightState[lights.Length];
            for (int i = 0; i < lights.Length; i++)
                lightStates[i] = new LightState { intensity = lights[i].intensity, shadows = lights[i].shadows };
            audioSources = FindObjectsOfType<AudioSource>(true);
            audioVolumes = new float[audioSources.Length];
            for (int i = 0; i < audioSources.Length; i++) audioVolumes[i] = audioSources[i].volume;
            fogEnabled = RenderSettings.fog;
            fogDensity = RenderSettings.fogDensity;
            fogColor = RenderSettings.fogColor;
            ambientIntensity = RenderSettings.ambientIntensity;
            reflectionIntensity = RenderSettings.reflectionIntensity;
            skyboxInstance = RenderSettings.skybox;
            if (skyboxInstance)
            {
                skyboxInstance = new Material(skyboxInstance) { hideFlags = HideFlags.DontSave };
                if (skyboxInstance.HasProperty("_Exposure")) skyExposure = skyboxInstance.GetFloat("_Exposure");
                if (skyboxInstance.HasProperty("_Tint")) skyTint = skyboxInstance.GetColor("_Tint");
                RenderSettings.skybox = skyboxInstance;
            }
        }

        void PrepareWorldPieces()
        {
            Shader dissolve = Resources.Load<Shader>("EndingDissolve");
            var playerRoot = player ? player.transform : null;
            foreach (Renderer renderer in FindObjectsOfType<Renderer>(true))
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (renderer.GetComponentInParent<BeamOptics>()) continue;
                if (renderer.GetComponentInParent<Canvas>() || renderer.GetComponentInParent<UIInterference>()) continue;

                bool isPlayer = playerRoot && (renderer.transform == playerRoot || renderer.transform.IsChildOf(playerRoot));
                bool isTinyRenderer = renderer is ParticleSystemRenderer;
                string name = renderer.name.ToLowerInvariant();
                Bounds bounds = renderer.bounds;
                float volume = bounds.size.x * bounds.size.y * bounds.size.z;
                bool clutter = name.Contains("rail") || name.Contains("rubble") || name.Contains("debris") || name.Contains("blob") || name.Contains("gravel");
                bool large = !clutter && (isPlayer || (!isTinyRenderer && (volume >= .18f || bounds.size.y >= .6f ||
                    name.Contains("ground") || name.Contains("floor") || name.Contains("tower") ||
                    name.Contains("bridge") || name.Contains("platform") || name.Contains("building") || name.Contains("wall"))));
                var piece = new WorldPiece { source = renderer, large = large, delay = large ? UnityEngine.Random.Range(0f, .4f) : .3f };
                Mesh mesh = null;
                if (large && renderer is SkinnedMeshRenderer skinned)
                {
                    piece.bakedMesh = new Mesh { name = renderer.name + " · ending snapshot", hideFlags = HideFlags.DontSave };
                    skinned.BakeMesh(piece.bakedMesh);
                    mesh = piece.bakedMesh;
                }
                else if (renderer is MeshRenderer)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter) mesh = filter.sharedMesh;
                }
                if (large && dissolve && mesh) piece.proxy = CreateProxy(renderer, mesh, dissolve);
                pieces.Add(piece);
            }
        }

        Renderer CreateProxy(Renderer source, Mesh mesh, Shader shader)
        {
            var go = new GameObject(source.name + " · ending visual");
            go.hideFlags = HideFlags.DontSave;
            go.SetActive(false);
            go.transform.SetParent(source.transform.parent, false);
            go.transform.localPosition = source.transform.localPosition;
            go.transform.localRotation = source.transform.localRotation;
            go.transform.localScale = source.transform.localScale;
            go.layer = source.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var proxy = go.AddComponent<MeshRenderer>();
            proxy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            proxy.receiveShadows = false;
            var sourceMaterials = source.sharedMaterials;
            var renderMaterials = new Material[Mathf.Max(1, mesh.subMeshCount)];
            for (int i = 0; i < renderMaterials.Length; i++)
            {
                Material original = sourceMaterials.Length > 0 ? sourceMaterials[Mathf.Min(i, sourceMaterials.Length - 1)] : null;
                var m = new Material(shader) { hideFlags = HideFlags.DontSave, name = source.name + " · dissolve" };
                if (original)
                {
                    Texture texture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") :
                        (original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null);
                    Color tint = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") :
                        (original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white);
                    if (texture) m.SetTexture("_MainTex", texture);
                    m.SetColor("_Color", tint);
                }
                renderMaterials[i] = m;
            }
            proxy.sharedMaterials = renderMaterials;
            return proxy;
        }

        void CaptureBeams()
        {
            beams.Clear();
            foreach (var beam in FindObjectsOfType<BeamOptics>(true))
            {
                if (!beam || !beam.TryGetPathBounds(out _)) continue;
                beams.Add(beam);
                beam.SetEndingPresentation(0f, 1f, 1f);
            }
            var cam = EndingCamera();
            // The current level has no live optical path at the exit. Preserve the puzzle state,
            // but give the ending a stable, explicitly visual-only ME made from the same ribbon shader.
            if (beams.Count == 0 && cam)
            {
                CreateCompositeME(cam);
                foreach (var beam in beams) beam.SetEndingPresentation(0f, 1f, 1f);
            }
            if (cam && beams.Count > 0)
            {
                beams[0].TryGetPathBounds(out var world);
                foreach (var beam in beams) if (beam.TryGetPathBounds(out var b)) world.Encapsulate(b);
                // The letters are laid out across X and depth. Looking from above and in front
                // retains the vertical component of the folded mirror path.
                cam.orthographic = true;
                Vector3 right = cam.transform.right, up = cam.transform.up;
                Vector3 e = world.extents;
                float projectedWidth = Mathf.Abs(right.x)*e.x + Mathf.Abs(right.y)*e.y + Mathf.Abs(right.z)*e.z;
                float projectedHeight = Mathf.Abs(up.x)*e.x + Mathf.Abs(up.y)*e.y + Mathf.Abs(up.z)*e.z;
                cam.orthographicSize = Mathf.Max(1, Mathf.Max(projectedHeight, projectedWidth/cam.aspect)*1.26f);
                cam.transform.position = world.center - cam.transform.forward * (world.size.magnitude + 5);
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 2 * world.size.magnitude + 10);
            }
            RefreshBeamBounds();
        }

        void CreateCompositeME(Camera camera)
        {
            usesCompositeME = true;
            Vector3 center = camera.transform.position + camera.transform.forward * 6f;
            Vector3 right = camera.transform.right;
            Vector3 up = camera.transform.up;
            const float bottom = -1.25f;
            const float top = 1.25f;
            Vector3 At(float x, float y) => center + right * x + up * y;
            var paths = new List<Vector3[]>
            {
                // M: one continuous route with the same turns and ribbon width as the live beam renderer.
                new[] { At(-2.55f, bottom), At(-2.55f, top), At(-1.35f, bottom), At(-.15f, top), At(-.15f, bottom) },
                // E: stem plus three separate optical strokes, with no gameplay receiver or collider.
                new[] { At(.45f, bottom), At(.45f, top) },
                new[] { At(.45f, top), At(2.55f, top) },
                new[] { At(.45f, 0f), At(2.18f, 0f) },
                new[] { At(.45f, bottom), At(2.55f, bottom) }
            };

            for (int i = 0; i < paths.Count; i++)
            {
                var owner = new GameObject($"终局合成 ME · 纯视觉光路 {i + 1}");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner, gameObject.scene);
                var emitter = owner.AddComponent<LightBeamEmitter>();
                emitter.enabled = false; // Keep this owner only so BeamOptics retains its visual path.
                var optics = BeamOptics.Create(emitter);
                var points = new List<Vector3>(paths[i]);
                optics.Show(points, points[0], null, Vector3.zero, false);
                beams.Add(optics);
                compositeBeamOwners.Add(owner);
            }
        }

        Camera EndingCamera()
        {
            if (player && player.EndingOverviewCamera) return player.EndingOverviewCamera;
            if (cameras != null)
                foreach (var c in cameras) if (c && c.enabled && c.CompareTag("MainCamera")) return c;
            return Camera.main;
        }

        void RefreshBeamBounds()
        {
            hasBeamBounds = false;
            Camera camera = EndingCamera();
            if (!camera) return;
            foreach (var beam in beams)
            {
                if (!beam || !beam.TryGetScreenPathBounds(camera, out var pathBounds)) continue;
                if (!hasBeamBounds) { beamScreenBounds = pathBounds; hasBeamBounds = true; }
                else {
                    float xMin = Mathf.Min(beamScreenBounds.xMin, pathBounds.xMin);
                    float yMin = Mathf.Min(beamScreenBounds.yMin, pathBounds.yMin);
                    float xMax = Mathf.Max(beamScreenBounds.xMax, pathBounds.xMax);
                    float yMax = Mathf.Max(beamScreenBounds.yMax, pathBounds.yMax);
                    beamScreenBounds = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
                }
            }
        }

        void ApplyExtraction(float progress)
        {
            float t = Mathf.Clamp01(progress);
            RenderSettings.ambientIntensity = Mathf.Lerp(ambientIntensity, 0f, t);
            RenderSettings.reflectionIntensity = Mathf.Lerp(reflectionIntensity, 0f, t);
            RenderSettings.fog = fogEnabled;
            float fogProgress = Mathf.Clamp01(t / .75f);
            float faintFog = fogDensity * .025f;
            RenderSettings.fogDensity = fogProgress < 1f
                ? Mathf.Lerp(fogDensity, faintFog, fogProgress)
                : Mathf.Lerp(faintFog, 0f, Mathf.Clamp01((t - .75f) / .25f));
            RenderSettings.fogColor = Color.Lerp(fogColor, new Color(.02f, .027f, .027f, 1), t);
            if (skyboxInstance)
            {
                if (skyboxInstance.HasProperty("_EndingBlack")) skyboxInstance.SetFloat("_EndingBlack", Mathf.Clamp01(t * 2));
                if (skyboxInstance.HasProperty("_Tint")) skyboxInstance.SetColor("_Tint", Color.Lerp(skyTint, new Color(.02f, .027f, .027f), Mathf.Clamp01(t / .5f)));
                if (skyboxInstance.HasProperty("_Exposure")) skyboxInstance.SetFloat("_Exposure", Mathf.Lerp(skyExposure, 0f, Mathf.Clamp01(t / .5f)));
            }
            if (lens) { lens.groundDensity = groundFog * (1 - fogProgress * .975f) * (1 - Mathf.Clamp01((t - .75f) * 4)); if (t >= 1) lens.enabled = false; }
            if (t >= 1) RenderSettings.fog = false;
            foreach (var l in lights)
            {
                if (!l) continue;
                l.shadows = LightShadows.None;
                l.intensity = Mathf.Lerp(lightStates[Array.IndexOf(lights, l)].intensity, 0f, t);
            }
            foreach (var c in cameras)
            {
                if (!c) continue;
                c.backgroundColor = Color.Lerp(cameraStates[Array.IndexOf(cameras, c)].color, new Color(.02f, .027f, .027f, 1), t);
                if (t >= .99f) c.clearFlags = CameraClearFlags.SolidColor;
            }
            for (int i = 0; i < audioSources.Length; i++)
            {
                if (!audioSources[i]) continue;
                bool ambience = audioSources[i].name.ToLowerInvariant().Contains("ambience");
                float target = ambience ? .001f : 0f;
                audioSources[i].volume = audioVolumes[i] * Mathf.Pow(.001f, t);
                if (ambience)
                {
                    ambienceLowPass = audioSources[i].GetComponent<AudioLowPassFilter>();
                    if (!ambienceLowPass) ambienceLowPass = audioSources[i].gameObject.AddComponent<AudioLowPassFilter>();
                    ambienceLowPass.cutoffFrequency = Mathf.Lerp(22000f, 80f, t);
                }
            }
            foreach (var piece in pieces)
            {
                if (!piece.source || piece.hidden) continue;
                if (!piece.large)
                {
                    if (t >= piece.delay / extractionSeconds) { piece.source.enabled = false; piece.hidden = true; }
                    continue;
                }
                float local = Mathf.Clamp01((t * extractionSeconds - piece.delay) / Mathf.Max(.01f, extractionSeconds - piece.delay));
                if (piece.proxy)
                {
                    if (local <= 0) continue;
                    piece.source.enabled = false;
                    piece.proxy.gameObject.SetActive(true);
                    piece.block ??= new MaterialPropertyBlock();
                    piece.block.SetFloat("_Progress", local);
                    piece.proxy.SetPropertyBlock(piece.block);
                }
                if (local >= 1f)
                {
                    piece.source.enabled = false;
                    if (piece.proxy) piece.proxy.gameObject.SetActive(false);
                    piece.hidden = true;
                }
            }
        }

        void SetBeamPresentation(float dissolve, float boost, float speed)
        {
            foreach (var beam in beams) if (beam) beam.SetEndingPresentation(dissolve, boost, speed);
        }

        void BuildCreditsUI()
        {
            overlayCanvas = new GameObject("片尾测量层", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = short.MaxValue;
            var scaler = overlayCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            overlayRect = (RectTransform)overlayCanvas.transform;
            marks = CreateGraphic<TapeEndingLineGraphic>(overlayRect, "断续测量线");
            theEnd = CreateLabel("THE END", 24, Vector2.one*.5f, TextAlignmentOptions.Center, 0);
            theEndGhostA = CreateLabel("THE END", 24, Vector2.one*.5f, TextAlignmentOptions.Center, 0);
            theEndGhostB = CreateLabel("THE END", 24, Vector2.one*.5f, TextAlignmentOptions.Center, 0);
            exitPrompt = CreateLabel("[ X ] 结束", 13, new Vector2(.5f,.04f), TextAlignmentOptions.Center, 0);
            focusStatus = CreateLabel("FOCUS LOCKED", 9, new Vector2(.035f,.035f), TextAlignmentOptions.BottomLeft, 0);
            recStatus = CreateLabel("REC ●  00:04:17", 9, new Vector2(.965f,.035f), TextAlignmentOptions.BottomRight, 0);
            PlaceAt(focusStatus, new Vector2(.035f,.035f), Vector2.zero);
            PlaceAt(recStatus, new Vector2(.965f,.035f), Vector2.right);
            Canvas.ForceUpdateCanvases();
            Vector2 size = overlayRect.rect.size;
            var cam = EndingCamera();
            Rect me = hasBeamBounds ? Rect.MinMaxRect(beamScreenBounds.xMin*size.x/cam.pixelWidth, beamScreenBounds.yMin*size.y/cam.pixelHeight,
                beamScreenBounds.xMax*size.x/cam.pixelWidth, beamScreenBounds.yMax*size.y/cam.pixelHeight) : new Rect(size*.5f, Vector2.zero);
            titleCenter = me.center - size*.5f;
            marks.SetFrame(me, size);
            foreach (var label in new[]{theEnd, theEndGhostA, theEndGhostB})
                label.fontSize *= size.x*.12f / Mathf.Max(1,label.GetPreferredValues("THE END").x);
        }

        TextMeshProUGUI CreateLabel(string value, float size, Vector2 pivot, TextAlignmentOptions align, float alpha)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(overlayRect, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.sizeDelta = new Vector2(700, 50);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (ui && ui.view && ui.view.font) text.font = ui.view.font;
            text.enableWordWrapping = false;
            text.raycastTarget = false;
            text.text = value;
            text.fontSize = size;
            text.alignment = align;
            text.color = new Color(phosphor.r, phosphor.g, phosphor.b, alpha);
            return text;
        }

        T CreateGraphic<T>(Transform parent, string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.GetComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        IEnumerator CreditsReveal()
        {
            float elapsed = 0;
            int previous = -1;
            while (!exitRequested)
            {
                int frame = Mathf.FloorToInt(elapsed*12);
                if (frame != previous)
                {
                    previous = frame;
                    float tick = frame/12f;
                    marks.Reveal(tick, tick < 1 ? 0 : frame == 12 ? 1.23f : 1, Mathf.Clamp01((tick-1.6f)/.4f));
                    if (tick >= 2.1f)
                    {
                        focusStatus.color = Alpha(phosphor,.35f);
                        recStatus.color = Alpha(phosphor,.4f);
                        recStatus.text = (Mathf.FloorToInt((tick-2.1f)/.6f)%2 == 0) ? "REC ●  00:04:17" : "REC <alpha=#00>●<alpha=#FF>  00:04:17";
                    }
                    float transition = tick - 3;
                    float beamP = transition < 3 ? 0 : Mathf.Clamp01((transition-3)/1.4f);
                    SetBeamPresentation(beamP, transition >= 3 ? 1.15f : 1f, transition >= 3 ? .4f : 1f);
                    if (transition >= .55f)
                    {
                        float form = Mathf.Clamp01((transition-.55f)/.6f);
                        float separation = Mathf.Lerp(6,1,form);
                        Vector2 center = titleCenter + Vector2.right * (form >= 1 ? frame%2==0?-1:1 : 0);
                        Vector3 scale = new Vector3(Mathf.Lerp(3,1,form),1,1);
                        theEnd.rectTransform.anchoredPosition = center;
                        theEndGhostA.rectTransform.anchoredPosition = center + Vector2.right * separation;
                        theEndGhostB.rectTransform.anchoredPosition = center - Vector2.right * separation;
                        theEnd.transform.localScale = theEndGhostA.transform.localScale = theEndGhostB.transform.localScale = scale;
                        theEnd.color = Alpha(phosphor, Mathf.Lerp(.3f,.65f,form));
                        theEndGhostA.color = new Color(phosphor.r,0,0,.12f);
                        theEndGhostB.color = new Color(0,0,phosphor.b,.12f);
                    }
                    if (transition >= 3.2f)
                    {
                        acceptingExit = true;
                        exitPrompt.color = Alpha(phosphor, Mathf.FloorToInt((transition-3.2f)/.7f)%2 == 0 ? .78f : .40f);
                    }
                }
                if (Input.GetKeyDown(shutdownKey)) RequestShutdown();
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
        }

        public void RequestShutdown() { if (acceptingExit) exitRequested = true; }

        void PlaceAt(TextMeshProUGUI label, Vector2 anchor, Vector2 pivot)
        {
            if (!label) return;
            var rt=label.rectTransform;rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot;
            rt.anchoredPosition=Vector2.zero;
        }

        static Color Alpha(Color c,float a){c.a=a;return c;}

        IEnumerator Shutdown()
        {
            if (shuttingDown) yield break;
            shuttingDown=true;
            UIAudio.PlayShutdown();
            shutdownEffect = overlayCanvas.gameObject.AddComponent<TapeShutdownEffect>();
            yield return shutdownEffect.Play();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }

        void OnDestroy()
        {
            foreach (var piece in pieces)
            {
                if (piece.proxy)
                {
                    foreach (var material in piece.proxy.sharedMaterials) if (material) Destroy(material);
                    Destroy(piece.proxy.gameObject);
                }
                if (piece.bakedMesh) Destroy(piece.bakedMesh);
            }
            if (overlayCanvas) Destroy(overlayCanvas.gameObject);
            if (skyboxInstance) Destroy(skyboxInstance);
            foreach (var owner in compositeBeamOwners) if (owner) Destroy(owner);
        }
    }

    public sealed class TapeEndingLineGraphic : MaskableGraphic
    {
        readonly List<(Vector2 a, Vector2 b, float width, Color color)> lines = new List<(Vector2,Vector2,float,Color)>();
        readonly List<(Vector2 a, Vector2 b,float at)> ticks = new List<(Vector2,Vector2,float)>();
        float time,reticle,level;
        Vector2 lo,hi;
        public void SetFrame(Rect frame, Vector2 canvasSize)
        {
            lo = frame.min-canvasSize*.5f;
            hi = frame.max-canvasSize*.5f;
            var rand = new System.Random(417);
            var pending = new List<(Vector2 a,Vector2 b,float rank)>();
            for (int side=0;side<4;side++)
            {
                int count=side==0?7:side==1?5:3;
                for(int i=0;i<count;i++)
                {
                    float f=(i+1f+(float)(rand.NextDouble()-.5)*.3f)/(count+1);
                    float x=Mathf.Lerp(lo.x,hi.x,f), y=Mathf.Lerp(lo.y,hi.y,f);
                    Vector2 offset=frame.size*.08f;
                    Vector2 normal=side==0?Vector2.up:side==1?Vector2.down:side==2?Vector2.left:Vector2.right;
                    Vector2 a=side<2?new Vector2(x,side==0?hi.y+offset.y:lo.y-offset.y):new Vector2(side==2?lo.x-offset.x:hi.x+offset.x,y);
                    pending.Add((a,a+normal*rand.Next(4,11),Mathf.Abs(f-.5f)+(float)rand.NextDouble()*.01f));
                }
            }
            pending.Sort((a,b)=>b.rank.CompareTo(a.rank));
            ticks.Clear();
            float at=0;
            foreach(var tick in pending){ticks.Add((tick.a,tick.b,at));at+=rand.Next(40,121)*.001f;}
            SetVerticesDirty();
        }
        public void Reveal(float elapsed,float cross,float horizon)
        {
            if(time==elapsed && reticle==cross && level==horizon)return;
            time=elapsed;reticle=cross;level=horizon;SetVerticesDirty();
        }
        void BuildLines()
        {
            lines.Clear();
            Color c=new Color(157f/255,191f/255,180f/255,.32f);
            foreach(var tick in ticks) if(time>=tick.at)Add(tick.a,tick.b,1,c);
            Vector2 mid=(lo+hi)*.5f;
            if(reticle>0)foreach(var axis in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right})
                Add(mid+axis*8,mid+axis*18,1,AlphaColor(c,.32f*reticle));
            if(level>0){
                float y=lo.y-(hi.y-lo.y)*.06f, x=Mathf.Lerp(lo.x,hi.x,level);
                Add(new Vector2(lo.x,y),new Vector2(Mathf.Min(x,mid.x-6),y),1,c);
                if(x>=mid.x-6)Add(new Vector2(mid.x-6,y-1),new Vector2(mid.x-6,y+2),1,c);
                if(x>=mid.x+6){Add(new Vector2(mid.x+6,y-1),new Vector2(mid.x+6,y+2),1,c);Add(new Vector2(mid.x+6,y),new Vector2(x,y),1,c);}
            }
        }
        void Add(Vector2 a,Vector2 b,float w,Color c)=>lines.Add((a,b,w,c));
        static Color AlphaColor(Color c,float a){c.a=a;return c;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            BuildLines();
            vh.Clear();
            foreach(var line in lines)
            {
                Vector2 d=(line.b-line.a).normalized;Vector2 n=new Vector2(-d.y,d.x)*line.width*.5f;int s=vh.currentVertCount;
                UIVertex v=UIVertex.simpleVert;v.color=line.color;
                v.position=line.a-n;vh.AddVert(v);v.position=line.a+n;vh.AddVert(v);v.position=line.b+n;vh.AddVert(v);v.position=line.b-n;vh.AddVert(v);
                vh.AddTriangle(s,s+1,s+2);vh.AddTriangle(s,s+2,s+3);
            }
        }
    }
}
