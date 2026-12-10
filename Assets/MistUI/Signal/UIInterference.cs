using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    [DefaultExecutionOrder(-750), DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class UIInterference : MonoBehaviour
    {
        public static UIInterference Instance { get; private set; }

        [SerializeField]
        Material compositeMaterial;
        [Header("信号干扰节奏（实际秒）")]
        [SerializeField, Min(.1f)] float minimumQuietSeconds = 3f;
        [SerializeField, Min(.1f)] float maximumQuietSeconds = 6f;
        [SerializeField] Vector2 titleQuietSeconds = new Vector2(4, 9);
        [SerializeField, Min(0)] float titleBurstDelay = .25f;
        [SerializeField, Min(0)] float menuBurstDelay = .083f;
        bool bagDragging;
        public const string StrengthKey = "MistUI.SignalStrength";
        public int Strength { get; private set; }
        public int SubscriberCount => activePages.Count;
        public bool IsSubscribed(Transform root) => activePages.Contains(root);
        float Gain => Strength == 1 ? .45f : 1f;
        public void SetStrength(int value)
        {
            Strength = Mathf.Clamp(value, 0, 2);
            PlayerPrefs.SetInt(StrengthKey, Strength);
            PlayerPrefs.Save();
            CancelSchedule();
            if (isActiveAndEnabled && activePages.Count > 0) StartSignal();
        }
        readonly Vector3[] corners = new Vector3[4];
        sealed class LocalTransition
        {
            public RectTransform rect;
            public bool show;
            public Action<bool> visibility;
            public Coroutine animation;
            public float phase;
        }
        readonly List<LocalTransition> locals = new List<LocalTransition>();
        readonly Vector4[] localRects = new Vector4[12];
        readonly float[] localPhases = new float[12];

        // Call only when the requested visibility changes. Keep hit testing in the caller.
        public void Reveal(RectTransform rect, bool show, Action<bool> setVisible)
        {
            var old = locals.Find(x => x.rect == rect);
            if (old != null) {
                if (old.show == show) return;
                StopCoroutine(old.animation);
                locals.Remove(old);
            }
            if (!currentPage || !rect.IsChildOf(currentPage) || !isActiveAndEnabled || locals.Count >= localRects.Length) {
                setVisible(show);
                WriteLocalRegions();
                return;
            }
            if (show) setVisible(true);
            var item = new LocalTransition { rect = rect, show = show, visibility = setVisible };
            locals.Add(item);
            item.animation = StartCoroutine(AnimateLocal(item));
        }
        IEnumerator AnimateLocal(LocalTransition item)
        {
            yield return DissolveSignal.Play(DissolveSignal.PageSeconds, phase => {
                item.phase = item.show ? 1 - phase : phase;
                WriteLocalRegions();
            });
            item.visibility(item.show);
            locals.Remove(item);
            WriteLocalRegions();
        }
        void FinishLocalRegions()
        {
            foreach (var item in locals) {
                StopCoroutine(item.animation);
                if (item.rect) item.visibility(item.show);
            }
            locals.Clear();
            WriteLocalRegions();
        }
        void WriteLocalRegions()
        {
            if (!film) return;
            for (int i=0; i<locals.Count; i++) {
                var item = locals[i];
                item.rect.GetWorldCorners(corners);
                var lo = capture.WorldToViewportPoint(corners[0]);
                var hi = capture.WorldToViewportPoint(corners[2]);
                localRects[i] = new Vector4(lo.x, lo.y, hi.x, hi.y);
                localPhases[i] = item.phase;
            }
            if (locals.Count > 0) {
                film.SetVectorArray("_LocalRects", localRects);
                film.SetFloatArray("_LocalPhases", localPhases);
            }
            film.SetInt("_LocalCount", locals.Count);
        }
        public void SetDialoguePhase(RectTransform rect, float phase)
        {
            film.SetFloat("_DialoguePhase", phase > 0 ? 1f + phase : 0);
            if (phase <= 0) return;
            rect.GetWorldCorners(corners);
            var lo = capture.WorldToViewportPoint(corners[0]);
            var hi = capture.WorldToViewportPoint(corners[2]);
            film.SetVector("_DialogueRect", new Vector4(lo.x, lo.y, hi.x, hi.y));
        }
        public void SetPagePhase(float progress)
        {
            if (film) film.SetFloat("_PagePhase", progress < 0 ? 0 : 1 + progress);
        }
        public void SetBagDragging(bool value)
        {
            bagDragging = value;
            if (value && currentKind == MistPage.Bag) ResetSignal();
        }
        TapePausePage pausePage;
        FieldTapePage fieldPage;
        bool FieldRecording => fieldPage && MistInterface.Current && MistInterface.Current.recorder && MistInterface.Current.recorder.State == PlaybackState.Recording;
        TapePauseOption hoveredOption;
        Coroutine pageTail;
        RawImage echo;
        Material echoMaterial;
        RenderTexture echoTexture;
        Transform currentPage;
        MistPage currentKind;
        const float Beat = 1f / 12f;
        enum Effect
        {
            Wave,
            Bands,
            Split,
            Flicker,
            Bar
        }

        readonly Effect[] choices = new Effect[5];
        readonly Vector4[] bands = new Vector4[6];
        readonly HashSet<Transform> activePages = new HashSet<Transform>();
        readonly Dictionary<Transform, GameObject> artGroups = new Dictionary<Transform, GameObject>();
        System.Random random = new System.Random();
        Camera capture;
        Canvas source, output;
        RawImage screen;
        RenderTexture target;
        Material film;
        GameObject displayRoot;
        bool externalDamp, settingsDamp;
        int revision;
        Coroutine events, grain;
        static readonly int Wave = Shader.PropertyToID("_Wave"), Signal = Shader.PropertyToID("_Signal"), Bands = Shader.PropertyToID("_Bands"), BandCount = Shader.PropertyToID("_BandCount"), FilmTick = Shader.PropertyToID("_FilmTick");
        void Awake()
        {
            if (Instance && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            Strength = Mathf.Clamp(PlayerPrefs.GetInt(StrengthKey, 2), 0, 2);
            source = GetComponent<Canvas>();
            film = new Material(compositeMaterial);
            // Independent canvas: an overlay nested under a camera canvas would inherit its render mode.
            displayRoot = new GameObject("录像输出 · Signal display", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(displayRoot, gameObject.scene);
            output = displayRoot.GetComponent<Canvas>();
            output.renderMode = RenderMode.ScreenSpaceOverlay;
            output.sortingOrder = source.sortingOrder;
            var from = GetComponent<CanvasScaler>();
            var to = displayRoot.GetComponent<CanvasScaler>();
            to.uiScaleMode = from.uiScaleMode;
            to.referenceResolution = from.referenceResolution;
            to.screenMatchMode = from.screenMatchMode;
            to.matchWidthOrHeight = from.matchWidthOrHeight;
            var cameraObject = new GameObject("录像专用 UI Camera", typeof(Camera));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, gameObject.scene);
            capture = cameraObject.GetComponent<Camera>();
            // Only the UI layer at this remote position is visible inside the 2-unit frustum.
            capture.transform.position = new Vector3(0, 0, -12000);
            capture.orthographic = true;
            capture.nearClipPlane = .1f;
            capture.farClipPlane = 2f;
            capture.clearFlags = CameraClearFlags.SolidColor;
            capture.backgroundColor = Color.clear;
            capture.allowHDR = false;
            capture.allowMSAA = false;
            capture.useOcclusionCulling = false;
            capture.cullingMask = 1 << LayerMask.NameToLayer("UI");
            capture.depth = -100;
            var image = new GameObject("合成输出 · WaveDistort", typeof(RectTransform), typeof(RawImage));
            image.transform.SetParent(output.transform, false);
            screen = image.GetComponent<RawImage>();
            Stretch(screen.rectTransform);
            screen.raycastTarget = false;
            screen.material = film;
            ResizeOutput();
            source.renderMode = RenderMode.ScreenSpaceCamera;
            source.worldCamera = capture;
            source.planeDistance = 1;
            displayRoot.AddComponent<UISignalDisplay>().owner = this;
            ResetSignal();
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public void ResizeOutput()
        {
            if (!screen || !capture)
                return;
            int w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            if (target && target.width == w && target.height == h)
                return;
            var old = target;
            target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                name = "昨日 UI capture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            target.Create();
            capture.targetTexture = target;
            screen.texture = target;
            if (old)
            {
                old.Release();
                Destroy(old);
            }
        }

        public void Subscribe(Transform root)
        {
            if (!root || !root.gameObject.activeInHierarchy || !root.IsChildOf(transform) || !activePages.Add(root))
                return;
            var page = root.GetComponent<UISignalPage>();
            if (page && page.dampOnPage)
                settingsDamp = true;
            if (page && page.backgroundArt != null && page.backgroundArt.Length > 0)
            {
                if (!artGroups.TryGetValue(root, out var group))
                {
                    group = new GameObject(root.name + " · 背景", typeof(RectTransform), typeof(CanvasGroup));
                    group.transform.SetParent(output.transform, false);
                    group.transform.SetAsFirstSibling();
                    Stretch((RectTransform)group.transform);
                    foreach (var art in page.backgroundArt)
                        if (art)
                            art.SetParent(group.transform, false);
                    artGroups.Add(root, group);
                }

                group.SetActive(true);
            }

            if (page && page.staticReadout)
            {
                page.staticReadout.SetParent(output.transform, false);
                page.staticReadout.SetAsLastSibling();
                page.staticReadout.gameObject.SetActive(true);
            }
            if (isActiveAndEnabled)
                StartSignal();
        }

        public void Unsubscribe(Transform root)
        {
            if (!root || !activePages.Remove(root))
                return;
            var page = root.GetComponent<UISignalPage>();
            if (page && page.dampOnPage)
                settingsDamp = false;
            if (page && page.staticReadout) page.staticReadout.gameObject.SetActive(false);
            if (artGroups.TryGetValue(root, out var group) && group)
                group.SetActive(false);
            if (root == currentPage)
            {
                FinishLocalRegions();
                CancelSchedule();
                currentPage = null;
            }
            if (activePages.Count == 0 && grain != null)
            {
                StopCoroutine(grain);
                grain = null;
            }
        }

        // Dialogue or another modal reader can reduce intensity independently of the settings page.
        public void SetDamp(bool value)
        {
            externalDamp = value;
            if (value && film) ResetSignal();
        }

        public void SetBackgroundAlpha(Transform root, float alpha)
        {
            if (artGroups.TryGetValue(root, out var group))
                group.GetComponent<CanvasGroup>().alpha = alpha;
        }

        // Show() calls this after all eight page roots have reached their final active state.
        public void PageShown(Transform root, MistPage kind)
        {
            if (currentPage == root) return;
            CancelSchedule();
            currentPage = root;
            currentKind = kind;
            hoveredOption = null;
            bagDragging = false;
            fieldPage = kind == MistPage.Field ? root.GetComponent<FieldTapePage>() : null;
            pausePage = kind == MistPage.Pause ? root.GetComponent<TapePausePage>() : null;
            film.SetFloat("_PauseDim", pausePage ? pausePage.dim : kind == MistPage.Bag ? .5f : 0);
            film.SetFloat("_DialoguePhase", 0);
            if (isActiveAndEnabled && activePages.Contains(root)) StartSignal();
        }

        void CancelSchedule()
        {
            revision++;
            if (events != null) StopCoroutine(events);
            events = null;
            ResetSignal();
        }

        void StartSignal()
        {
            if (Strength != 0 && events == null && currentPage && activePages.Contains(currentPage))
                events = StartCoroutine(Schedule());
            if (grain == null)
                grain = StartCoroutine(FilmClock());
        }

        void OnEnable()
        {
            if (capture)
                capture.enabled = true;
            if (activePages.Count > 0)
                StartSignal();
            if (displayRoot)
                displayRoot.SetActive(true);
        }

        void OnDisable()
        {
            if (capture)
                capture.enabled = false;
            StopPageTail();
            FinishLocalRegions();
            StopAllCoroutines();
            events = grain = null;
            if (film)
                ResetSignal();
            if (displayRoot)
                displayRoot.SetActive(false);
        }

        IEnumerator FilmClock()
        {
            var wait = new WaitForSecondsRealtime(Beat);
            while (true)
            {
                if (activePages.Count > 0)
                    film.SetFloat(FilmTick, (float)(Math.Floor(Time.unscaledTimeAsDouble / Beat) % 12288));
                yield return wait;
            }
        }

        float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
        IEnumerator Schedule()
        {
            bool opening = currentKind != MistPage.Field && currentKind != MistPage.Pause && currentKind != MistPage.Bag;
            while (true)
            {
                float minimum = Mathf.Max(.1f, minimumQuietSeconds);
                float delay = opening ? (currentKind == MistPage.Title ? titleBurstDelay : menuBurstDelay)
                    : Between(minimum, Mathf.Max(minimum, maximumQuietSeconds));
                if (!opening && currentKind == MistPage.Title)
                    delay = Between(Mathf.Max(.1f, titleQuietSeconds.x), Mathf.Max(.1f, titleQuietSeconds.x, titleQuietSeconds.y));
                if (currentKind == MistPage.Bag) delay = Between(8,16);
                if (fieldPage) delay = Between(fieldPage.quietSeconds.x, fieldPage.quietSeconds.y);
                if (pausePage)
                {
                    delay = Between(pausePage.quietSeconds.x, pausePage.quietSeconds.y);
                    double last = Time.unscaledTimeAsDouble;
                    while (delay > 0 || hoveredOption)
                    {
                        yield return new WaitForSecondsRealtime(Beat);
                        double now = Time.unscaledTimeAsDouble;
                        if (!hoveredOption) delay -= (float)(now - last);
                        last = now;
                    }
                }
                else yield return new WaitForSecondsRealtime(delay);
                if (FieldRecording || bagDragging) continue;
                float roll = Between(0, 1);
                int level = roll < .70f ? 0 : roll < .95f ? 1 : 2;
                yield return PlayBurst(level, revision, opening);
                opening = false;
                ResetSignal();
            }
        }

        int SelectEffects(bool includeWave)
        {
            if (currentKind == MistPage.Bag) return 1 << (int)Effect.Wave;
            if (fieldPage) return (1 << (int)Effect.Wave) | (1 << (int)Effect.Flicker);
            for (int i = 0; i < choices.Length; i++)
                choices[i] = (Effect)i;
            int available = choices.Length;
            if (currentKind == MistPage.Title)
            {
                choices[0] = Effect.Wave;
                choices[1] = Effect.Split;
                choices[2] = Effect.Flicker;
                available = 3;
            }
            int count = random.Next(2, 4), mask = 0;
            for (int i = 0; i < count; i++)
            {
                int j = includeWave && i == 0 ? 0 : random.Next(i, available);
                var choice = choices[j];
                choices[j] = choices[i];
                choices[i] = choice;
                mask |= 1 << (int)choice;
            }

            return mask;
        }

        static bool Has(int mask, Effect e) => (mask & (1 << (int)e)) != 0;
        IEnumerator PlayBurst(int drawn, int startedRevision, bool opening)
        {
            int mask = SelectEffects(opening);
            bool bar = Has(mask, Effect.Bar), lines = Has(mask, Effect.Bands);
            float duration = Between(bar ? 2 * Beat + .012f : lines ? 2 * Beat : .15f, .4f);
            int ticks = Mathf.CeilToInt(duration / Beat);
            int lineTicks = random.Next(2, Math.Min(4, Mathf.FloorToInt(duration / Beat)) + 1);
            int barTicks = bar ? random.Next(3, Math.Min(6, ticks) + 1) : 0;
            int count = lines ? random.Next(2, 7) : 0;
            for (int i = 0; i < count; i++)
                bands[i] = new Vector4(Between(0, Mathf.Max(0, target.height - 10)), random.Next(4, 11), Gain * random.Next(3, 9) * (random.Next(2) == 0 ? -1 : 1), 0);
            film.SetVectorArray(Bands, bands);
            int blockDirection = random.Next(2) == 0 ? -1 : 1, barHeight = random.Next(2, 11);
            double start = Time.unscaledTimeAsDouble;
            int last = -1;
            float brightness = 1;
            while (startedRevision == revision && activePages.Count > 0)
            {
                float elapsed = (float)(Time.unscaledTimeAsDouble - start);
                if (elapsed >= duration || bagDragging || FieldRecording || (pausePage && hoveredOption))
                    break;
                int frame = Mathf.FloorToInt(elapsed / Beat);
                int level = Math.Max(0, drawn - (fieldPage ? 1 : 0) - ((externalDamp || settingsDamp) ? 1 : 0));
                float tail = Mathf.Clamp01((duration - elapsed) / .08f);
                if (frame != last)
                {
                    brightness = Has(mask, Effect.Flicker) ? Between(fieldPage ? .94f : .85f, 1) : 1;
                    last = frame;
                }

                float amplitude = level == 0 ? 1.5f : level == 1 ? 3 : 6, k = level == 0 ? .08f : level == 1 ? .12f : .18f, omega = level == 0 ? 25 : level == 1 ? 35 : 45;
                if (fieldPage && drawn == 0) amplitude *= .5f;
                if (externalDamp && fieldPage)
                {
                    film.SetVector(Wave, new Vector4(tail * Gain, .08f, frame * Beat * 25, 0));
                    film.SetInt(BandCount, 0);
                    film.SetVector(Signal, new Vector4(1.2f, 1, -1, 0));
                    yield return null;
                    continue;
                }
                film.SetVector(Wave, new Vector4(Has(mask, Effect.Wave) ? amplitude * tail * Gain : 0, k, frame * Beat * omega, lines && level == 2 && frame < 2 ? 10 * blockDirection * Gain : 0));
                film.SetInt(BandCount, frame < lineTicks ? count : 0);
                film.SetVector(Signal, new Vector4(1.2f + (Has(mask, Effect.Split) ? 2.3f * tail * Gain : 0), Mathf.Lerp(1,brightness,Gain), bar && frame < barTicks ? (float)frame / (barTicks - 1) : -1, barHeight));
                // Only a running event samples the display clock, so the final 80ms can contract linearly even while paused.
                yield return null;
            }
        }

        public void PauseHover(TapePauseOption option, bool inside)
        {
            if (!pausePage) return;
            if (inside) { hoveredOption = option; ResetSignal(); }
            else if (hoveredOption == option) hoveredOption = null;
        }

        // Capture only the outgoing text. The normal Show() immediately restores input and time.
        public void CapturePageTail(float duration)
        {
            if (!currentPage || !target || !isActiveAndEnabled) return;
            StopPageTail();
            Canvas.ForceUpdateCanvases();
            capture.Render();
            echoTexture = RenderTexture.GetTemporary(target.width, target.height, 0, target.format);
            Graphics.Blit(target, echoTexture);
            if (!echo)
            {
                var node = new GameObject("切页 · 横带余像", typeof(RectTransform), typeof(RawImage));
                node.transform.SetParent(output.transform, false);
                echo = node.GetComponent<RawImage>();
                Stretch(echo.rectTransform);
                echoMaterial = new Material(compositeMaterial);
                echoMaterial.SetFloat("_DrawPageTail", 1);
                echo.material = echoMaterial;
                echo.raycastTarget = false;
            }
            echo.texture = echoTexture;
            echo.gameObject.SetActive(true);
            pageTail = StartCoroutine(PlayPageTail(duration));
        }
        IEnumerator PlayPageTail(float duration)
        {
            yield return DissolveSignal.Play(duration, phase => echoMaterial.SetFloat("_TailPhase", phase));
            pageTail = null;
            ReleasePauseFrame();
        }
        void ReleasePauseFrame()
        {
            if (echo) { echo.gameObject.SetActive(false); echo.texture = null; }
            if (echoTexture) { RenderTexture.ReleaseTemporary(echoTexture); echoTexture = null; }
        }
        void StopPageTail()
        {
            if (pageTail != null) StopCoroutine(pageTail);
            pageTail = null;
            ReleasePauseFrame();
        }
        public void BeginTitleSnap()
        {
            if (currentKind != MistPage.Title) return;
            CancelSchedule();
        }

        public void SampleTitleSnap(float time)
        {
            film.SetVector(Signal, new Vector4(Mathf.Lerp(1.2f,6f,Mathf.Clamp01(time/.35f)),1,-1,0));
        }

        void ResetSignal()
        {
            film.SetFloat("_BurstGain", Gain);
            film.SetVector(Wave, Vector4.zero);
            film.SetInt(BandCount, 0);
            film.SetVector(Signal, new Vector4(1.2f, 1, -1, 0));
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;
            Instance = null;
            StopPageTail();
            if (echoMaterial) Destroy(echoMaterial);
            if (capture)
            {
                capture.targetTexture = null;
                Destroy(capture.gameObject);
            }

            if (target)
            {
                target.Release();
                Destroy(target);
            }

            if (displayRoot)
                Destroy(displayRoot);
            if (film)
                Destroy(film);
        }
    }
}
