using UnityEngine;

namespace YesterdaysMe.Game
{
    internal static class MirrorLightRoom
    {
        public static LevelDef Create()
        {
            return new LevelDef
            {
                Id = "MirrorLab",
                Title = "镜光测试房",
                Subtitle = "镜架 M / 灯座 L",
                Objective = "录制时走左路：取镜、插镜，再按 R 保存。\n按 F 后走右路：取灯、扣灯，等反光命中接收器。\n靠近物件按 E；插镜后再按 E 可翻转镜面。",
                Anchor = new Vector3(-0.5f, 0.05f, 0f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(7f, 1.5f, 0f), new Vector3(19f, 4f, 12f)),
                Build = Build
            };
        }

        private static void Build(RoomBuilder b)
        {
            Palette m = b.Materials;
            b.Floor("Mirror lab floor", -2f, 16f, -5.2f, 5.2f, m.Floor);
            b.Wall("North wall", -2f, 16f, 5.2f, 5.55f, 3f, null);
            b.Wall("South wall", -2f, 16f, -5.55f, -5.2f, 3f, null);
            b.Wall("Entry wall", -2.35f, -2f, -5.55f, 5.55f, 3f, null);
            b.Wall("End wall", 16f, 16.35f, -5.55f, 5.55f, 3f, null);
            b.Wall("Divider west", 2f, 7.79f, -0.18f, 0.18f, 3f, m.WallDark);
            b.Wall("Divider east", 8.21f, 16f, -0.18f, 0.18f, 3f, m.WallDark);
            b.Box("Light slit lower", new Vector3(8f, 0.51f, 0f), new Vector3(0.42f, 1.02f, 0.36f), m.Metal, 0, true);
            b.Box("Light slit upper", new Vector3(8f, 2.22f, 0f), new Vector3(0.42f, 1.56f, 0.36f), m.Metal, 11, true);

            Color teal = new Color(0.46f, 0.92f, 0.88f);
            Color gold = new Color(1f, 0.78f, 0.45f);
            Vector3 mirrorHome = new Vector3(3.9f, 1.24f, 3.0f);
            Vector3 rack = new Vector3(8f, 1.24f, 3.0f);
            Vector3 lampHome = new Vector3(3.9f, 1.24f, -3.0f);
            Vector3 socket = new Vector3(8f, 1.24f, -3.0f);
            Vector3 receiver = new Vector3(11.6f, 1.24f, 3.0f);
            b.WorldLabel("取镜 · 录制路线", new Vector3(1.1f, 1.5f, 3.0f), teal, 0.06f);
            b.WorldLabel("供灯 · 本人路线", new Vector3(1.1f, 1.5f, -3.0f), gold, 0.06f);
            b.Strip("Mirror path", 1.0f, 8.6f, 2.1f, 0.02f, teal);
            b.Strip("Lamp path", 1.0f, 15.1f, -2.1f, 0.02f, gold);

            MirrorLightPuzzle puzzle = b.Root.gameObject.AddComponent<MirrorLightPuzzle>();
            puzzle.MirrorHome = Station(b, "镜子 MIR-01", mirrorHome, m, teal);
            puzzle.Rack = Station(b, "镜架 M", rack, m, teal);
            puzzle.LampHome = Station(b, "工作灯 LAMP-01", lampHome, m, gold);
            puzzle.Socket = Station(b, "灯座 L", socket, m, gold);
            puzzle.Socket.rotation = Quaternion.LookRotation(Vector3.forward);
            puzzle.Mirror = b.Box("MIR-01 mirror", mirrorHome, new Vector3(0.68f, 0.65f, 0.07f),
                m.Glass, 0, true).GetComponent<BoxCollider>();
            puzzle.Lamp = b.Box("LAMP-01 lamp", lampHome, new Vector3(0.34f, 0.34f, 0.34f),
                m.LampWarm, 0, false).transform;

            Station(b, "光接收器", receiver, m, teal);
            GameObject target = b.Box("Receiver face", receiver, new Vector3(0.22f, 0.58f, 0.62f), m.LampRed, 0, true);
            puzzle.Receiver = target.GetComponent<Collider>();
            puzzle.ReceiverFace = target.GetComponent<Renderer>();
            puzzle.ReceiverOn = m.LampGreen;
            puzzle.ReceiverOff = m.LampRed;
            puzzle.ReceiverGlow = b.NewLight("Receiver glow", receiver + Vector3.left * 0.25f, teal, 1.2f, 3.4f);
            puzzle.IncidentBeam = b.Box("Incident ray", Vector3.zero, Vector3.one, m.LampWarm, 0, false).transform;
            puzzle.ReflectedBeam = b.Box("Reflected ray", Vector3.zero, Vector3.one, m.LampCyan, 0, false).transform;
            puzzle.Gate = b.Gate("ML", "镜光门", new Vector3(13.1f, 1.5f, -2.69f),
                new Vector3(0.52f, 3f, 5.02f), "", PlateMode.Pressed, 0f);
            b.Exit("测试房出口", new Vector3(15.0f, 1.5f, -2.7f), new Vector3(1.45f, 3f, 4.9f));

            b.NewLight("Entry light", new Vector3(0f, 2.8f, 0f), new Color(0.65f, 0.82f, 1f), 0.9f, 9f);
            b.NewLight("Mirror bench light", new Vector3(6.2f, 2.7f, 3f), teal, 0.8f, 9f);
            b.NewLight("Lamp bench light", new Vector3(6.2f, 2.7f, -3f), gold, 0.9f, 9f);
            b.NewLight("Door light", new Vector3(12f, 2.7f, -3f), gold, 0.7f, 7f);
            puzzle.ResetState();
        }

        private static Transform Station(RoomBuilder b, string label, Vector3 center, Palette m, Color color)
        {
            b.WorldLabel(label, center + Vector3.up * 0.78f, color, 0.055f);
            b.Box(label + " base", new Vector3(center.x, 0.42f, center.z), new Vector3(0.76f, 0.84f, 0.76f),
                m.Metal, 0, true);
            return b.Box(label + " anchor", center, new Vector3(0.31f, 0.085f, 0.31f),
                m.LampCyan, 0, false).transform;
        }
    }
}
