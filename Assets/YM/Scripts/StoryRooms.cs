using System;
using UnityEngine;

namespace YesterdaysMe.Game
{
    internal static class StoryRooms
    {
        private static readonly Color Cold = new Color(0.49f, 0.83f, 0.97f);
        private static readonly Color Warm = new Color(1f, 0.75f, 0.43f);

        public static LevelDef Prologue() => Level("L0", "序章 · 门缝", "踏上 A，看观察窗后的桥伸出；离板看它收回。\n确认变化后，从右侧门进入中继大厅。", "L1", 12f, 12f, b =>
        {
            b.Floor("Entry", -2f, 12f, -3f, 2f, null);
            b.Floor("Near bank", -2f, 3.5f, 2f, 6f, null);
            b.Floor("Far bank", 9f, 12f, 2f, 6f, null);
            b.Wall("Observation frame", -2f, 0.8f, 1.99f, 2.17f, 3f, null);
            b.Glass("Observation glass", 0.8f, 10f, 1.99f, 2.17f, 3f);
            FitWindow(b, new Vector3(5f, 0.45f, 2.13f));
            b.Wall("Window end", 10f, 12f, 1.99f, 2.17f, 3f, null);
            EchoPlate a = Plate(b, "A", "回声板", "M01", 4f, 0f);
            InteractionMechanisms.FitBridge(b, b.Bridge("BR", "观察桥", new Vector3(0.75f, -0.24f, 4f),
                new Vector3(6f, 0.36f, 2.8f), "A", new Vector3(5.50f, 0f, 0f)));
            RoomGoals goals = Goals(b, Gate(b, "E", "前厅门", "A", "M09", 9f, -0.6f, 4.7f));
            goals.RequireAttempt = false;
            goals.ReleasedPlate = a;
            b.Exit("中继大厅", new Vector3(10.8f, 1.1f, -0.65f), new Vector3(1.2f, 2.2f, 4f));
            b.Wall("South", -2f, 12f, -3.28f, -3f, 3f, null);
            b.Wall("North", -2f, 12f, 6f, 6.28f, 3f, null);
            b.Wall("West", -2.28f, -2f, -3f, 6f, 3f, null);
            b.Wall("East", 12f, 12.28f, -3f, 6f, 3f, null);
            LightLane(b, 5f, 0f, Cold);
            LightLane(b, 7.8f, 4f, Warm);
        });

        public static LevelDef LightRoom() => Level("L2", "二 · 光的背面", "Ⅰ：左路取镜、插 M，站上 A 保存。\n本人：右路取灯、扣入 L，确认 A 和光路同时接通后过门。", "L3", 22f, 12f, b =>
        {
            b.Floor("Optics floor", -2f, 22f, -5.2f, 5.2f, null);
            OuterWalls(b, 22f, -5.2f, 5.2f);
            MirrorLightPuzzle optics = MirrorLightRoom.BuildOptics(b, 22f);
            EchoPlate a = Plate(b, "A", "镜路占位", "M01", 15f, 3f);
            Mechanism gate = Gate(b, "E", "光与占位", "A", "M09", 17f, -2.69f, 5.02f);
            RoomGoals goals = Goals(b, gate);
            goals.HeldPlate = a;
            goals.LightPuzzle = optics;
            ConditionPanel(b, goals, 16.5f, -4.9f);
            b.Exit("前后走廊", new Vector3(20f, 1.1f, -2.69f), new Vector3(1.4f, 2.2f, 4.7f));
            LightLane(b, 15f, 3f, Cold);
            LightLane(b, 18f, -3f, Warm);
        });

