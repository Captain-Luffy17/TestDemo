using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YesterdaysMe
{
    /// <summary>Player fall handling and the one shot "signal lost" recovery sequence.</summary>
    [DisallowMultipleComponent]
    public sealed class SignalLostDeath : MonoBehaviour
    {
        public static SignalLostDeath Instance { get; private set; }
        public static bool IsInSequence => Instance && Instance.sequenceActive;

        [Header("References")]
        [SerializeField] PlayerController player;
        [SerializeField] PlaybackManager playback;
        [SerializeField] TMP_FontAsset terminalFont;

        [Header("Fall detection")]
        [Tooltip("Void death requires this many continuous seconds without walkable support while descending.")]
        [SerializeField, Min(0.1f)] float unsupportedFallSeconds = 5f;
        [SerializeField] LayerMask supportMask = ~0;
        [SerializeField, Min(0.02f)] float checkpointSampleSeconds = 0.1f;
        [SerializeField, Min(0f)] float respawnGraceSeconds = 0.3f;
        [SerializeField] string killZoneTag = "KillZone";

        [Header("Signal display")]
        [SerializeField] float fallSlowMotionScale = 0.15f;
        [SerializeField] float fallSlowMotionSeconds = 0.3f;
        [SerializeField] string signalTitle = "SIGNAL LOST";
        [SerializeField] string timecode = "CAM-01 · 04:17:03";
        [SerializeField] string reconnectPrompt = "按 X 重连";

        struct SafePose
        {
            public Transform carrier;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 worldPosition;
            public Quaternion worldRotation;
            public bool valid;
            public MouseLook.ViewState lookState;
            public bool hasLookState;
        }

        SafePose safePose;
        float sampleAt;
        float unsupportedFor;
        float graceUntil;
        bool sequenceActive;
        bool waitingForReconnect;
        float sequenceElapsed;
        float reconnectElapsed;
        float priorTimeScale = 1f;
        float savedFixedDeltaTime = 0.02f;
        Rigidbody playerBody;
        CapsuleCollider playerCapsule;
        PlayerInteractor interactor;
        MouseLook[] lookScripts;
        DialogueDirector dialogue;
        MistInterface ui;
        readonly List<Behaviour> disabledBehaviours = new List<Behaviour>();
        readonly List<SignalLostGrade> grades = new List<SignalLostGrade>();
        GhostPlayback[] deathGhosts;
        Canvas overlayCanvas;
        TextMeshProUGUI titleText, timeText, promptText;
        CanvasGroup textGroup;
        Camera overlayCamera;
        int flashFrame = -1;
        bool walkableSupport;
        float lastSupportSampleAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= InstallOnSceneLoaded;
            SceneManager.sceneLoaded += InstallOnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallOnInitialScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid() && scene.isLoaded)
                InstallOnSceneLoaded(scene, LoadSceneMode.Single);
        }

        static void InstallOnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            MistInterface interfaceRoot = FindObjectOfType<MistInterface>();
            PlayerController realPlayer = interfaceRoot ? interfaceRoot.player : null;
            if (!realPlayer)
            {
                foreach (PlayerController candidate in FindObjectsOfType<PlayerController>())
                {
                    if (!candidate || candidate.GetComponentInParent<GhostPlayback>()) continue;
                    if (candidate.GetComponent<Rigidbody>() && candidate.GetComponent<PlayerInteractor>())
                    {
                        realPlayer = candidate;
                        break;
                    }
                }
            }

            if (realPlayer && !realPlayer.GetComponent<SignalLostDeath>())
            {
                realPlayer.gameObject.AddComponent<SignalLostDeath>();
                Debug.Log($"[SignalLostDeath] Installed on {realPlayer.name} in scene {scene.name}.", realPlayer);
            }
            else if (!realPlayer)
            {
                Debug.LogWarning($"[SignalLostDeath] No player found in scene {scene.name}. Expected PlayerController, Rigidbody and PlayerInteractor.");
            }
        }

        void Awake()
        {
            Instance = this;
            if (!player) player = GetComponent<PlayerController>();
            if (!ui) ui = FindObjectOfType<MistInterface>();
            if (!player && ui) player = ui.player;
            if (!player)
            {
                foreach (PlayerController candidate in FindObjectsOfType<PlayerController>())
                {
                    if (candidate && !candidate.GetComponentInParent<GhostPlayback>() &&
                        candidate.GetComponent<Rigidbody>() && candidate.GetComponent<PlayerInteractor>())
                    {
                        player = candidate;
                        break;
                    }
                }
            }
            if (!playback) playback = ui && ui.recorder ? ui.recorder : FindObjectOfType<PlaybackManager>();
            if (!dialogue) dialogue = FindObjectOfType<DialogueDirector>();
            if (player)
            {
                playerBody = player.GetComponent<Rigidbody>();
                playerCapsule = player.GetComponent<CapsuleCollider>();
                interactor = player.GetComponent<PlayerInteractor>();
                lookScripts = player.GetComponentsInChildren<MouseLook>(true);
                safePose = new SafePose
                {
                    worldPosition = player.transform.position,
                    worldRotation = player.transform.rotation,
                valid = true,
                hasLookState = lookScripts != null && lookScripts.Length > 0 && lookScripts[0],
                lookState = lookScripts != null && lookScripts.Length > 0 && lookScripts[0]
                    ? lookScripts[0].CaptureViewState()
                    : default
                };
            }
            lastSupportSampleAt = Time.unscaledTime;
            if (!terminalFont) terminalFont = FindChineseUiFont(ui);
            if (!terminalFont) terminalFont = ui && ui.view ? ui.view.font : TMP_Settings.defaultFontAsset;
            BuildOverlay();
            enabled = player != null;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (sequenceActive) RestoreRuntime();
            if (overlayCanvas) Destroy(overlayCanvas.gameObject);
        }

        void RestoreRuntime()
        {
            Time.timeScale = priorTimeScale;
            Time.fixedDeltaTime = savedFixedDeltaTime;
            ResetGrades();
            foreach (var item in disabledBehaviours) if (item) item.enabled = true;
            disabledBehaviours.Clear();
            if (deathGhosts != null)
                foreach (GhostPlayback ghost in deathGhosts)
                    if (ghost) ghost.EndDeathTimeline();
            sequenceActive = false;
        }

        void Update()
        {
            if (!player || sequenceActive) return;
            // A paused game must not accumulate unsupported-fall time, including the
            // elapsed wall-clock time between the last paused frame and resuming.
            if (Time.timeScale <= 0f)
            {
                lastSupportSampleAt = Time.unscaledTime;
                sampleAt = lastSupportSampleAt + checkpointSampleSeconds;
                return;
            }

            float now = Time.unscaledTime;
            if (now >= sampleAt)
            {
                float sampleDelta = lastSupportSampleAt > 0f
                    ? Mathf.Max(0f, now - lastSupportSampleAt)
                    : checkpointSampleSeconds;
                sampleAt = now + checkpointSampleSeconds;
                lastSupportSampleAt = now;
                walkableSupport = SampleSupportAndSafePose();

                if (walkableSupport || !playerBody || playerBody.velocity.y >= 0f)
                    unsupportedFor = 0f;
                else
                    unsupportedFor += sampleDelta;
            }

            if (now < graceUntil) return;
            // Height alone is not evidence of a void: platforms may sit far below a ledge.
            // Die only after a continuous unsupported downward fall, or an explicit KillZone.
            if (unsupportedFor >= unsupportedFallSeconds) BeginDeath();
        }

        bool SampleSupportAndSafePose()
        {
            if (!player || !playerBody || !playerCapsule || !TryGetSupport(out RaycastHit hit))
                return false;

            bool grounded = player.IsGrounded();
            if (!grounded) return false;

            MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
            Transform support = platform ? platform.transform : hit.collider.transform;
            safePose = new SafePose
            {
                carrier = support,
                localPosition = support.InverseTransformPoint(player.transform.position),
                localRotation = Quaternion.Inverse(support.rotation) * player.transform.rotation,
                worldPosition = player.transform.position,
                worldRotation = player.transform.rotation,
                valid = true,
                hasLookState = lookScripts != null && lookScripts.Length > 0 && lookScripts[0],
                lookState = lookScripts != null && lookScripts.Length > 0 && lookScripts[0]
                    ? lookScripts[0].CaptureViewState()
                    : default
            };
            return true;
        }

        bool TryGetSupport(out RaycastHit support)
        {
            support = default;
            Vector3 origin = playerCapsule.bounds.center;
            float radius = Mathf.Max(0.08f, playerCapsule.radius * 0.65f);
            float distance = playerCapsule.bounds.extents.y + 0.16f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, radius, Vector3.down, distance,
                supportMask, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            bool found = false;
            foreach (RaycastHit hit in hits)
            {
                if (!hit.collider || hit.collider.transform.IsChildOf(player.transform) ||
                    hit.collider.gameObject.layer == 9 || hit.normal.y < 0.6f) continue;
                if (hit.distance < nearest) { nearest = hit.distance; support = hit; found = true; }
            }
            return found;
        }

        void OnTriggerEnter(Collider other)
        {
            if (sequenceActive || !other || !other.isTrigger) return;
            bool kill = !string.IsNullOrEmpty(killZoneTag) && other.tag == killZoneTag;
            if (kill || other.GetComponent<SignalLostKillZone>()) BeginDeath();
        }

        public void TriggerKillZone() { if (!sequenceActive) BeginDeath(); }

        void BeginDeath()
        {
            if (sequenceActive || !player) return;
            sequenceActive = true;
            waitingForReconnect = false;
            sequenceElapsed = 0f;
            priorTimeScale = Time.timeScale;
            savedFixedDeltaTime = Time.fixedDeltaTime;
            if (playback && playback.State == PlaybackState.Recording)
                playback.StopRecording(); // Save the partial track before input is locked.

            LockGameplay();
            deathGhosts = FindObjectsOfType<GhostPlayback>();
            foreach (GhostPlayback ghost in deathGhosts)
                if (ghost) ghost.BeginDeathTimeline();
            InstallCameraGrades();
            SetGrades(0f, 1f, 0f, 0f);
            Time.timeScale = fallSlowMotionScale;
            Time.fixedDeltaTime = savedFixedDeltaTime * Mathf.Max(0.01f, fallSlowMotionScale);
            StartCoroutine(DeathSequence());
        }

        void LockGameplay()
        {
            if (player)
            {
                player.SetInputEnabled(false);
                DisableAndRemember(player);
            }
            if (interactor) DisableAndRemember(interactor);
            if (playback) DisableAndRemember(playback);
            if (ui) DisableAndRemember(ui);
            if (dialogue) DisableAndRemember(dialogue);
            if (lookScripts != null) foreach (var look in lookScripts) if (look) DisableAndRemember(look);
            if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void DisableAndRemember(Behaviour item)
        {
            if (!item || !item.enabled) return;
            disabledBehaviours.Add(item);
            item.enabled = false;
        }

        IEnumerator DeathSequence()
        {
            float slowElapsed = 0f;
            while (slowElapsed < fallSlowMotionSeconds)
            {
                float dt = Time.unscaledDeltaTime;
                slowElapsed += dt;
                sequenceElapsed = slowElapsed;
                float cover = Mathf.Clamp01(slowElapsed / 0.45f);
                float grade = Mathf.Clamp01(slowElapsed / 0.15f);
                SetGrades(cover, 1f - grade * 0.75f, grade, 0f);
                AdvanceGhosts(dt);
                yield return null;
            }

            Time.timeScale = 0f;
            if (playerBody) playerBody.velocity = Vector3.zero;
            while (sequenceElapsed < 0.45f)
            {
                float dt = Time.unscaledDeltaTime;
                sequenceElapsed += dt;
                SetGrades(1f, 0.25f, 1f, 0.12f);
                AdvanceGhosts(dt);
                yield return null;
            }

            sequenceElapsed = 0.45f;
            SetGrades(1f, 0.25f, 1f, 0.12f);
            if (overlayCanvas) overlayCanvas.gameObject.SetActive(true);
            while (sequenceElapsed < 1.6f)
            {
                float dt = Time.unscaledDeltaTime;
                sequenceElapsed += dt;
                SetGrades(1f, 0.25f, 1f, 0.12f);
                AdvanceGhosts(dt);
                UpdateTextVisibility();
                yield return null;
            }

            sequenceElapsed = 1.6f;
            waitingForReconnect = true;
            UpdateTextVisibility();
            while (waitingForReconnect)
            {
                float dt = Time.unscaledDeltaTime;
                AdvanceGhosts(dt);
                SetGrades(1f, 0.25f, 1f, 0.12f);
                UpdateTextVisibility();
                if (Input.GetKeyDown(KeyCode.X))
                {
                    waitingForReconnect = false;
                    yield return ReconnectSequence();
                    yield break;
                }
                yield return null;
            }
        }

        void AdvanceGhosts(float deltaTime)
        {
            if (deathGhosts == null) return;
            foreach (GhostPlayback ghost in deathGhosts)
                if (ghost) ghost.AdvanceForDeath(deltaTime);
        }

        void UpdateTextVisibility()
        {
            if (!titleText) return;
            bool titleOn = sequenceElapsed >= 0.8f;
            bool promptOn = sequenceElapsed >= 1.2f;
            titleText.gameObject.SetActive(titleOn);
            timeText.gameObject.SetActive(titleOn);
            promptText.gameObject.SetActive(promptOn);
            if (promptOn)
            {
                int tick = Mathf.FloorToInt((sequenceElapsed - 1.2f) * 12f);
                promptText.alpha = (tick % 2 == 0) ? 1f : 0.42f;
            }
        }

        IEnumerator ReconnectSequence()
        {
            waitingForReconnect = false;
            reconnectElapsed = 0f;
            flashFrame = -1;
            while (reconnectElapsed < 0.25f)
            {
                reconnectElapsed += Time.unscaledDeltaTime;
                int frame = Mathf.FloorToInt(reconnectElapsed * 30f);
                if (frame != flashFrame)
                {
                    flashFrame = frame;
                    bool flash = frame == 0 || frame == 2 || frame == 4;
                    SetGrades(1f, flash ? 0.85f : 0.15f, 1f, flash ? 0.2f : 1f,
                        1f - reconnectElapsed / 0.25f);
                }
                yield return null;
            }

            RestoreSafePose();
            if (playerBody)
            {
                playerBody.velocity = Vector3.zero;
                playerBody.angularVelocity = Vector3.zero;
                playerBody.position = player.transform.position;
                playerBody.rotation = player.transform.rotation;
            }
            if (overlayCanvas) overlayCanvas.gameObject.SetActive(false);
            // Disable the camera image effect completely; zero-strength CRT settings still warp the image.
            ResetGrades();
            Time.timeScale = priorTimeScale;
            Time.fixedDeltaTime = savedFixedDeltaTime;
            if (deathGhosts != null)
                foreach (GhostPlayback ghost in deathGhosts)
                    if (ghost) ghost.EndDeathTimeline();
            if (player) player.SetInputEnabled(player.IsFirstPersonActive);
            foreach (var item in disabledBehaviours) if (item) item.enabled = true;
            disabledBehaviours.Clear();
            graceUntil = Time.unscaledTime + respawnGraceSeconds;
            unsupportedFor = 0f;
            sequenceActive = false;
            yield return new WaitForSecondsRealtime(0.25f);
            yield return new WaitForSecondsRealtime(0.75f);
        }

        void RestoreSafePose()
        {
            if (!safePose.valid || !player) return;
            if (safePose.carrier)
            {
                player.transform.SetPositionAndRotation(
                    safePose.carrier.TransformPoint(safePose.localPosition),
                    safePose.carrier.rotation * safePose.localRotation);
            }
            else
            {
                player.transform.SetPositionAndRotation(safePose.worldPosition + Vector3.up * 0.6f,
                    safePose.worldRotation);
            }
            if (safePose.hasLookState && lookScripts != null && lookScripts.Length > 0 && lookScripts[0])
                lookScripts[0].RestoreViewState(safePose.lookState);
        }

        void InstallCameraGrades()
        {
            grades.Clear();
            foreach (Camera cam in Camera.allCameras)
            {
                if (!cam || cam.targetTexture || cam.name.Contains("UI Camera")) continue;
                var grade = cam.GetComponent<SignalLostGrade>();
                if (!grade) grade = cam.gameObject.AddComponent<SignalLostGrade>();
                grades.Add(grade);
            }
        }

        void SetGrades(float cover, float exposure, float desaturation, float snow, float reconnect = 0f)
        {
            foreach (var grade in grades)
                if (grade) grade.Configure(sequenceElapsed, cover, exposure, desaturation, snow, reconnect);
        }

        void ResetGrades()
        {
            foreach (var grade in grades)
                if (grade) grade.ResetEffect();
        }

        static TMP_FontAsset FindChineseUiFont(MistInterface source)
        {
            if (!source || source.pages == null) return null;
            foreach (GameObject page in source.pages)
            {
                if (!page) continue;
                foreach (TMP_Text text in page.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text && text.font && !string.IsNullOrEmpty(text.text) &&
                        (text.text.Contains("暂停") || text.text.Contains("设置") || text.text.Contains("背包")))
                        return text.font;
                }
            }
            return null;
        }

        void BuildOverlay()
        {
            var root = new GameObject("SIGNAL LOST · Tape Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            overlayCanvas = root.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 32000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            CreateReadout(signalTitle, 22f, new Vector2(0.5f, 0.275f), new Vector2(500, 42), out titleText, true);
            CreateReadout(timecode, 9f, new Vector2(0.5f, 0.225f), new Vector2(520, 24), out timeText, true);
            CreateReadout(reconnectPrompt, 13f, new Vector2(0.5f, 0.17f), new Vector2(400, 28), out promptText, true);
            titleText.characterSpacing = 4f;
            timeText.characterSpacing = 1.5f;
            promptText.characterSpacing = 0.5f;
            overlayCanvas.gameObject.SetActive(false);
        }

        void CreateReadout(string value, float size, Vector2 anchor, Vector2 dimensions,
            out TextMeshProUGUI label, bool hidden)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(overlayCanvas.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;
            label = go.GetComponent<TextMeshProUGUI>();
            label.text = value;
            label.font = terminalFont ? terminalFont : TMP_Settings.defaultFontAsset;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(0x9D, 0xBF, 0xB4, 255);
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.gameObject.SetActive(!hidden);
        }
    }

    /// <summary>Optional component to put on authored deep-pit trigger volumes.</summary>
    public sealed class SignalLostKillZone : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            if (other && other.GetComponentInParent<PlayerController>())
                SignalLostDeath.Instance?.TriggerKillZone();
        }
    }
}
