// 昨日的我 · 可玩灰盒 v0.2
// 公共类型：关卡定义、材质调色板、房间构建器。
// 设计依据：2026-11-18《昨日的我 游戏设计与四人开发提案》——“留在昨天”与“错时门廊”两间房。
// 本文件不直接决定玩法，只负责把“数据化的房间”变成 Unity 里的方块、灯和机关。

using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>机关的触发方式：按下即成立 / 曾经按下再松开才成立。</summary>
    public enum PlateMode
    {
        Pressed,       // 有人或影子持续占板时打开（可配一段离板宽限）
        ReleasedOnce   // 板曾经被压下、现在已松开时打开（L4 的“门二”）
    }

    /// <summary>一整间房的数据：入口、目标、构建函数与总览边界。</summary>
    public class LevelDef
    {
        public string Id;
        public string Title;
        public string Subtitle;
        public string Objective;
        public Vector3 Anchor;       // 玩家与每段录像共同的起点（脚底位置）
        public float AnchorYaw;      // 起点朝向（度）
        public Bounds OverviewBounds;
        public Action<RoomBuilder> Build;
    }

    /// <summary>静态地面标记：只有踩在这些面上才允许保存一段录像。</summary>
    public class StaticFloor : MonoBehaviour { }

    /// <summary>让世界里的文字标签始终面向摄像机，方便玩家在灰盒里认清机关。</summary>
    public class BillboardLabel : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 toCamera = transform.position - cam.transform.position;
            if (toCamera.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
        }
    }

    /// <summary>中文字体：优先使用系统里的微软雅黑，找不到时退回 Unity 内置字体。</summary>
    public static class YmFonts
    {
        public static Font Ui;

        public static void Init()
        {
            if (Ui != null) return;
            Ui = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "PingFang SC", "Arial" },
                32);
            if (Ui == null)
                Ui = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }

    /// <summary>整栋记录楼的材质：潮湿混凝土、磨砂玻璃、旧铜、回声板的青色。</summary>
    public class Palette
    {
        public Material Floor;
        public Material FloorAlt;
        public Material Edge;
        public Material Wall;
        public Material WallDark;
        public Material Glass;
        public Material PlateBase;
        public Material PlateOn;
        public Material PlateOff;
        public Material Bridge;
        public Material Gate;
        public Material GateOpen;
        public Material Portal;
        public Material Ghost;
        public Material Player;
        public Material Metal;
        public Material LampWarm;
        public Material LampCyan;
        public Material LampGreen;
        public Material LampRed;
        public Material PipeMetal;
        public Material Rust;
        public Material Trim;
        public Material HazardYellow;
        public Material HazardBlack;
        public Material Wood;
        public Material Paper;
        public Material WindowGlow;
        public Material Cable;
        public Material Puddle;
        public Material CrateBody;
        public Material CrateEdge;

        public Palette()
        {
            Floor = Make("Floor", new Color(0.215f, 0.255f, 0.285f), 0.05f, 0.12f);
            FloorAlt = Make("FloorAlt", new Color(0.245f, 0.285f, 0.315f), 0.02f, 0.08f);
            Edge = Emissive("EdgeStrip", new Color(0.10f, 0.22f, 0.24f), new Color(0.16f, 0.52f, 0.55f), 0.35f);
            Wall = Make("Wall", new Color(0.255f, 0.295f, 0.325f), 0.02f, 0.10f);
            WallDark = Make("WallDark", new Color(0.155f, 0.185f, 0.205f), 0.02f, 0.06f);
            Glass = Transparent("Glass", new Color(0.52f, 0.72f, 0.76f, 0.16f));
            PlateBase = Make("PlateBase", new Color(0.12f, 0.15f, 0.16f), 0.35f, 0.45f);
            PlateOff = Emissive("PlateOff", new Color(0.08f, 0.20f, 0.22f), new Color(0.08f, 0.24f, 0.26f), 0.25f);
            PlateOn = Emissive("PlateOn", new Color(0.35f, 0.95f, 0.88f), new Color(0.30f, 1.10f, 0.95f), 1.7f);
            Bridge = Make("Bridge", new Color(0.42f, 0.34f, 0.21f), 0.45f, 0.35f);
            Gate = Make("Gate", new Color(0.38f, 0.16f, 0.13f), 0.35f, 0.30f);
            GateOpen = Make("GateOpen", new Color(0.24f, 0.32f, 0.28f), 0.35f, 0.30f);
            Portal = Emissive("PortalGlow", new Color(0.95f, 0.66f, 0.28f), new Color(1.0f, 0.62f, 0.22f), 1.2f);
            Ghost = TransparentEmissive("Ghost", new Color(0.28f, 0.92f, 0.92f, 0.42f), new Color(0.10f, 0.55f, 0.55f));
            Player = Make("PlayerBody", new Color(0.86f, 0.66f, 0.30f), 0.05f, 0.35f);
            Metal = Make("Metal", new Color(0.28f, 0.31f, 0.33f), 0.65f, 0.55f);
            LampWarm = Emissive("LampWarm", new Color(1f, 0.72f, 0.40f), new Color(1f, 0.62f, 0.28f), 1.6f);
            LampCyan = Emissive("LampCyan", new Color(0.4f, 0.95f, 0.9f), new Color(0.3f, 1f, 0.9f), 1.4f);
            LampGreen = Emissive("LampGreen", new Color(0.4f, 0.95f, 0.55f), new Color(0.25f, 1f, 0.45f), 1.4f);
            LampRed = Emissive("LampRed", new Color(0.95f, 0.35f, 0.28f), new Color(1f, 0.22f, 0.16f), 1.2f);
            PipeMetal = Make("PipeMetal", new Color(0.34f, 0.37f, 0.39f), 0.70f, 0.45f);
            Rust = Make("Rust", new Color(0.36f, 0.24f, 0.18f), 0.20f, 0.25f);
            Trim = Make("Trim", new Color(0.12f, 0.14f, 0.16f), 0.50f, 0.40f);
            HazardYellow = Emissive("HazardYellow", new Color(0.95f, 0.75f, 0.20f), new Color(0.60f, 0.45f, 0.10f), 0.25f);
            HazardBlack = Make("HazardBlack", new Color(0.06f, 0.06f, 0.06f), 0.20f, 0.20f);
            Wood = Make("Wood", new Color(0.36f, 0.27f, 0.18f), 0.05f, 0.20f);
            Paper = Make("Paper", new Color(0.75f, 0.70f, 0.58f), 0f, 0.10f);
            WindowGlow = Emissive("WindowGlow", new Color(0.35f, 0.50f, 0.70f), new Color(0.30f, 0.50f, 0.80f), 1.30f);
            Cable = Make("Cable", new Color(0.10f, 0.10f, 0.10f), 0.10f, 0.30f);
            Puddle = Transparent("Puddle", new Color(0.10f, 0.16f, 0.20f, 0.45f));
            CrateBody = Make("CrateBody", new Color(0.33f, 0.28f, 0.22f), 0.20f, 0.30f);
            CrateEdge = Make("CrateEdge", new Color(0.18f, 0.16f, 0.13f), 0.40f, 0.40f);
        }

        private static Material Make(string name, Color color, float metallic, float smoothness)
        {
            // 无图形设备（-nographics 自测）时 Standard shader 不可用：返回 null，让逻辑继续跑。
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                return null;
            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }

        private static Material Emissive(string name, Color color, Color emission, float intensity)
        {
            Material material = Make(name, color, 0.1f, 0.4f);
            if (material == null)
                return null;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission * intensity);
            return material;
        }

        private static Material Transparent(string name, Color color)
        {
            Material material = Make(name, color, 0.1f, 0.85f);
            if (material == null)
                return null;
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 1);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            return material;
        }

        private static Material TransparentEmissive(string name, Color color, Color emission)
        {
            Material material = Transparent(name, color);
            if (material == null)
                return null;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            return material;
        }
    }

    /// <summary>把一关的数据落成场景对象；同时收集机关引用交给 RoomRuntime 每帧驱动。</summary>
    public class RoomBuilder
    {
        private readonly RoomRuntime _room;
        private readonly Palette _palette;

        public RoomBuilder(RoomRuntime room, Palette palette)
        {
            _room = room;
            _palette = palette;
        }

        public Transform Root => _room.transform;

        public GameObject Box(string name, Vector3 center, Vector3 size, Material material, int layer, bool withCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(_room.transform, false);
            obj.transform.position = center;
            obj.transform.localScale = size;
            obj.layer = layer;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : _palette.Wall;
            if (!withCollider)
                UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
            return obj;
        }

        public GameObject Floor(string name, float x0, float x1, float z0, float z1, Material material)
        {
            GameObject floor = Box(name, new Vector3((x0 + x1) * 0.5f, -0.25f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, 0.5f, z1 - z0), material != null ? material : _palette.Floor, 0, true);
            floor.AddComponent<StaticFloor>();
            return floor;
        }

        public void Wall(string name, float x0, float x1, float z0, float z1, float height, Material material)
        {
            // 高墙放在 Cutaway 层：第一人称仍然可见并可碰撞，2.5D 总览相机把它隐藏，形成剖面。
            int layer = height >= 2.0f ? 11 : 0;
            Material wallMaterial = material != null ? material : _palette.Wall;
            Box(name, new Vector3((x0 + x1) * 0.5f, height * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, height, z1 - z0), wallMaterial, layer, true);

            // 剖面不应该是“一堵墙整片消失”：总览里留 0.85 米的墙裙，
            // 房间边界、走廊宽度、门洞位置才看得出来。墙裙完全包在高墙体内，不影响碰撞和通行。
            if (height >= 2.0f)
            {
                Box(name + " (section skirt)",
                    new Vector3((x0 + x1) * 0.5f, 0.425f, (z0 + z1) * 0.5f),
                    new Vector3(x1 - x0, 0.85f, z1 - z0), wallMaterial, 0, false);
            }
        }

        public void Glass(string name, float x0, float x1, float z0, float z1, float height)
        {
            Box(name, new Vector3((x0 + x1) * 0.5f, height * 0.5f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, height, z1 - z0), _palette.Glass, 0, true);
        }

        /// <summary>地面提示灯带：帮助玩家看清“过去”和“现在”的两条路线。</summary>
        public void Strip(string name, float x0, float x1, float z, float y, Color color)
        {
            Shader shader = Shader.Find("Standard");
            Material mat = shader != null ? new Material(shader) : null;
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.color = color;
                mat.SetColor("_EmissionColor", color * 1.1f);
            }
            Box(name, new Vector3((x0 + x1) * 0.5f, y, z), new Vector3(x1 - x0, 0.02f, 0.08f), mat, 0, false);
        }

        /// <summary>沿 z 方向铺一条灯带，用来标出缺口边沿或支路入口。</summary>
        public void StripAcross(string name, float z0, float z1, float x, float y, Color color)
        {
            Shader shader = Shader.Find("Standard");
            Material mat = shader != null ? new Material(shader) : null;
            if (mat != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.color = color;
                mat.SetColor("_EmissionColor", color * 1.1f);
            }
            Box(name, new Vector3(x, y, (z0 + z1) * 0.5f), new Vector3(0.08f, 0.02f, z1 - z0), mat, 0, false);
        }

        public EchoPlate Plate(string id, string label, Vector3 center, Vector2 size)
        {
            // 板本身是一块矮而实的地面：玩家可以站上去，保存射线也能把它当作静止地面。
            // 影子与 Default 层不碰撞，所以影子的脚不会卡在板边。
            GameObject baseGo = Box("Plate " + id, center + Vector3.down * 0.06f,
                new Vector3(size.x, 0.18f, size.y), _palette.PlateBase, 0, true);
            baseGo.AddComponent<StaticFloor>();
            GameObject top = Box("Plate surface " + id, center + Vector3.up * 0.04f,
                new Vector3(size.x * 0.88f, 0.06f, size.y * 0.88f), _palette.PlateOff, 0, false);

            EchoPlate plate = baseGo.AddComponent<EchoPlate>();
            plate.Id = id;
            plate.Label = label;
            plate.SurfaceCenter = center;
            plate.HalfExtents = new Vector3(size.x * 0.5f, 0.75f, size.y * 0.5f);
            plate.TopRenderer = top.GetComponent<MeshRenderer>();
            plate.OnMaterial = _palette.PlateOn;
            plate.OffMaterial = _palette.PlateOff;

            Light lamp = NewLight("Plate lamp " + id, center + Vector3.up * 1.7f, new Color(0.35f, 1f, 0.9f), 1.2f, 5f);
            plate.Lamp = lamp;
            Box("Plate lamp housing " + id, center + Vector3.up * 1.78f, new Vector3(0.5f, 0.08f, 0.18f), _palette.PlateBase, 0, false);
            _room.Plates.Add(plate);
            return plate;
        }

        public Mechanism Gate(string id, string label, Vector3 center, Vector3 size, string plateId, PlateMode mode, float releaseGrace)
        {
            Mechanism gate = MakeMechanism(id, label, center, size, plateId, mode, releaseGrace,
                Vector3.up * (size.y + 0.45f), _palette.Gate, _palette.GateOpen,
                new Color(1f, 0.35f, 0.25f), new Color(0.35f, 1f, 0.55f));
            // 固定在门楣上的指示灯：玩家从值班廊走过来时，不用读 HUD 也能看到门一/门二的状态。
            GameObject indicator = Box("Gate indicator " + id,
                center + Vector3.up * (size.y * 0.5f + 0.35f) + Vector3.left * (size.x * 0.5f + 0.04f),
                new Vector3(0.05f, 0.16f, 1.6f), _palette.LampRed, 0, false);
            gate.IndicatorRenderer = indicator.GetComponent<MeshRenderer>();
            gate.IndicatorClosed = _palette.LampRed;
            gate.IndicatorOpen = _palette.LampGreen;
            return gate;
        }

        public Mechanism Bridge(string id, string label, Vector3 retractedCenter, Vector3 size, string plateId, Vector3 openOffset)
        {
            Mechanism bridge = MakeMechanism(id, label, retractedCenter, size, plateId, PlateMode.Pressed, 0.15f,
                openOffset, _palette.Bridge, _palette.Bridge,
                new Color(1f, 0.55f, 0.2f), new Color(0.45f, 1f, 0.6f));
            bridge.Speed = 9f; // 缺口桥要在一秒左右铺好，否则玩家会以为它不会动
            return bridge;
        }

        private Mechanism MakeMechanism(string id, string label, Vector3 center, Vector3 size, string plateId, PlateMode mode,
            float releaseGrace, Vector3 openOffset, Material closedMat, Material openMat, Color lampOff, Color lampOn)
        {
            GameObject body = Box("Mechanism " + id, center, size, closedMat, 10, true);
            Rigidbody bodyRb = body.AddComponent<Rigidbody>();
            bodyRb.isKinematic = true;
            bodyRb.useGravity = false;

            Mechanism mechanism = body.AddComponent<Mechanism>();
            mechanism.Id = id;
            mechanism.Label = label;
            mechanism.PlateId = plateId;
            mechanism.Mode = mode;
            mechanism.ReleaseGrace = releaseGrace;
            mechanism.OpenOffset = openOffset;
            mechanism.ClosedMaterial = closedMat;
            mechanism.OpenMaterial = openMat;
            mechanism.BodyRenderer = body.GetComponent<MeshRenderer>();
            mechanism.BodyRigidbody = bodyRb;

            Light lamp = NewLight("Mechanism lamp " + id, center + Vector3.up * (size.y * 0.5f + 0.5f),
                lampOff, 0.9f, 4.5f);
            mechanism.Lamp = lamp;
            mechanism.LampOffColor = lampOff;
            mechanism.LampOnColor = lampOn;
            mechanism.StripRenderer = Box("Mechanism strip " + id,
                center + Vector3.up * (size.y * 0.5f + 0.22f) + Vector3.forward * (size.z * 0.5f + 0.02f),
                new Vector3(size.x * 0.7f, 0.06f, 0.04f), closedMat, 0, false).GetComponent<MeshRenderer>();
            _room.Mechanisms.Add(mechanism);
            return mechanism;
        }

        public ExitZone Exit(string label, Vector3 center, Vector3 size)
        {
            GameObject root = new GameObject("Exit " + label);
            root.transform.SetParent(_room.transform, false);
            root.transform.position = center;

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = size;

            Box("Exit glow " + label, center + Vector3.right * (size.x * 0.5f - 0.05f),
                new Vector3(0.06f, size.y * 0.9f, size.z * 0.9f), _palette.Portal, 0, false);
            Box("Exit lintel " + label, center + Vector3.up * (size.y * 0.5f + 0.18f),
                new Vector3(size.x + 0.5f, 0.25f, size.z + 0.5f), _palette.Metal, 0, true);
            NewLight("Exit light " + label, center + Vector3.up * size.y * 0.8f,
                new Color(1f, 0.7f, 0.38f), 1.0f, 6f);

            ExitZone zone = root.AddComponent<ExitZone>();
            zone.HalfExtents = size * 0.5f;
            _room.Exit = zone;
            return zone;
        }


        // ------------------------- 场景细节 -------------------------

        /// <summary>管线和线缆：两点之间的一根圆柱，不带碰撞。</summary>
        public void Pipe(string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            Vector3 delta = b - a;
            if (delta.sqrMagnitude < 0.0001f)
                return;
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(Root, false);
            obj.transform.position = (a + b) * 0.5f;
            obj.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            obj.transform.localScale = new Vector3(radius * 2f, delta.magnitude * 0.5f, radius * 2f);
            obj.layer = 11; // 管线贴墙，2.5D 剖面里一起隐藏
            UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
            obj.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : _palette.PipeMetal;
        }

        public void Panel(string name, Vector3 center, Vector3 size, Material material)
        {
            Box(name, center, size, material != null ? material : _palette.Trim, 11, false);
        }

        public void Locker(string name, Vector3 center, float width, float height, float depth)
        {
            Box(name, center + Vector3.up * height * 0.5f, new Vector3(width, height, depth), _palette.Trim, 0, true);
            int doors = Mathf.Max(1, Mathf.RoundToInt(width / 0.55f));
            float doorWidth = width / doors;
            for (int i = 0; i < doors; i++)
            {
                float x = center.x - width * 0.5f + doorWidth * (i + 0.5f);
                Box(name + " door " + i, new Vector3(x, center.y + height * 0.5f, center.z - depth * 0.5f - 0.02f),
                    new Vector3(doorWidth * 0.86f, height * 0.88f, 0.03f), _palette.PipeMetal, 0, false);
                Box(name + " handle " + i, new Vector3(x + doorWidth * 0.3f, center.y + height * 0.5f, center.z - depth * 0.5f - 0.05f),
                    new Vector3(0.04f, 0.18f, 0.03f), _palette.Metal, 0, false);
            }
        }

        public void CrateProp(string name, Vector3 center, float size)
        {
            Box(name, center + Vector3.up * size * 0.5f, new Vector3(size, size, size), _palette.Wood, 0, true);
            for (int i = 0; i < 4; i++)
            {
                float dx = (i % 2 == 0 ? -1f : 1f) * size * 0.48f;
                float dz = (i < 2 ? -1f : 1f) * size * 0.48f;
                Box(name + " brace " + i, center + new Vector3(dx, size * 0.5f, dz),
                    new Vector3(0.06f, size, 0.06f), _palette.CrateEdge, 0, false);
            }
        }

        public void Barrel(string name, Vector3 basePosition, float radius, float height, Material material)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(Root, false);
            obj.transform.position = basePosition + Vector3.up * height * 0.5f;
            obj.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            obj.GetComponent<MeshRenderer>().sharedMaterial = material != null ? material : _palette.Rust;
        }

        public void Bench(string name, Vector3 center, float length)
        {
            Box(name + " seat", center + Vector3.up * 0.45f, new Vector3(length, 0.10f, 0.55f), _palette.Wood, 0, true);
            Box(name + " leg A", center + new Vector3(-length * 0.38f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.45f), _palette.Metal, 0, false);
            Box(name + " leg B", center + new Vector3(length * 0.38f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.45f), _palette.Metal, 0, false);
        }

        /// <summary>一段实心楼梯；每一级都带 StaticFloor，可以在上面保存录像。</summary>
        public void Stairs(string name, Vector3 start, int steps, float rise, float run, float width, bool alongX, Material material)
        {
            for (int i = 0; i < steps; i++)
            {
                float top = start.y + rise * (i + 1);
                Vector3 center = alongX
                    ? new Vector3(start.x + run * (i + 0.5f), top * 0.5f, start.z + width * 0.5f)
                    : new Vector3(start.x + width * 0.5f, top * 0.5f, start.z + run * (i + 0.5f));
                Vector3 size = alongX
                    ? new Vector3(run, top, width)
                    : new Vector3(width, top, run);
                GameObject step = Box(name + " step " + i, center, size, material != null ? material : _palette.FloorAlt, 0, true);
                step.AddComponent<StaticFloor>();
            }
        }

        /// <summary>带栏杆的高架走道；地板可站立，栏杆只做视觉，不挡人。</summary>
        public void Catwalk(string name, float x0, float x1, float z0, float z1, float y)
        {
            GameObject floor = Box(name, new Vector3((x0 + x1) * 0.5f, y - 0.12f, (z0 + z1) * 0.5f),
                new Vector3(x1 - x0, 0.24f, z1 - z0), _palette.FloorAlt, 0, true);
            floor.AddComponent<StaticFloor>();

            for (float x = x0 + 0.2f; x <= x1; x += 2f)
            {
                Box(name + " post " + x, new Vector3(x, y + 0.55f, z0 + 0.06f), new Vector3(0.06f, 1.1f, 0.06f), _palette.Metal, 0, false);
                Box(name + " post " + x + "b", new Vector3(x, y + 0.55f, z1 - 0.06f), new Vector3(0.06f, 1.1f, 0.06f), _palette.Metal, 0, false);
            }
            Box(name + " rail A", new Vector3((x0 + x1) * 0.5f, y + 1.02f, z0 + 0.06f), new Vector3(x1 - x0, 0.05f, 0.05f), _palette.Metal, 0, false);
            Box(name + " rail B", new Vector3((x0 + x1) * 0.5f, y + 1.02f, z1 - 0.06f), new Vector3(x1 - x0, 0.05f, 0.05f), _palette.Metal, 0, false);
            Box(name + " mid A", new Vector3((x0 + x1) * 0.5f, y + 0.55f, z0 + 0.06f), new Vector3(x1 - x0, 0.04f, 0.04f), _palette.Metal, 0, false);
            Box(name + " mid B", new Vector3((x0 + x1) * 0.5f, y + 0.55f, z1 - 0.06f), new Vector3(x1 - x0, 0.04f, 0.04f), _palette.Metal, 0, false);
        }

        /// <summary>带冷光的窗：框、玻璃和窗外发光面，给室内一个远景光源。</summary>
        public void Window(string name, float x0, float x1, float y0, float y1, float z, Material glass)
        {
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            Box(name + " glow", new Vector3(cx, cy, z + 0.08f), new Vector3(x1 - x0, y1 - y0, 0.05f), _palette.WindowGlow, 11, false);
            Box(name + " glass", new Vector3(cx, cy, z), new Vector3(x1 - x0, y1 - y0, 0.04f), glass != null ? glass : _palette.Glass, 11, false);
            Box(name + " frame top", new Vector3(cx, y1, z), new Vector3(x1 - x0 + 0.2f, 0.12f, 0.14f), _palette.Trim, 11, true);
            Box(name + " frame bottom", new Vector3(cx, y0, z), new Vector3(x1 - x0 + 0.2f, 0.12f, 0.14f), _palette.Trim, 11, true);
            Box(name + " frame left", new Vector3(x0, cy, z), new Vector3(0.12f, y1 - y0, 0.14f), _palette.Trim, 11, true);
            Box(name + " frame right", new Vector3(x1, cy, z), new Vector3(0.12f, y1 - y0, 0.14f), _palette.Trim, 11, true);
            NewLight(name + " light", new Vector3(cx, cy, z - 0.6f), new Color(0.45f, 0.62f, 0.9f), 1.1f, 10f);
        }

        /// <summary>黄黑警示带：缺口和货台边沿的视觉提示。</summary>
        public void WarningTape(string name, float x0, float x1, float z, float y)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 0.6f));
            float width = (x1 - x0) / count;
            for (int i = 0; i < count; i++)
            {
                Material material = i % 2 == 0 ? _palette.HazardYellow : _palette.HazardBlack;
                Box(name + " " + i, new Vector3(x0 + width * (i + 0.5f), y, z),
                    new Vector3(width * 0.96f, 0.02f, 0.42f), material, 0, false);
            }
        }

        /// <summary>可推动的货物箱：沿 x 轴在 minX..maxX 之间滑动，W 重量板只认它。</summary>
        public CrateController Crate(string id, Vector3 center, Vector3 size, float minX, float maxX)
        {
            GameObject root = Box("Crate " + id, center, size, _palette.CrateBody, 0, true);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            CrateController crate = root.AddComponent<CrateController>();
            crate.StartPosition = center;
            crate.MinX = minX;
            crate.MaxX = maxX;
            crate.Body = body;

            for (int i = 0; i < 4; i++)
            {
                float dx = (i % 2 == 0 ? -1f : 1f) * size.x * 0.46f;
                float dz = (i < 2 ? -1f : 1f) * size.z * 0.46f;
                Box("Crate brace " + id + " " + i, center + new Vector3(dx, 0f, dz),
                    new Vector3(0.07f, size.y, 0.07f), _palette.CrateEdge, 0, false);
            }
            Box("Crate band " + id, center + Vector3.up * size.y * 0.22f,
                new Vector3(size.x + 0.02f, 0.08f, size.z + 0.02f), _palette.LampWarm, 0, false);
            _room.Crates.Add(crate);
            return crate;
        }

        public Light NewLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(_room.transform, false);
            obj.transform.position = position;
            Light light = obj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity * 1.45f;
            light.range = range * 1.15f;
            light.shadows = LightShadows.None;
            if (position.y > 2.5f)
                Box("Light Fixture", position + Vector3.up * 0.06f, new Vector3(0.52f, 0.05f, 0.52f), _palette.LampWarm, 0, false);
            return light;
        }

        public void WorldLabel(string text, Vector3 position, Color color, float charSize)
        {
            GameObject obj = new GameObject("Label " + text);
            obj.transform.SetParent(_room.transform, false);
            obj.transform.position = position;
            TextMesh mesh = obj.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = YmFonts.Ui;
            mesh.fontSize = 64;
            mesh.characterSize = charSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
            if (YmFonts.Ui != null)
                renderer.sharedMaterial = YmFonts.Ui.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            obj.AddComponent<BillboardLabel>();
        }
    }

    /// <summary>把一个房间里的所有机关与出口集中起来，每帧统一推进，复位时统一清空。</summary>
    public class RoomRuntime : MonoBehaviour
    {
        public readonly List<EchoPlate> Plates = new List<EchoPlate>();
        public readonly List<Mechanism> Mechanisms = new List<Mechanism>();
        public readonly List<CrateController> Crates = new List<CrateController>();
        public ExitZone Exit;
        public Vector3 Anchor;
        public float AnchorYaw;
        public Bounds OverviewBounds;

        public EchoPlate FindPlate(string id)
        {
            for (int i = 0; i < Plates.Count; i++)
            {
                if (Plates[i].Id == id)
                    return Plates[i];
            }
            return null;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
                return;

            float now = Time.time;
            for (int i = 0; i < Plates.Count; i++)
                Plates[i].Tick(now);

            for (int i = 0; i < Mechanisms.Count; i++)
            {
                Mechanism mechanism = Mechanisms[i];
                EchoPlate plate = FindPlate(mechanism.PlateId);
                mechanism.Tick(plate != null && plate.Pressed, plate != null && plate.WasPressed, now);
            }
        }

        public void ResetState()
        {
            for (int i = 0; i < Plates.Count; i++)
                Plates[i].ResetState();
            for (int i = 0; i < Mechanisms.Count; i++)
                Mechanisms[i].ResetState();
            for (int i = 0; i < Crates.Count; i++)
                Crates[i].ResetState();
            if (Exit != null)
                Exit.ResetState();
        }
    }
}