        public static LevelDef TwoFloors() => Level("L3", "三 · 两条地板", "Ⅰ：左侧下楼，站上 A 保存。\n本人：沿前廊走到尽头，经横桥绕到后层出口。Tab 查看两条路线。", "L4", 25f, 16f, b =>
        {
            b.Floor("Start and front", -2f, 24f, -2.4f, 2.2f, null);
            b.Floor("Fixed connection", 20f, 24f, 2.2f, 9.3f, null);
            InteractionArt.Place("A11", b.Root, new Vector3(22f, -0.22f, 4.65f),
                Quaternion.Euler(0f, 90f, 0f), new Vector3(1.6f, 1f, 1.68f));
            b.Floor("Back corridor", 3f, 24f, 6.6f, 9.3f, b.Materials.FloorAlt);
            b.Wall("Front rail", -2f, 20f, 2.03f, 2.23f, 2.2f, null);
            b.Wall("Back rail", 3f, 20f, 6.58f, 6.78f, 2.2f, null);
            b.Floor("Lower niche", 1.5f, 7f, -6f, -2.4f, null).transform.position += Vector3.down * 0.9f;
            b.Stairs("Niche steps", new Vector3(1.55f, -0.9f, -3.66f), 3, 0.30f, 0.42f, 2.05f, false, null);
            EchoPlate a = InteractionMechanisms.FitPlate(b, b.Plate("A", "下层回声板",
                new Vector3(3.5f, -0.81f, -4.65f), new Vector2(2.2f, 1.55f)), "M01");
            // The exit faces the end of the rear corridor. The player approaches from the bridge to the east.
            RoomGoals goals = Goals(b, Gate(b, "E", "后廊门", "A", "M09", 8.5f, 7.95f, 2.70f));
            goals.HeldPlate = a;
            var ceiling = InteractionArt.Place("A13", b.Root, new Vector3(3.6f, 2.3f, -4.1f),
                Quaternion.identity, Vector3.one * 1.25f);
            goals.CeilingPanels = ceiling.GetComponentsInChildren<MeshRenderer>();
            b.Exit("错时门廊", new Vector3(5.6f, 1.1f, 7.95f), new Vector3(1.6f, 2.2f, 2.5f));
            OuterWalls(b, 24f, -6.2f, 9.3f);
            LightLane(b, 3.7f, -4.55f, Cold);
            LightLane(b, 21.3f, 3.9f, Warm);
            LightLane(b, 7f, 7.95f, Warm);
        });

        public static LevelDef WeightRoom() => Level("L5", "五 · 重量会留下", "Ⅰ：左路从把手一侧按 E 推箱 07，再走到 A 保存。\n本人：走围网右侧，看箱子到秤、A 被占住，然后穿门。", "L6", 23f, 12f, b =>
        {
            b.Floor("Warehouse", -2f, 23f, -5.2f, 5.2f, null);
            OuterWalls(b, 23f, -5.2f, 5.2f);
            RailFence(b, 23f);
            BuildCargo(b, 6.5f, 11.0f, 3f, out EchoPlate weight);
            EchoPlate a = Plate(b, "A", "验货占位", "M01", 16.5f, 3f);
            RoomGoals goals = Goals(b, Gate(b, "E", "验货门", "W", "M09", 18f, -2.59f, 5.18f));
            goals.HeldPlate = a;
            goals.WeightPlate = weight;
            ConditionPanel(b, goals, 17.5f, -4.9f);
            b.Exit("维修中庭", new Vector3(21f, 1.1f, -2.6f), new Vector3(1.5f, 2.2f, 4.7f));
            LightLane(b, 8f, 3f, Cold);
            LightLane(b, 16f, -3f, Warm);
        });

        public static LevelDef SecondEcho() => Level("L6", "六 · 第二个我", "Ⅰ：走左路踩 A，等门打开一段时间，再离板保存。\nⅡ：走中路，趁 GA 打开通过，站在 B 保存。\n本人：走右路，等 A 松开且 B 有人后出门。", "L7", 24f, 16f, b =>
        {
            b.Runtime.TrackCapacity = 2;
            b.Floor("Courtyard", -2f, 24f, -5.2f, 9.8f, null);
            OuterWalls(b, 24f, -5.2f, 9.8f);
            Divider(b, 2f, 24f, 0f);
            Divider(b, 2f, 24f, 5.15f);
            EchoPlate a = Plate(b, "A", "检修供电", "M02", 6.0f, 7.5f);
            EchoPlate held = Plate(b, "B", "出口占位", "M03", 15.5f, 2.58f);
            Gate(b, "GA", "检修闸", "A", "M07", 10.4f, 2.58f, 4.9f, true);
            RoomGoals goals = Goals(b, Gate(b, "E", "回电出口", "A", "M09", 19f, -2.69f, 5.02f));
            goals.ReleasedPlate = a;
            goals.HeldPlate = held;
            ConditionPanel(b, goals, 18.5f, -4.9f);
            b.Exit("末班货台", new Vector3(22f, 1.1f, -2.6f), new Vector3(1.4f, 2.2f, 4.7f));
            LightLane(b, 6f, 7.5f, Cold);
            LightLane(b, 12f, 2.6f, Cold);
            LightLane(b, 19f, -2.6f, Warm);
        });

