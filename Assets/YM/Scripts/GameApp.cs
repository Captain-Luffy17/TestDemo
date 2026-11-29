// 应用外壳：标题、两关的装载、按键状态机、总览、暂停、结算，以及自动化自测/截图入口。
// 关卡优先从烘焙好的场景装载（Assets/YM/Scenes/Levels/*.unity，可在编辑器里直接看和改）；
// 若该场景没进 Build Settings（例如还没烘焙），退回用代码现建，保证工程任何时候都能跑。

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YesterdaysMe.Game
{
    public partial class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }

        public Hud Hud;
        public PlayerActor Player;
        private readonly GhostActor[] _ghosts = new GhostActor[3];
        private readonly List<Vector3> _endingEchoes = new List<Vector3>();
        public GhostActor Ghost => _ghosts[0];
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
        private Coroutine _spawnRoutine;
        // 关卡来自烘焙场景时记下它的场景句柄；为空表示这一关是运行时现建的。
        private Scene _levelScene;
        private string _spawnedLevelId;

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
            for (int i = 0; i < _ghosts.Length; i++)
                _ghosts[i] = CreateGhost(i);
            Viewmodel = Viewmodel.Create(Palette, Camera);
            Hud = Hud.Create();
            Recording = gameObject.AddComponent<RecordingSystem>();
            Recording.Setup(this, Player, _ghosts);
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

        private GhostActor CreateGhost(int index)
        {
            int ghostLayer = Mathf.Max(0, LayerMask.NameToLayer("Ghost"));
            string numeral = new[] { "Ⅰ", "Ⅱ", "Ⅲ" }[index];
            GameObject root = new GameObject("Yesterday " + numeral);
            root.transform.SetParent(transform, false);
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
            glow.color = index == 0 ? Cyan : index == 1 ? Amber : new Color(0.72f, 0.62f, 1f);
            glow.intensity = 0.9f;
            glow.range = 4.5f;

            GameObject tagObject = new GameObject("Ghost Tag");
            tagObject.transform.SetParent(root.transform, false);
            tagObject.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            TextMesh tag = tagObject.AddComponent<TextMesh>();
            tag.text = numeral;
            tag.font = YmFonts.Ui;
            tag.fontSize = 72;
            tag.characterSize = 0.055f;
            tag.anchor = TextAnchor.MiddleCenter;
            tag.alignment = TextAlignment.Center;
            tag.color = glow.color;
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
            return ghost;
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
            foreach (GhostActor ghost in _ghosts)
                ghost.SetPresent(false);
            _endingEchoes.Clear();
            if (PlayerAvatar != null) PlayerAvatar.gameObject.SetActive(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);

            Camera.enabled = true;
            OverviewCamera.enabled = false;
            Camera.transform.position = new Vector3(0f, 1.55f, -8.5f);
            Camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.4f, 1.2f) - Camera.transform.position, Vector3.up);

            Hud.SetGameplayVisible(false);
            Hud.SetOverviewVisible(false);
            Hud.SetState(RecState.Prepare, 0f, 0, null);
            LockCursor(false);
            Hud.ShowOverlay("昨日的我",
                "闭馆后的记录楼。你能把自己的一段脚步留在昨天，\n让影子替你踩住一块板、压下一扇门。\n\nWASD 移动 · 鼠标看 · Space 跳跃\nR 录制 / 保存 · F 开始尝试 · T 重试本轮\nBackspace 清空记录 · Tab 全室总览 · Esc 暂停",
                "序章至尾声 · 可直接选关",
                ("开始值班", (Action)(() => StartLevel("L0"))),
                ("选关", (Action)ShowLevelMenu),
                ("交互测试", (Action)ShowLabs),
                ("退出", (Action)Quit));
        }

        private void ShowLabs()
        {
            Hud.ShowOverlay("交互测试", "单独试用镜光和渡车机关。", "",
                ("镜光测试房", (Action)(() => StartLevel(LevelCatalog.MirrorLabIndex))),
                ("渡车测试台", (Action)(() => StartLevel(LevelCatalog.FerryLabIndex))),
                ("返回", (Action)ShowTitle));
        }

        private void ShowLevelMenu()
        {
            Hud.ShowOverlay("选择房间", "从序章开始，或直接进入重点关卡测试交互。", "",
                ("L1 板桥", (Action)(() => StartLevel("L1"))),
                ("L2 镜光", (Action)(() => StartLevel("L2"))),
                ("L4 闸门", (Action)(() => StartLevel("L4"))),
                ("L5 推箱", (Action)(() => StartLevel("L5"))),
                ("更多关卡", (Action)ShowMoreLevels));
        }

        private void ShowMoreLevels()
        {
            Hud.ShowOverlay("选择房间", "归还房间有单影和三影两版。", "",
                ("L3 横桥", (Action)(() => StartLevel("L3"))),
                ("L6 双影", (Action)(() => StartLevel("L6"))),
                ("L7 渡车", (Action)(() => StartLevel("L7"))),
                ("L8 终关", (Action)ShowFinaleMenu),
                ("返回", (Action)ShowLevelMenu));
        }

        private void ShowFinaleMenu()
        {
            Hud.ShowOverlay("归还房间", "单影版验证光路与切换供电。三影版加入推箱、渡车和三段接力。", "",
                ("单影版", (Action)(() => StartLevel("L8Solo"))),
                ("三影版", (Action)(() => StartLevel("L8"))),
                ("返回", (Action)ShowMoreLevels));
        }

        private void StartLevel(string id)
        {
            int index = Array.FindIndex(LevelCatalog.All, level => level.Id == id);
            if (index >= 0)
                StartLevel(index);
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

            if (_spawnRoutine != null)
            {
                StopCoroutine(_spawnRoutine);
                _spawnRoutine = null;
            }

            bool sameLevel = Room != null && _spawnedLevelId == CurrentLevel.Id;
            if (sameLevel)
            {
                // 同一关重新开始（T 重试 / 从暂停菜单重试）：场景已经在了，复位状态比重新装载快，也不会闪一下。
                Room.Collect();
                Room.ResetState();
                FinishLevelSetup();
                return;
            }

            DestroyLevel();
            InLevel = false;

            // 场景是异步装载的：同步 LoadScene 返回时 isLoaded 仍可能是 false，所以统一走协程等它完成。
            if (HasBakedLevel(CurrentLevel))
            {
                _spawnRoutine = StartCoroutine(SpawnBakedLevelRoutine(CurrentLevel));
                return;
            }

            SpawnLevelFromCode(CurrentLevel);
            FinishLevelSetup();
        }

        /// <summary>有烘焙场景可装吗？打包里看 Build Settings；编辑器里场景文件在磁盘上也算。</summary>
        private bool HasBakedLevel(LevelDef level)
        {
            if (Application.CanStreamedLevelBeLoaded(level.Id))
                return true;
#if UNITY_EDITOR
            return File.Exists("Assets/YM/Scenes/Levels/" + level.Id + ".unity");
#else
            return false;
#endif
        }

        private IEnumerator SpawnBakedLevelRoutine(LevelDef level)
        {
            float startedAt = Time.realtimeSinceStartup;

#if UNITY_EDITOR
            // 编辑器里 Build Settings 可能还没保存到磁盘，直接按磁盘路径打开。
            if (!Application.CanStreamedLevelBeLoaded(level.Id) && TrySpawnBakedLevel(level))
            {
                _spawnRoutine = null;
                FinishLevelSetup();
                Debug.Log("YM level " + level.Id + " opened from disk in " +
                          ((Time.realtimeSinceStartup - startedAt) * 1000f).ToString("0.0") + " ms (baked=True)");
                yield break;
            }
#endif

            AsyncOperation operation = SceneManager.LoadSceneAsync(level.Id, LoadSceneMode.Additive);
            if (operation != null)
                yield return operation;

            Scene scene = SceneManager.GetSceneByName(level.Id);
            if (!BindBakedScene(scene, level))
            {
                // 场景在但用不了：退回代码现建，保证任何情况下都能进关。
                if (scene.IsValid() && scene.isLoaded)
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                        root.SetActive(false);
                    SceneManager.UnloadSceneAsync(scene);
                }
                SpawnLevelFromCode(level);
            }

            _spawnRoutine = null;
            FinishLevelSetup();
            Debug.Log("YM level " + level.Id + " loaded in " +
                      ((Time.realtimeSinceStartup - startedAt) * 1000f).ToString("0.0") + " ms (baked=" + _levelScene.IsValid() + ")");
        }

        /// <summary>关卡对象就位后的统一收尾：锚点、玩家、残影、录制绑定与 HUD。</summary>
        private void FinishLevelSetup()
        {
            Room.Anchor = CurrentLevel.Anchor;
            Room.AnchorYaw = CurrentLevel.AnchorYaw;
            Room.OverviewBounds = CurrentLevel.OverviewBounds;

            Player.gameObject.SetActive(true);
            Player.Teleport(CurrentLevel.Anchor, CurrentLevel.AnchorYaw);
            Recording.BindRoom(Room);
            if (CurrentLevel.Id == "Epilogue")
            {
                for (int i = 0; i < _endingEchoes.Count; i++)
                {
                    _ghosts[i].Apply(_endingEchoes[i], Quaternion.Euler(0f, 180f, 0f));
                    _ghosts[i].SetPresent(true);
                }
            }
            else
            {
                _endingEchoes.Clear();
            }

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
            Hud.SetHint(CurrentLevel.Id == "L0" || CurrentLevel.Id == "Epilogue"
                ? "WASD 移动 · 鼠标看 · Tab 总览 · Esc 暂停"
                : "WASD 移动 · E 交互 · R 录制/保存 · F 回放 · T 重试 · Backspace 撤回 · Tab 总览");
            Hud.SetState(RecState.Prepare, 0f, 0, Room);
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
            else if (def.Id == "L4")
                Hud.Toast("两扇门共用一条电路：A 被压住，门一开；压过再松开，门二才开");
        }

        private void DestroyLevel()
        {
            if (_levelScene.IsValid() && _levelScene.isLoaded)
                SceneManager.UnloadSceneAsync(_levelScene);
            _levelScene = default;
            _spawnedLevelId = null;

            // 运行时现建的房间挂在一个普通 GameObject 下，需要手动销毁；烘焙场景的物体由上面的卸载负责。
            if (LevelRoot != null)
                Destroy(LevelRoot);
            LevelRoot = null;
            Room = null;
        }

        /// <summary>装载烘焙好的关卡场景（场景名与关卡 Id 一致，例如 L1、L4）。没有烘焙时返回 false，调用方退回代码现建。</summary>
        private bool TrySpawnBakedLevel(LevelDef level)
        {
#if UNITY_EDITOR
            // 编辑器里不依赖 Build Settings：场景文件在磁盘上就能加性打开。
            // 这样组员拉下来直接按 Play 就能看到烘焙场景，不用先执行一遍烘焙或改打包设置。
            if (!Application.CanStreamedLevelBeLoaded(level.Id))
            {
                string editorPath = "Assets/YM/Scenes/Levels/" + level.Id + ".unity";
                if (!File.Exists(editorPath))
                    return false;

                Scene opened = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    editorPath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
                if (BindBakedScene(opened, level))
                    return true;

                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(opened, true);
                return false;
            }
#endif

            if (!Application.CanStreamedLevelBeLoaded(level.Id))
            {
                StringBuilder scenes = new StringBuilder();
                for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                    scenes.Append(SceneUtility.GetScenePathByBuildIndex(i)).Append("; ");
                Debug.Log("YM baked lookup failed id=" + level.Id + " buildScenes=" + scenes);
                return false;
            }

            SceneManager.LoadScene(level.Id, LoadSceneMode.Additive);
            Scene scene = SceneManager.GetSceneByName(level.Id);
            Debug.Log("YM baked load id=" + level.Id + " valid=" + scene.IsValid() + " loaded=" + scene.isLoaded +
                      " name='" + scene.name + "' roots=" + (scene.IsValid() ? scene.rootCount : -1));
            if (!scene.IsValid() || !scene.isLoaded)
                return false;

            return BindBakedScene(scene, level);
        }

        /// <summary>在已装载的场景里找到房间容器并接管；找不到就卸载并返回 false。</summary>
        private bool BindBakedScene(Scene scene, LevelDef level)
        {
            RoomRuntime found = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                found = root.GetComponentInChildren<RoomRuntime>(true);
                if (found != null)
                    break;
            }

            // Existing checkouts may still contain the graybox bake. Rebuild it from the
            // current level definition until the project is baked again in its own editor.
            if (found == null || !found.InteractionArtBaked)
                return false;

            LevelRoot = found.gameObject;
            _levelScene = scene;
            _spawnedLevelId = level.Id;
            Room = found;
            Room.Collect();
            return true;
        }

        /// <summary>退回路径：没有烘焙场景时用脚本现建。几何与机关和烘焙版本出自同一份 LevelDef.Build。</summary>
        private void SpawnLevelFromCode(LevelDef level)
        {
            LevelRoot = new GameObject("Level " + level.Id);
            Room = LevelRoot.AddComponent<RoomRuntime>();
            _spawnedLevelId = level.Id;
            Room.Anchor = level.Anchor;
            Room.AnchorYaw = level.AnchorYaw;
            Room.OverviewBounds = level.OverviewBounds;
            RoomBuilder builder = new RoomBuilder(Room, Palette);
            level.Build(builder);
            Room.Collect();
        }

        // ───────────────────────── 每帧输入与状态 ─────────────────────────

        private void Update()
        {
            if (!InLevel)
                return;

            Hud.SetState(Recording.State, Recording.Elapsed, Recording.TrackCount, Room);
            if (Viewmodel != null)
            {
                Viewmodel.SetMoving(Player.PlanarSpeed);
                Viewmodel.SetPropHeld(Room.MirrorLight != null);
            }
            if (PlayerAvatar != null) PlayerAvatar.SetSpeed(Player.PlanarSpeed);

            if (Input.GetKeyDown(KeyCode.Tab) && !Hud.OverlayVisible && !LevelCompleted && !Paused)
                ToggleOverview();

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (OverviewOpen)
                    ToggleOverview();
                else if (Paused && !Recording.ReplayBlocked)
                    Resume();
                else if (!LevelCompleted && !Hud.OverlayVisible)
                    OpenPause();
            }

            if (OverviewOpen || Paused || LevelCompleted || Hud.OverlayVisible)
                return;

            Recording.Tick(Time.deltaTime);
            if (Recording.ReplayBlocked)
                return;

            if (CurrentLevel.Id == "L0" || CurrentLevel.Id == "Epilogue" || CurrentLevel.Id == "FerryLab")
            {
                if (Input.GetKeyDown(KeyCode.T) || Player.transform.position.y < -8f)
                    StartLevel(CurrentLevelIndex);
                return;
            }

            if (Input.GetKeyDown(KeyCode.E))
                Recording.UseInteraction();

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
                Recording.UndoLastTrack();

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
                "Esc 继续 · 返回准备后可重录或撤回录像",
                ("继续", (Action)Resume),
                ("重试本轮", (Action)(() => { Resume(); Recording.RetryAttempt(); })),
                ("返回准备", (Action)(() => { Recording.ReturnToPrepare(); Resume(); })),
                ("清空记录", (Action)ConfirmClearRecording),
                ("返回标题", (Action)ShowTitle));
        }

        private void ConfirmClearRecording()
        {
            Hud.ShowOverlay("清空本房记录？", "这会删除保存的录像。", "",
                ("取消", (Action)OpenPause),
                ("确认清空", (Action)(() => { Recording.ClearTrack(); Resume(); })));
        }

        public void ShowReplayConflict(string reason)
        {
            Paused = true;
            Time.timeScale = 0f;
            Player.SetInputEnabled(false);
            LockCursor(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);
            Hud.ShowOverlay("回放中断", reason, "本轮停在发生冲突的时刻",
                ("返回准备", (Action)(() => { Recording.ReturnToPrepare(); Resume(); })),
                ("重试本轮", (Action)(() => { Recording.RetryAttempt(); Resume(); })),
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
                Room.Goals?.SetOverview(true, OverviewCamera, Player.transform.position);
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
                int tagCount = 7 + (Room != null ? Room.Plates.Count + Room.Mechanisms.Count : 0);
                Hud.EnsureTags(tagCount);
                UpdateOverviewTags();
            }
            else
            {
                Room.Goals?.SetOverview(false, OverviewCamera, Player.transform.position);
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
            foreach (GhostActor ghost in _ghosts)
                if (ghost.Present)
                    SetWorldTag(ref index, ghost.transform.position + Vector3.up * 2.0f, ghost.Tag.text + " 昨天", ghost.Tag.color);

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

        public bool NotifyExitReached()
        {
            if (!InLevel || LevelCompleted)
                return false;

            MirrorLightPuzzle mirror = Room.MirrorLight;
            if (Room.Ferry != null && !Room.Ferry.Arrived)
                return false;
            if (Room.Goals != null && (!Room.Goals.ExitReady ||
                (Room.Goals.RequireAttempt && Recording.State != RecState.Attempt)))
                return false;
            if (mirror != null && (Recording.State != RecState.Attempt || !mirror.MountedByEcho ||
                !mirror.ReceiverLit))
                return false;
            LevelCompleted = true;
            Recording.NotifyComplete();
            Time.timeScale = 0f;
            LockCursor(false);
            if (Viewmodel != null) Viewmodel.SetVisible(false);

            if (CurrentLevel.NextLevelId != null)
            {
                if (CurrentLevel.NextLevelId == "Epilogue")
                    CaptureEndingEchoes();
                string next = CurrentLevel.NextLevelId;
                Hud.ShowOverlay("交接完成", CurrentLevel.Title, "",
                    ("下一间", next == "L8" ? (Action)ShowFinaleMenu : () => StartLevel(next)),
                    ("重玩本房", (Action)(() => StartLevel(CurrentLevelIndex))),
                    ("返回标题", (Action)ShowTitle));
            }
            else
            {
                string message = CurrentLevel.Id == "Epilogue" ? "你走进晨光。值班楼的交接已经完成。"
                    : CurrentLevel.Title + " · 已完成";
                Hud.ShowOverlay("交接完成", message, "",
                    ("重玩本房", (Action)(() => StartLevel(CurrentLevelIndex))),
                    ("返回标题", (Action)ShowTitle));
            }
            return true;
        }

        private void CaptureEndingEchoes()
        {
            _endingEchoes.Clear();
            // Project the last recorded positions onto the space behind the observation window.
            Vector3 first = _ghosts[0].transform.position;
            for (int i = 0; i < Recording.TrackCount; i++)
            {
                Vector3 displacement = _ghosts[i].transform.position - first;
                _endingEchoes.Add(new Vector3(4f + Mathf.Clamp(displacement.x * 0.55f, -2f, 5f), 0f,
                    3.6f + Mathf.Clamp(displacement.z * 0.28f, -0.7f, 1.7f)));
            }
        }

        public void Quit()
        {
            Application.Quit();
        }

        // ───────────────────────── 自动化：自测与截图 ─────────────────────────

        /// <summary>自动化测试专用：沿地面走向目标点，受真实碰撞约束，撞门/缺口就停住。</summary>
        private IEnumerator WalkToward(Vector3 target, float seconds, float arrival = 0.35f)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !Recording.ReplayBlocked)
            {
                // 走进出口会冻结 timeScale；测试协程不能因此停住。
                if (LevelCompleted)
                    yield break;
                float dt = Time.timeScale > 0f ? Time.deltaTime : 0.02f;
                Vector3 position = Player.transform.position;
                Vector3 delta = new Vector3(target.x - position.x, 0f, target.z - position.z);
                if (delta.magnitude < arrival)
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

            bool storyOnly = Array.IndexOf(Environment.GetCommandLineArgs(), "-ymstoryonly") >= 0;
            if (!storyOnly)
            {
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
                Check("L1 桥展开", bridge != null && bridge.IsOpen);
                Check("L1 展开后各节踏面与两岸齐平", bridge.BridgeLeaves != null &&
                    Array.TrueForAll(bridge.BridgeLeaves, leaf => Mathf.Abs(leaf.GetComponent<BoxCollider>().bounds.max.y) < 0.012f));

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
                Check("L4 压住 A 时只有门一线路点亮", Room.Relay.FirstLine.sharedMaterial == Room.Relay.Energized &&
                    Room.Relay.SecondLine.sharedMaterial == Room.Relay.Idle);

                yield return WalkToward(new Vector3(19f, 0f, -1f), 5f);
                Check("L4 本人趁门一开着进入凹室", Player.transform.position.x > 16.5f && Player.transform.position.x < 23f);

                yield return WaitUnscaled(2.6f);
                Check("L4 门二在 A 松开后打开", MechanismById("G2") != null && MechanismById("G2").IsOpen);
                Check("L4 松开 A 后供电从门一转到门二", Room.Relay.FirstLine.sharedMaterial == Room.Relay.Idle &&
                    Room.Relay.SecondLine.sharedMaterial == Room.Relay.Energized);

                yield return WalkToward(new Vector3(26.5f, 0f, -1f), 5f);
                Check("L4 本人实际穿过门二", Player.transform.position.x > 24f);

                EchoPlate weight = Room.FindPlate("W");
                Check("L4 重量板初始无箱", weight != null && !weight.Pressed);
                CrateController crate = Room.Crates[0];
                Quaternion wheelBefore = crate.Wheels[0].rotation;
                Quaternion needleBefore = weight.Dial.rotation;

                // 货区：走进箱子背后把它推到 W，门三才开
                yield return WalkToward(new Vector3(38.8f, 0f, -1f), 12f);
                Check("L4 货箱被本人推到 W", weight != null && weight.Pressed);
                Check("L4 门三在 W 被压时打开", MechanismById("G3") != null && MechanismById("G3").IsOpen);
                Check("L4 箱轮随距离转动，秤针随负载偏转", Quaternion.Angle(crate.Wheels[0].rotation, wheelBefore) > 2f &&
                    Quaternion.Angle(weight.Dial.rotation, needleBefore) > 45f);

                // 绕过停在 W 上的货箱，再走向出口
                yield return WalkToward(new Vector3(Player.transform.position.x, 0f, 0.5f), 2f);
                yield return WalkToward(new Vector3(43.5f, 0f, 0.5f), 6f);
                yield return WaitUnscaled(0.5f);
                Check("L4 本人进入出口后结算", LevelCompleted);

                yield return RunMirrorLightChecks(Check);
                yield return RunFerryChecks(Check);
            }
            yield return RunStoryChecks(Check);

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

            StartLevel(LevelCatalog.MirrorLabIndex);
            yield return WaitUnscaled(0.6f);
            MirrorLightPuzzle picture = Room.MirrorLight;
            UseAt(picture.MirrorHome, 2.05f);
            UseAt(picture.Rack, 2.05f);
            UseAt(picture.LampHome, -2.05f);
            UseAt(picture.Socket, -2.05f);
            yield return WaitUnscaled(1f);
            Player.Teleport(new Vector3(6.45f, 0.05f, 1.75f), 52f);
            yield return WaitUnscaled(0.15f);
            yield return Shot("11-mirror-optics");
            Player.Teleport(new Vector3(7.30f, 0.05f, -4.15f), 30f);
            yield return WaitUnscaled(0.15f);
            yield return Shot("12-lamp-dock");
            ToggleOverview();
            yield return WaitUnscaled(0.2f);
            yield return Shot("13-mirror-overview");

            StartLevel(LevelCatalog.FerryLabIndex);
            yield return WaitUnscaled(0.6f);
            ToggleOverview();
            yield return WaitUnscaled(0.2f);
            yield return Shot("14-ferry-overview");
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
