// 应用外壳：标题、两关的装载、按键状态机、总览、暂停、结算，以及自动化自测/截图入口。
// 所有房间都在运行时由代码搭建，场景本身只有一个挂着 GameApp 的空对象，便于批量构建与复现。

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe.Game
{
    public class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }

        public Hud Hud;
        public PlayerActor Player;
        public GhostActor Ghost;
        public RecordingSystem Recording;
        public Palette Palette;
        public Camera Camera;
        public Camera OverviewCamera;
        public Viewmodel Viewmodel;
        public AvatarActor PlayerAvatar;
        private const int CutawayLayer = 11;
        public GameObject LevelRoot;
        public RoomRuntime Room;
        public LevelDef CurrentLevel;
        public int CurrentLevelIndex;
        public bool InLevel;
        public bool LevelCompleted;
        public bool Paused;
        public bool OverviewOpen;

        public Camera ActiveCamera => OverviewOpen ? OverviewCamera : Camera;

        private string _testPath;
        private string _shotsDir;
        private Coroutine _introRoutine;

        // 第一人称是昏暗的“昨天”氛围；2.5D 总览要能看清结构，所以进总览时临时抬高环境光，退出时还原。
        private static readonly Color GameplayAmbient = new Color(0.30f, 0.34f, 0.38f);
        private static readonly Color OverviewAmbient = new Color(0.52f, 0.58f, 0.64f);

        private static readonly Color Cyan = new Color(0.45f, 0.95f, 0.90f);
        private static readonly Color Amber = new Color(1f, 0.78f, 0.38f);
        private static readonly Color Paper = new Color(0.86f, 0.91f, 0.94f);

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.02f;
            RenderSettings.fogColor = new Color(0.033f, 0.052f, 0.066f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = GameplayAmbient;

            YmFonts.Init();
            Palette = new Palette();
            ConfigurePhysics();
            CreateCamera();
            CreateLighting();
            CreateOverviewCamera();
            CreatePlayer();
            CreateGhost();
            Viewmodel = Viewmodel.Create(Palette, Camera);
            Hud = Hud.Create();
            Recording = gameObject.AddComponent<RecordingSystem>();
            Recording.Setup(this, Player, Ghost);
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            _testPath = ArgValue(args, "-ymtest");
            _shotsDir = ArgValue(args, "-ymshots");

            if (!string.IsNullOrEmpty(_testPath))
                StartCoroutine(RunSelfTest());
            else if (!string.IsNullOrEmpty(_shotsDir))
                StartCoroutine(RunScreenshots());
            else
                ShowTitle();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ───────────────────────── 构建基础对象 ─────────────────────────

        private static void ConfigurePhysics()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int ghostLayer = LayerMask.NameToLayer("Ghost");
            int mechanismLayer = LayerMask.NameToLayer("Mechanism");
            if (playerLayer >= 0 && ghostLayer >= 0)
            {
                Physics.IgnoreLayerCollision(ghostLayer, 0, true);
                Physics.IgnoreLayerCollision(ghostLayer, playerLayer, true);
                Physics.IgnoreLayerCollision(ghostLayer, ghostLayer, true);
            }
            if (ghostLayer >= 0 && mechanismLayer >= 0)
                Physics.IgnoreLayerCollision(ghostLayer, mechanismLayer, false);
        }

        private void CreateCamera()
        {
            GameObject obj = new GameObject("Main Camera");
            obj.tag = "MainCamera";
            Camera camera = obj.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.045f, 0.06f);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;
            camera.fieldOfView = 68f;
            obj.AddComponent<AudioListener>();
            Camera = camera;
        }

        private void CreateLighting()
        {
            GameObject obj = new GameObject("Moon Fill");
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.55f, 0.66f, 0.80f);
            light.intensity = 0.90f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.45f;
            obj.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
        }

        private void CreatePlayer()
        {
            GameObject root = new GameObject("Player");
            root.layer = Mathf.Max(0, LayerMask.NameToLayer("Player"));
            CharacterController controller = root.AddComponent<CharacterController>();
            PlayerActor actor = root.AddComponent<PlayerActor>();
            actor.Camera = Camera;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Body";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.62f, 0.9f, 0.62f);
            visual.layer = root.layer;
            Destroy(visual.GetComponent<Collider>());
            visual.GetComponent<MeshRenderer>().sharedMaterial = Palette.Player;
            // 第一人称不渲染自己的身体，避免摄像机待在胶囊内部看到内壁；脚下圆影仍然保留。
            visual.GetComponent<MeshRenderer>().enabled = false;

            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "Ground Shadow";
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localScale = new Vector3(0.78f, 0.004f, 0.55f);
            Destroy(shadow.GetComponent<Collider>());
            Shader standard = Shader.Find("Standard");
            Material shadowMat = standard != null ? new Material(standard) : null;
            if (shadowMat != null) shadowMat.color = new Color(0f, 0f, 0f, 0.45f);
            if (shadowMat != null) {
            shadowMat.SetFloat("_Mode", 3f);
            shadowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            shadowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            shadowMat.SetInt("_ZWrite", 0);
            shadowMat.EnableKeyword("_ALPHABLEND_ON");
            shadowMat.renderQueue = 3000;
            }
            shadow.GetComponent<MeshRenderer>().sharedMaterial = shadowMat;
            GroundShadow blob = shadow.AddComponent<GroundShadow>();
            blob.Target = root.transform;

            GameObject avatarPrefab = Resources.Load<GameObject>("PlayerAvatar");
            if (avatarPrefab != null)
            {
                GameObject wrapper = new GameObject("Player Avatar");
                wrapper.transform.SetParent(root.transform, false);
                GameObject model = Instantiate(avatarPrefab, wrapper.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (Collider modelCollider in model.GetComponentsInChildren<Collider>(true))
                    Destroy(modelCollider);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AvatarActor avatar = wrapper.AddComponent<AvatarActor>();
                avatar.ModelRoot = model.transform;
                avatar.TargetCamera = OverviewCamera;
                wrapper.SetActive(false);
                PlayerAvatar = avatar;
                MeshFilter playerMesh = model.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer playerRenderer = model.GetComponentInChildren<MeshRenderer>(true);
                Debug.Log("YM PlayerAvatar prefab=" + (avatarPrefab != null) + " renderers=" +
                          model.GetComponentsInChildren<Renderer>(true).Length + " layer=" + model.layer +
                          " scale=" + model.transform.localScale +
                          " mesh=" + (playerMesh != null && playerMesh.sharedMesh != null
                              ? playerMesh.sharedMesh.name + " verts=" + playerMesh.sharedMesh.vertexCount + " bounds=" + playerMesh.sharedMesh.bounds.size
                              : "NULL") +
                          " renderer=" + (playerRenderer != null ? playerRenderer.enabled + " mat=" + (playerRenderer.sharedMaterial != null ? playerRenderer.sharedMaterial.name : "NULL") : "NULL"));
            } else {
                Debug.Log("YM PlayerAvatar prefab missing");
            }

            Player = actor;
        }

        private void CreateGhost()
        {
            int ghostLayer = Mathf.Max(0, LayerMask.NameToLayer("Ghost"));
            GameObject root = new GameObject("Yesterday Ⅰ");
            root.layer = ghostLayer;

            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.isTrigger = true;
            collider.height = 1.8f;
            collider.radius = 0.34f;
            collider.center = new Vector3(0f, 0.9f, 0f);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GhostActor ghost = root.AddComponent<GhostActor>();

            GameObject avatarPrefab = Resources.Load<GameObject>("GhostAvatar");
            GameObject visual = null;
            if (avatarPrefab != null)
            {
                GameObject wrapper = new GameObject("Ghost Avatar");
                wrapper.transform.SetParent(root.transform, false);
                GameObject model = Instantiate(avatarPrefab, wrapper.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (Collider modelCollider in model.GetComponentsInChildren<Collider>(true))
                    Destroy(modelCollider);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                AvatarActor avatar = wrapper.AddComponent<AvatarActor>();
                avatar.ModelRoot = model.transform;
                avatar.TargetCamera = null;
                visual = model;
                MeshFilter ghostMesh = model.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer ghostRenderer = model.GetComponentInChildren<MeshRenderer>(true);
                Debug.Log("YM GhostAvatar prefab=" + (avatarPrefab != null) + " renderers=" +
                          model.GetComponentsInChildren<Renderer>(true).Length + " layer=" + model.layer +
                          " scale=" + model.transform.localScale +
                          " mesh=" + (ghostMesh != null && ghostMesh.sharedMesh != null
                              ? ghostMesh.sharedMesh.name + " verts=" + ghostMesh.sharedMesh.vertexCount + " bounds=" + ghostMesh.sharedMesh.bounds.size
                              : "NULL") +
                          " renderer=" + (ghostRenderer != null ? ghostRenderer.enabled + " mat=" + (ghostRenderer.sharedMaterial != null ? ghostRenderer.sharedMaterial.name : "NULL") : "NULL"));
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Ghost Body";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                visual.transform.localScale = new Vector3(0.58f, 0.9f, 0.58f);
                visual.layer = ghostLayer;
                Destroy(visual.GetComponent<Collider>());
                visual.GetComponent<MeshRenderer>().sharedMaterial = Palette.Ghost;
            }

            GameObject glowObject = new GameObject("Ghost Glow");
            glowObject.transform.SetParent(root.transform, false);
            glowObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light glow = glowObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.35f, 1f, 0.95f);
            glow.intensity = 0.9f;
            glow.range = 4.5f;

            GameObject tagObject = new GameObject("Ghost Tag");
            tagObject.transform.SetParent(root.transform, false);
            tagObject.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            TextMesh tag = tagObject.AddComponent<TextMesh>();
            tag.text = "Ⅰ";
            tag.font = YmFonts.Ui;
            tag.fontSize = 72;
            tag.characterSize = 0.055f;
            tag.anchor = TextAnchor.MiddleCenter;
            tag.alignment = TextAlignment.Center;
            tag.color = new Color(0.5f, 1f, 0.95f);
            MeshRenderer tagRenderer = tagObject.GetComponent<MeshRenderer>();
            if (YmFonts.Ui != null)
                tagRenderer.sharedMaterial = YmFonts.Ui.material;
            tagObject.AddComponent<BillboardLabel>();

            System.Collections.Generic.List<Renderer> ghostRenderers = new System.Collections.Generic.List<Renderer>();
            if (visual != null)
                ghostRenderers.AddRange(visual.GetComponentsInChildren<Renderer>(true));
            ghostRenderers.Add(tagRenderer);
            ghost.Visuals = ghostRenderers.ToArray();
            ghost.BodyCollider = collider;
            ghost.Glow = glow;
            ghost.Tag = tag;
            ghost.SetPresent(false);
            Ghost = ghost;
        }

        private void CreateOverviewCamera()
        {
            GameObject obj = new GameObject("Overview Camera");
            Camera camera = obj.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.04f, 0.05f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            camera.cullingMask = ~(1 << CutawayLayer);
            camera.enabled = false;
            OverviewCamera = camera;
        }

        // ───────────────────────── 标题与关卡流程 ─────────────────────────

        public void ShowTitle()
        {
            InLevel = false;
            LevelCompleted = false;
            Paused = false;
            OverviewOpen = false;
            Time.timeScale = 1f;
            BuildTitleRoom();

            Player.gameObject.SetActive(false);
            Ghost.SetPresent(false);
            Ghost.gameObject.SetActive(false);
            if (PlayerAvatar != null) PlayerAvatar.gameObject.SetActive(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);

            Camera.enabled = true;
            OverviewCamera.enabled = false;
            Camera.transform.position = new Vector3(0f, 1.55f, -8.5f);
            Camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.4f, 1.2f) - Camera.transform.position, Vector3.up);

            Hud.SetGameplayVisible(false);
            Hud.SetOverviewVisible(false);
            Hud.SetState(RecState.Prepare, 0f, false, null);
            LockCursor(false);
            Hud.ShowOverlay("昨日的我",
                "闭馆后的记录楼。你能把自己的一段脚步留在昨天，\n让影子替你踩住一块板、压下一扇门。\n\nWASD 移动 · 鼠标看 · Space 跳跃\nR 录制 / 保存 · F 开始尝试 · T 重试本轮\nBackspace 清空记录 · Tab 全室总览 · Esc 暂停",
                "第一人称灰盒 · 两间试玩房：留在昨天 / 错时门廊",
                ("开始值班", (Action)(() => StartLevel(0))),
                ("直接看第二关", (Action)(() => StartLevel(1))),
                ("退出", (Action)Quit));
        }

        private void BuildTitleRoom()
        {
            DestroyLevel();
            LevelRoot = new GameObject("Title Room");
            Room = LevelRoot.AddComponent<RoomRuntime>();
            Room.OverviewBounds = new Bounds(new Vector3(0f, 1.4f, -5f), new Vector3(12f, 3f, 14f));
            RoomBuilder b = new RoomBuilder(Room, Palette);
            b.Floor("Title Floor", -5f, 5f, -11f, 1.3f, Palette.FloorAlt);
            b.Wall("Title West", -5.4f, -5f, -11f, 1.3f, 3.4f, Palette.Wall);
            b.Wall("Title East", 5f, 5.4f, -11f, 1.3f, 3.4f, Palette.Wall);
            b.Wall("Title South", -5.4f, 5.4f, -11.4f, -11f, 3.4f, Palette.Wall);
            b.Wall("Title Door Wall L", -5.4f, -0.62f, 1.3f, 1.6f, 3.4f, Palette.Wall);
            b.Wall("Title Door Wall R", 0.62f, 5.4f, 1.3f, 1.6f, 3.4f, Palette.Wall);
            b.Box("Title Door Lintel", new Vector3(0f, 2.55f, 1.45f), new Vector3(1.3f, 0.5f, 0.32f), Palette.Metal, 0, true);
            b.Box("Door Slit", new Vector3(0f, 1.35f, 1.28f), new Vector3(0.12f, 2.35f, 0.06f), Palette.Portal, 0, false);
            b.NewLight("Door Glow", new Vector3(0f, 1.45f, 0.35f), new Color(1f, 0.72f, 0.42f), 1.6f, 7.5f);
            b.NewLight("Title Fill", new Vector3(0f, 2.8f, -7f), new Color(0.36f, 0.46f, 0.56f), 0.30f, 11f);
            b.Strip("Title Guide", -0.4f, 0.4f, -9f, 0.012f, new Color(0.30f, 0.50f, 0.52f));
        }

        public void StartLevel(int index)
        {
            index = Mathf.Clamp(index, 0, LevelCatalog.All.Length - 1);
            CurrentLevelIndex = index;
            CurrentLevel = LevelCatalog.All[index];

            DestroyLevel();
            LevelRoot = new GameObject("Level " + CurrentLevel.Id);
            Room = LevelRoot.AddComponent<RoomRuntime>();
            Room.Anchor = CurrentLevel.Anchor;
            Room.AnchorYaw = CurrentLevel.AnchorYaw;
            Room.OverviewBounds = CurrentLevel.OverviewBounds;
            RoomBuilder builder = new RoomBuilder(Room, Palette);
            CurrentLevel.Build(builder);

            Player.gameObject.SetActive(true);
            Player.Teleport(CurrentLevel.Anchor, CurrentLevel.AnchorYaw);
            Ghost.gameObject.SetActive(true);
            Ghost.SetPresent(false);
            Ghost.transform.position = CurrentLevel.Anchor;

            Recording.BindRoom(Room);

            InLevel = true;
            LevelCompleted = false;
            Paused = false;
            OverviewOpen = false;
            Time.timeScale = 1f;

            Camera.enabled = true;
            OverviewCamera.enabled = false;
            Hud.SetOverviewVisible(false);
            Hud.HideOverlay();
            Hud.SetGameplayVisible(true);
            Hud.SetCrosshairVisible(true);
            Hud.SetLevel(CurrentLevel);
            Hud.SetHint("WASD 移动 · Space 跳跃 · R 录制/保存 · F 开始尝试 · T 重试 · Backspace 清空 · Tab 总览 · Esc 暂停");
            Hud.SetState(RecState.Prepare, 0f, false, Room);
            if (PlayerAvatar != null) PlayerAvatar.gameObject.SetActive(false);
            if (Viewmodel != null) Viewmodel.SetVisible(true);
            LockCursor(true);
            Player.SetInputEnabled(true);

            if (_introRoutine != null)
                StopCoroutine(_introRoutine);
            _introRoutine = StartCoroutine(LevelIntro(CurrentLevel));
        }

        private IEnumerator LevelIntro(LevelDef def)
        {
            yield return WaitUnscaled(0.7f);
            if (!InLevel || CurrentLevel != def)
                yield break;
            if (def.Id == "L1")
                Hud.Toast("站上 A：桥会伸出；离开，桥收回。按 R 从起点录制“走到 A 并留下”");
            else
                Hud.Toast("两扇门共用一条电路：A 被压住，门一开；压过再松开，门二才开");
        }

        private void DestroyLevel()
        {
            if (LevelRoot != null)
                Destroy(LevelRoot);
            LevelRoot = null;
            Room = null;
        }

        // ───────────────────────── 每帧输入与状态 ─────────────────────────

        private void Update()
        {
            if (!InLevel)
                return;

            Hud.SetState(Recording.State, Recording.Elapsed, Recording.HasTrack, Room);
            if (Viewmodel != null) Viewmodel.SetMoving(Player.PlanarSpeed);
            if (PlayerAvatar != null) PlayerAvatar.SetSpeed(Player.PlanarSpeed);

            if (Input.GetKeyDown(KeyCode.Tab) && !Hud.OverlayVisible && !LevelCompleted && !Paused)
                ToggleOverview();

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (OverviewOpen)
                    ToggleOverview();
                else if (Paused)
                    Resume();
                else if (!LevelCompleted && !Hud.OverlayVisible)
                    OpenPause();
            }

            if (OverviewOpen || Paused || LevelCompleted || Hud.OverlayVisible)
                return;

            if (Input.GetKeyDown(KeyCode.R))
            {
                Recording.ToggleRecord();
                if (Viewmodel != null) Viewmodel.TriggerAction();
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                Recording.BeginAttempt();
                if (Viewmodel != null) Viewmodel.TriggerAction();
            }
            if (Input.GetKeyDown(KeyCode.T))
                Recording.RetryAttempt();
            if (Input.GetKeyDown(KeyCode.Backspace))
                Recording.ClearTrack();

            if (Player.transform.position.y < -8f)
                Recording.NotifyFell();
        }

        public void Toast(string message)
        {
            Hud.Toast(message);
        }

        public void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        // ───────────────────────── 暂停 ─────────────────────────

        private void OpenPause()
        {
            Paused = true;
            Time.timeScale = 0f;
            Player.SetInputEnabled(false);
            LockCursor(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);
            Hud.ShowOverlay("暂停",
                "共同时间、移动平台、录制采样和输入都停住了。\n录像仍保留，重试本轮不会清空已经录下的过去。",
                "Esc 继续 · T 重试本轮 · Backspace 清空本房记录",
                ("继续", (Action)Resume),
                ("重试本轮", (Action)(() => { Resume(); Recording.RetryAttempt(); })),
                ("清空记录", (Action)(() => { Resume(); Recording.ClearTrack(); })),
                ("返回标题", (Action)ShowTitle));
        }

        private void Resume()
        {
            Paused = false;
            Time.timeScale = 1f;
            Hud.HideOverlay();
            Hud.SetGameplayVisible(true);
            if (InLevel && !LevelCompleted)
            {
                Player.SetInputEnabled(true);
                LockCursor(true);
                if (Viewmodel != null) Viewmodel.SetVisible(true);
            }
        }

        // ───────────────────────── 总览 ─────────────────────────

        private void ToggleOverview()
        {
            if (!InLevel || LevelCompleted || Hud.OverlayVisible)
                return;

            OverviewOpen = !OverviewOpen;
            if (OverviewOpen)
            {
                Time.timeScale = 0f;
                Player.SetInputEnabled(false);
                LockCursor(false);
                RenderSettings.ambientLight = OverviewAmbient;
                PositionOverviewCamera();
                OverviewCamera.enabled = true;
                Camera.enabled = false;
                if (PlayerAvatar != null) PlayerAvatar.gameObject.SetActive(true);
                if (Viewmodel != null) Viewmodel.SetVisible(false);
                Debug.Log("YM overview avatar active=" + (PlayerAvatar != null && PlayerAvatar.gameObject.activeInHierarchy));
                if (PlayerAvatar != null)
                {
                    Renderer avatarRenderer = PlayerAvatar.GetComponentInChildren<Renderer>(true);
                    if (avatarRenderer != null)
                        Debug.Log("YM avatar bounds center=" + avatarRenderer.bounds.center + " size=" + avatarRenderer.bounds.size +
                                  " enabled=" + avatarRenderer.enabled + " visible=" + avatarRenderer.isVisible +
                                  " worldPos=" + avatarRenderer.transform.position);
                }
                Hud.SetOverviewVisible(true);
                int tagCount = 5 + (Room != null ? Room.Plates.Count + Room.Mechanisms.Count : 0);
                Hud.EnsureTags(tagCount);
                UpdateOverviewTags();
            }
            else
            {
                OverviewCamera.enabled = false;
                Camera.enabled = true;
                RenderSettings.ambientLight = GameplayAmbient;
                Hud.SetOverviewVisible(false);
                Hud.SetGameplayVisible(true);
                Hud.SetCrosshairVisible(true);
                if (PlayerAvatar != null) PlayerAvatar.gameObject.SetActive(false);
                if (Viewmodel != null) Viewmodel.SetVisible(true);
                Time.timeScale = 1f;
                Player.SetInputEnabled(true);
                LockCursor(true);
                for (int i = 0; i < 24; i++)
                    Hud.SetTag(i, Vector3.zero, "", Color.white, false);
            }
        }

        private void PositionOverviewCamera()
        {
            if (Room == null)
                return;
            Bounds bounds = Room.OverviewBounds;
            Vector3 center = bounds.center;
            Vector3 direction = new Vector3(0.58f, 0.72f, -1f).normalized;
            OverviewCamera.transform.position = center + direction * 34f;
            OverviewCamera.transform.LookAt(center);
            OverviewCamera.orthographic = true;

            Vector3[] corners =
            {
                new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
                new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.max.z)
            };
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (Vector3 corner in corners)
            {
                Vector3 local = OverviewCamera.transform.InverseTransformPoint(corner);
                minX = Mathf.Min(minX, local.x);
                maxX = Mathf.Max(maxX, local.x);
                minY = Mathf.Min(minY, local.y);
                maxY = Mathf.Max(maxY, local.y);
            }

            float aspect = Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));
            float size = Mathf.Max((maxY - minY) * 0.5f, (maxX - minX) * 0.5f / aspect) * 1.10f;
            Vector3 viewCenter = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
            OverviewCamera.transform.position += OverviewCamera.transform.right * viewCenter.x + OverviewCamera.transform.up * viewCenter.y;
            OverviewCamera.orthographicSize = size;
        }

        private void UpdateOverviewTags()
        {
            if (Room == null)
                return;
            int index = 0;
            // 标签放在头顶上方，避免和模型脸部重叠；不再用 ▲ 字形冒充指针，那个字在 2.5D 里像一块白色三角。
            SetWorldTag(ref index, Player.transform.position + Vector3.up * 2.0f, "我", Color.white);
            if (Ghost.Present)
                SetWorldTag(ref index, Ghost.transform.position + Vector3.up * 2.0f, "Ⅰ 昨天", Cyan);

            for (int i = 0; i < Room.Plates.Count; i++)
            {
                EchoPlate plate = Room.Plates[i];
                string state = plate.Pressed ? "有人" : plate.Released ? "已松开" : "无人";
                SetWorldTag(ref index, plate.SurfaceCenter + Vector3.up * 1.0f,
                    plate.Id + " · " + state, plate.Pressed ? Cyan : new Color(0.6f, 0.7f, 0.75f));
            }
            for (int i = 0; i < Room.Mechanisms.Count; i++)
            {
                Mechanism mechanism = Room.Mechanisms[i];
                SetWorldTag(ref index, mechanism.transform.position + Vector3.up * 1.6f,
                    mechanism.Id + " " + mechanism.Label + " · " + (mechanism.IsOpen ? "开" : "关"),
                    mechanism.IsOpen ? new Color(0.45f, 1f, 0.6f) : new Color(1f, 0.68f, 0.35f));
            }
            if (Room.Exit != null)
                SetWorldTag(ref index, Room.Exit.transform.position + Vector3.up * 0.6f, "出口", Amber);

            for (int i = index; i < 24; i++)
                Hud.SetTag(i, Vector3.zero, "", Color.white, false);
        }

        private void SetWorldTag(ref int index, Vector3 worldPosition, string text, Color color)
        {
            Vector3 screen = OverviewCamera.WorldToScreenPoint(worldPosition);
            Hud.SetTag(index++, screen, text, color, screen.z > 0f);
        }

        // ───────────────────────── 结算 ─────────────────────────

        public void NotifyExitReached()
        {
            if (!InLevel || LevelCompleted)
                return;
            LevelCompleted = true;
            Recording.NotifyComplete();
            Time.timeScale = 0f;
            LockCursor(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);

            if (CurrentLevelIndex == 0)
            {
                Hud.ShowOverlay("交接完成",
                    "桥留在了对岸。\n你回头，昨天的你仍然站在 A 上——\n是你离开时，把桥交给了自己。",
                    "第一间完成 · 下一间：两条玻璃廊",
                    ("下一间", (Action)(() => StartLevel(1))),
                    ("重玩本房", (Action)(() => StartLevel(0))),
                    ("返回标题", (Action)ShowTitle));
            }
            else
            {
                Hud.ShowOverlay("交接完成",
                    "两扇门共用一条电路，\n而你把时间拆成了两段：\n一段替你压住，一段替你松开。",
                    "第二间完成 · 到了把灯还回去的时候",
                    ("尾声 →", (Action)ShowEpilogue),
                    ("重玩本房", (Action)(() => StartLevel(1))),
                    ("返回标题", (Action)ShowTitle));
            }
        }

        private void ShowEpilogue()
        {
            Time.timeScale = 0f;
            LockCursor(false);
            Hud.ShowOverlay("窗的另一面",
                "你把最后一盏值班灯放回窗后。\n开场时窗后空无一人；现在，那里站着自己留下的值班者。\n\n越过门槛之后，影子才慢慢淡出。",
                "每条光都能追溯到你的一次行动",
                ("回到标题", (Action)ShowTitle));
        }

        public void Quit()
        {
            Application.Quit();
        }

        // ───────────────────────── 自动化：自测与截图 ─────────────────────────

        /// <summary>自动化测试专用：沿地面走向目标点，受真实碰撞约束，撞门/缺口就停住。</summary>
        private IEnumerator WalkToward(Vector3 target, float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                // 走进出口会冻结 timeScale；测试协程不能因此停住。
                if (LevelCompleted)
                    yield break;
                float dt = Time.timeScale > 0f ? Time.deltaTime : 0.02f;
                Vector3 position = Player.transform.position;
                Vector3 delta = new Vector3(target.x - position.x, 0f, target.z - position.z);
                if (delta.magnitude < 0.35f)
                    yield break;
                Player.TestMove(delta.normalized, dt);
                yield return null;
                elapsed += dt;
            }
        }

        /// <summary>自动化测试专用：结算会冻结 timeScale，这里用不受暂停影响的等待。</summary>
        private IEnumerator WaitUnscaled(float seconds)
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < seconds)
                yield return null;
        }

        private static string ArgValue(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        private Mechanism MechanismById(string id)
        {
            if (Room == null) return null;
            for (int i = 0; i < Room.Mechanisms.Count; i++)
                if (Room.Mechanisms[i].Id == id)
                    return Room.Mechanisms[i];
            return null;
        }

        private IEnumerator RunSelfTest()
        {
            Time.captureDeltaTime = 1f / 50f;
            List<string> checks = new List<string>();
            bool pass = true;

            void Check(string name, bool ok)
            {
                checks.Add((ok ? "PASS " : "FAIL ") + name);
                if (!ok) pass = false;
                Debug.Log((ok ? "PASS " : "FAIL ") + name);
            }

            yield return WaitUnscaled(0.5f);

            // —— L1：录制到 A，影子替本人压板，桥展开；本人真的走过桥到出口 ——
            StartLevel(0);
            yield return WaitUnscaled(0.5f);
            Mechanism bridge = MechanismById("BR");
            Check("L1 初始桥收起", bridge != null && !bridge.IsOpen);

            Recording.BeginRecording();
            yield return WaitUnscaled(0.2f);
            Player.Teleport(new Vector3(1.8f, 0.35f, -8.6f), 0f);
            yield return WaitUnscaled(0.8f);
            bool savedL1 = Recording.TrySave();
            Check("L1 录像在静止地面保存", savedL1 && Recording.HasTrack);

            Recording.BeginAttempt();
            yield return WaitUnscaled(1.4f);
            Check("L1 影子压住 A", Room.FindPlate("A") != null && Room.FindPlate("A").Pressed);
            Check("L1 桥展开", MechanismById("BR") != null && MechanismById("BR").IsOpen);

            yield return WalkToward(new Vector3(25f, 0f, 0f), 9f);
            Check("L1 本人实际走过桥（未跌落）",
                Player.transform.position.x > 17f && Player.transform.position.y > -1f);

            Player.Teleport(new Vector3(27f, 0.3f, 0f), 90f);
            yield return WaitUnscaled(0.6f);
            Check("L1 本人进入出口后结算", LevelCompleted);

            // —— L4：门一关闭时挡人；录制“压住约 5.8 秒再松开”；本人实际穿两道门 ——
            StartLevel(1);
            yield return WaitUnscaled(0.5f);

            Player.Teleport(new Vector3(3.5f, 0.05f, -1f), 90f);
            yield return WalkToward(new Vector3(18f, 0f, -1f), 5f);
            Check("L4 门一关闭时挡住本人", Player.transform.position.x < 16f);

            Recording.BeginRecording();
            yield return WaitUnscaled(0.2f);
            Player.Teleport(new Vector3(13f, 0.35f, -5f), 0f);
            yield return WaitUnscaled(5.8f);
            Player.Teleport(new Vector3(10.5f, 0.35f, -5f), 0f);
            yield return WaitUnscaled(0.3f);
            bool savedL4 = Recording.TrySave();
            Check("L4 录像在静止地面保存", savedL4 && Recording.HasTrack);

            Recording.BeginAttempt();
            yield return WaitUnscaled(1.0f);
            Check("L4 门一在 A 被压时打开", MechanismById("G1") != null && MechanismById("G1").IsOpen);
            Check("L4 门二在 A 被压时仍关", MechanismById("G2") != null && !MechanismById("G2").IsOpen);

            yield return WalkToward(new Vector3(19f, 0f, -1f), 5f);
            Check("L4 本人趁门一开着进入凹室", Player.transform.position.x > 16.5f && Player.transform.position.x < 23f);

            yield return WaitUnscaled(2.6f);
            Check("L4 门二在 A 松开后打开", MechanismById("G2") != null && MechanismById("G2").IsOpen);

            yield return WalkToward(new Vector3(26.5f, 0f, -1f), 5f);
            Check("L4 本人实际穿过门二", Player.transform.position.x > 24f);

            EchoPlate weight = Room.FindPlate("W");
            Check("L4 重量板初始无箱", weight != null && !weight.Pressed);

            // 货区：走进箱子背后把它推到 W，门三才开
            yield return WalkToward(new Vector3(38.8f, 0f, -1f), 12f);
            Check("L4 货箱被本人推到 W", weight != null && weight.Pressed);
            Check("L4 门三在 W 被压时打开", MechanismById("G3") != null && MechanismById("G3").IsOpen);

            // 绕过停在 W 上的货箱，再走向出口
            yield return WalkToward(new Vector3(Player.transform.position.x, 0f, 0.5f), 2f);
            yield return WalkToward(new Vector3(43.5f, 0f, 0.5f), 6f);
            yield return WaitUnscaled(0.5f);
            Check("L4 本人进入出口后结算", LevelCompleted);

            StringBuilder json = new StringBuilder();
            json.Append("{\n  \"pass\": ").Append(pass ? "true" : "false").Append(",\n  \"checks\": [\n");
            for (int i = 0; i < checks.Count; i++)
            {
                json.Append("    \"").Append(checks[i].Replace("\"", "\\\"")).Append("\"");
                json.Append(i < checks.Count - 1 ? ",\n" : "\n");
            }
            json.Append("  ]\n}\n");

            string directory = Path.GetDirectoryName(_testPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(_testPath, json.ToString(), new UTF8Encoding(false));
            Debug.Log(json.ToString());

            Application.Quit(pass ? 0 : 1);
        }

        private IEnumerator RunScreenshots()
        {
            Screen.SetResolution(1600, 900, false);
            ShowTitle();
            yield return WaitUnscaled(1.0f);
            yield return Shot("01-title");

            StartLevel(0);
            yield return WaitUnscaled(1.0f);
            yield return Shot("02-l1-start");

            ToggleOverview();
            yield return WaitUnscaled(0.3f);
            yield return Shot("03-l1-overview");
            ToggleOverview();
            yield return WaitUnscaled(0.2f);

            Recording.BeginRecording();
            yield return WaitUnscaled(0.2f);
            Player.Teleport(new Vector3(1.8f, 0.35f, -8.6f), 0f);
            yield return WaitUnscaled(0.8f);
            Recording.TrySave();
            yield return WaitUnscaled(0.2f);
            Recording.BeginAttempt();
            yield return WaitUnscaled(1.4f);
            yield return Shot("04-l1-attempt");

            StartLevel(1);
            yield return WaitUnscaled(1.0f);
            yield return Shot("05-l4-start");

            ToggleOverview();
            yield return WaitUnscaled(0.3f);
            yield return Shot("06-l4-overview");
            ToggleOverview();
            yield return WaitUnscaled(0.2f);

            Recording.BeginRecording();
            yield return WaitUnscaled(0.2f);
            Player.Teleport(new Vector3(13f, 0.35f, -5f), 0f);
            yield return WaitUnscaled(4.0f);
            Player.Teleport(new Vector3(10.5f, 0.35f, -5f), 0f);
            yield return WaitUnscaled(0.3f);
            Recording.TrySave();
            yield return WaitUnscaled(0.2f);
            Recording.BeginAttempt();
            yield return WaitUnscaled(1.2f);
            yield return Shot("07-l4-attempt");
            Debug.Log(string.Format("L4 ATTEMPT t={0:0.00} player={1} gate={2} open={3}",
                Recording.Elapsed, Player.transform.position,
                MechanismById("G1").transform.position, MechanismById("G1").IsOpen));
            Player.Teleport(new Vector3(12.8f, 0.05f, -1f), 90f);
            yield return WaitUnscaled(0.3f);
            yield return Shot("08-l4-before-gate");
            Player.Teleport(new Vector3(19f, 0.05f, -1f), 90f);
            yield return WaitUnscaled(0.3f);
            yield return Shot("09-l4-alcove");
            Player.Teleport(new Vector3(31f, 0.05f, -1f), 90f);
            yield return WaitUnscaled(0.3f);
            yield return Shot("10-l4-cargo");

            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            Directory.CreateDirectory(_shotsDir);
            string path = Path.Combine(_shotsDir, name + ".png");
            ScreenCapture.CaptureScreenshot(path, 1);
            yield return null;
            yield return new WaitForEndOfFrame();
            Debug.Log("SCREENSHOT " + path);
        }
    }
}