        public static LevelDef FerryRoom() => Level("L7", "七 · 末班货台", "Ⅰ：左路先踩 A，再踩住 B；留出登车时间后松开 B。\nⅡ：中路到 C 保存。本人走右路提前登车；错过按 T。", "L8", 36f, 16f, b =>
        {
            const float bank = 17f;
            const float lane = -2.63f;
            b.Runtime.TrackCapacity = 2;
            b.Floor("Controls", -2f, 28f, 0f, 9.8f, null);
            b.Floor("Departure", -2f, bank, -5.2f, 0f, null);
            b.Floor("Arrival", bank + 8.3f, 34f, -5.2f, 0f, null);
            OuterWalls(b, 34f, -5.2f, 9.8f);
            Divider(b, 2f, 34f, 0f);
            Divider(b, 2f, 28f, 5.15f);
            FerryPlatform ferry = FerryLab.BuildTransport(b, bank, lane, true);
            ferry.Power = Plate(b, "A", "锁存供电", "M16", 4f, 7.5f);
            ferry.Brake = Plate(b, "B", "释放制动", "M17", 10f, 7.5f);
            ferry.Launch = Plate(b, "C", "持续呼车", "M04", 20f, 2.55f);
            Goals(b, null).Ferry = ferry;
            b.Exit("归还房间", new Vector3(31.5f, 1.1f, lane), new Vector3(1.4f, 2.2f, 4.8f));
            LightLane(b, 9f, 7.5f, Cold);
            LightLane(b, 18f, 2.5f, Cold);
            LightLane(b, bank - 2f, lane, Warm);
            LightLane(b, bank + 10f, lane, Warm);
        });

        public static LevelDef Finale(bool full) => Level(full ? "L8" : "L8Solo",
            full ? "八 · 归还房间" : "八 · 归还房间（单影）",
            full ? "Ⅰ：取镜插 M、踩 A；给Ⅱ留出过闸时间，再松 A。\nⅡ：走最左廊，过 GA 后留在 B。\nⅢ：走同一廊，过 GA 与 GB，晚一点站上 C。\n本人：右路扣灯、推箱到 W、提前登车。"
                : "Ⅰ：取镜插 M、踩 A；给本人留出过闸时间，再松 A。\n本人：右路扣灯、过检修闸，等 A 松开再过出口门。",
            "Epilogue", full ? 42f : 24f, full ? 16f : 12f, b => BuildFinale(b, full));

        private static void BuildFinale(RoomBuilder b, bool full)
        {
            float end = full ? 40f : 24f;
            const float bank = 23.7f;
            const float lane = -2.63f;
            b.Runtime.TrackCapacity = full ? 3 : 1;
            b.Floor("Echo corridor", -2f, full ? 27f : end, 0f, full ? 9.8f : 5.2f, null);
            b.Floor("Lamp corridor", -2f, full ? bank : end, -5.2f, 0f, null);
            OuterWalls(b, end, -5.2f, full ? 9.8f : 5.2f);
            MirrorLightPuzzle optics = MirrorLightRoom.BuildOptics(b, end);
            EchoPlate a = Plate(b, "A", "切换供电", "M02", 14.5f, 3.0f);
            Mechanism exit = Gate(b, "E", "归还室门", "A", "M09", full ? 36f : 20.5f, lane, 5.04f);
            RoomGoals goals = Goals(b, exit);
            goals.LightPuzzle = optics;
            goals.ReleasedPlate = a;
            if (full)
            {
                Divider(b, 2f, 27f, 5.15f);
                Gate(b, "GA", "内廊检修闸", "A", "M07", 8.5f, 7.5f, 4.4f, true);
                goals.HeldPlate = Plate(b, "B", "上坡供电", "M03", 13.2f, 7.5f);
                Gate(b, "GB", "上坡闸", "B", "M08", 17f, 7.5f, 4.4f, true);
                EchoPlate c = Plate(b, "C", "持续呼车", "M04", 22.6f, 7.5f);
                BuildCargo(b, 13.6f, 18f, -3.55f, out EchoPlate weight);
                goals.WeightPlate = weight;
                b.Floor("Far bank", bank + 8.3f, end, -5.2f, 0f, null);
                goals.Ferry = FerryLab.BuildTransport(b, bank, lane, true, false);
                goals.Ferry.Launch = c;
                LightLane(b, 17f, 7.5f, Cold);
                LightLane(b, bank - 2.5f, lane, Warm);
                LightLane(b, 35f, lane, Warm);
            }
            else
            {
                goals.CheckpointGate = Gate(b, "GA", "检修闸", "A", "M07", 13.6f, lane, 5.04f);
            }
            InteractionMechanisms.FitRelay(b, a, new Vector3(full ? 34.2f : 17.4f, 1.2f, -5.10f), 2.05f);
            ConditionPanel(b, goals, exit.transform.position.x - 0.65f, -4.9f);
            b.Exit("窗的另一面", new Vector3(end - 1.45f, 1.1f, lane), new Vector3(1.5f, 2.2f, 4.6f));
            LightLane(b, 14.5f, 2.55f, Cold);
            LightLane(b, end - 2f, lane, Warm);
        }

        public static LevelDef Epilogue() => Level("Epilogue", "尾声 · 窗的另一面", "从窗边回看留在值班楼的残影，或者朝晨光走出最后一扇门。", null, 15f, 12f, b =>
        {
            b.Floor("Window corridor", -2f, 15f, -3f, 6f, null);
            OuterWalls(b, 15f, -3f, 6f);
            b.Glass("Final window", -0.5f, 11f, 2.06f, 2.23f, 3f);
            b.Wall("Window end", 11f, 15f, 2.06f, 2.23f, 3f, null);
            b.Wall("Window start", -2f, -0.5f, 2.06f, 2.23f, 3f, null);
            FitWindow(b, new Vector3(5f, 0.45f, 2.19f));
            InteractionArt.Place("V04", b.Root, new Vector3(13.8f, 0.05f, -1.2f),
                Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            LightLane(b, 5f, 4.4f, Cold);
            LightLane(b, 12.9f, -1.3f, Warm);
            b.Exit("离开值班楼", new Vector3(13.4f, 1.1f, -0.55f), new Vector3(1.3f, 2.2f, 4.8f));
        });

        private static LevelDef Level(string id, string title, string hint, string next, float length, float width, Action<RoomBuilder> build)
        {
            return new LevelDef
            {
                Id = id, Title = title, Subtitle = "闭馆后的记录楼", Objective = hint, NextLevelId = next,
                Anchor = new Vector3(0f, 0.05f, -1.4f), AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3((length - 2f) * 0.5f, 1.2f, 1.8f),
                    new Vector3(length + 2f, 6f, width)), Build = build
            };
        }

        private static void OuterWalls(RoomBuilder b, float end, float low, float high)
        {
            b.Wall("South", -2f, end, low - 0.3f, low, 3.6f, null);
            b.Wall("North", -2f, end, high, high + 0.3f, 3.6f, null);
            b.Wall("West", -2.3f, -2f, low, high, 3.6f, null);
            b.Wall("East", end, end + 0.3f, low, high, 3.6f, null);
        }

        private static void Divider(RoomBuilder b, float start, float end, float z)
        {
            b.Wall("Lane divider", start, end, z - 0.14f, z + 0.14f, 3.45f, b.Materials.WallDark);
        }

        private static void RailFence(RoomBuilder b, float end)
        {
            GameObject fence = b.Box("Warehouse fence collision", new Vector3((end + 2f) * 0.5f, 1.75f, 0f),
                new Vector3(end - 2f, 3.5f, 0.16f), null, 0, true);
            fence.GetComponent<MeshRenderer>().enabled = false;
            for (float x = 3.5f; x < end; x += 3f)
                InteractionArt.Place("A10", b.Root, new Vector3(x, 0f, 0f), Quaternion.identity,
                    new Vector3(1.16f, 1.3f, 1f));
        }

        private static RoomGoals Goals(RoomBuilder b, Mechanism gate)
        {
            RoomGoals goals = b.Root.gameObject.AddComponent<RoomGoals>();
            goals.ExitGate = gate;
            goals.ReadyMaterial = b.Materials.LampGreen;
            goals.WaitingMaterial = b.Materials.LampRed;
            return goals;
        }

        private static EchoPlate Plate(RoomBuilder b, string id, string label, string model, float x, float z)
        {
            EchoPlate plate = InteractionMechanisms.FitPlate(b,
                b.Plate(id, label, new Vector3(x, 0.09f, z), new Vector2(1.75f, 1.68f)), model);
            b.WorldLabel(id + " " + label, new Vector3(x, 1.28f, z), Cold, 0.024f);
            return plate;
        }

        private static Mechanism Gate(RoomBuilder b, string id, string label, string plate, string model, float x, float z,
            float width, bool checkEcho = false)
        {
            Mechanism gate = b.Gate(id, label, new Vector3(x, 1.5f, z), new Vector3(0.48f, 3f, width),
                plate, PlateMode.Pressed, checkEcho || id == "GA" ? 0.6f : 0f);
            InteractionMechanisms.FitGate(b, gate, model);
            gate.CheckReplayPassage = checkEcho;
            if (checkEcho)
                gate.Speed = 4.4f;
            return gate;
        }

        private static void BuildCargo(RoomBuilder b, float start, float stop, float z, out EchoPlate weight)
        {
            CrateController crate = b.Crate("07", new Vector3(start, 0.61f, z), new Vector3(1.22f, 1f, 0.86f), start, stop);
            crate.GuidedPush = true;
            InteractionMechanisms.FitCrate(b, crate);
            weight = Plate(b, "W", "重量秤", "M05", stop, z);
            weight.CrateOnly = true;
            weight.RequiredCrateCenterTolerance = 0.25f;
        }

        private static void ConditionPanel(RoomBuilder b, RoomGoals goals, float x, float z)
        {
            Transform panel = InteractionArt.Place("M10", b.Root, new Vector3(x, 1.38f, z), Quaternion.identity, Vector3.one);
            string[] nodes = { "CTRL_Indicator_L", "CTRL_Indicator_W", "CTRL_Indicator_B", "CTRL_Indicator_A" };
            bool[] used = { goals.LightPuzzle != null, goals.WeightPlate != null, goals.HeldPlate != null, goals.ReleasedPlate != null };
            goals.Indicators = new Renderer[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Transform node = InteractionArt.Node(panel, nodes[i]);
                node.gameObject.SetActive(used[i]);
                if (used[i])
                    goals.Indicators[i] = node.GetComponentInChildren<MeshRenderer>();
            }
        }

        private static void FitWindow(RoomBuilder b, Vector3 position)
        {
            Transform window = InteractionArt.Place("A03", b.Root, position,
                Quaternion.identity, new Vector3(2.7f, 1.25f, 1f));
            foreach (MeshRenderer renderer in window.GetComponentsInChildren<MeshRenderer>())
                if (renderer.sharedMaterial.name == "YM_glass")
                    renderer.sharedMaterial = b.Materials.Glass;
        }

        private static void LightLane(RoomBuilder b, float x, float z, Color color)
        {
            b.NewLight("Lane lighting", new Vector3(x, 2.8f, z), color, 1.8f, 8.5f);
        }
    }
}
