// 两间可玩关卡的数据。所有坐标以米为单位，y=0 是地面顶面。
// L1「留在昨天」：过去的自己站上回声板，桥为现在的人伸出。
// L4「错时门廊」：门一靠“压住”，门二靠“压过再松开”，门三靠本人把货箱推到重量板。
// 两间房都在 2026-11-21 做了场景细化：高架走道、楼梯、窗、管线、警示带和货区，供 2.5D 剖面阅读。

using UnityEngine;

namespace YesterdaysMe.Game
{
    public static class LevelCatalog
    {
        public const int MirrorLabIndex = 2;
        public const int FerryLabIndex = 3;

        public static readonly LevelDef[] All =
        {
            BuildL1(),
            BuildL4(),
            MirrorLightRoom.Create(),
            FerryLab.Create(), StoryRooms.Prologue(), StoryRooms.LightRoom(), StoryRooms.TwoFloors(),
            StoryRooms.WeightRoom(), StoryRooms.SecondEcho(), StoryRooms.FerryRoom(),
            StoryRooms.Finale(false), StoryRooms.Finale(true), StoryRooms.Epilogue()
        };

        private static LevelDef BuildL1()
        {
            return new LevelDef
            {
                Id = "L1",
                NextLevelId = "L2",
                Title = "一 · 留在昨天",
                Subtitle = "中继大厅",
                Objective = "你离开踏板，桥就收回去。\n把“走到 A 并留下”录下来，让昨天的自己替你踩住它。\n出口在对岸右侧；左侧楼梯通往观察廊。",
                Anchor = new Vector3(1.5f, 0.05f, 0f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(13.5f, 1.8f, -3.5f), new Vector3(40f, 5f, 22f)),
                Build = b =>
                {
                    // 地面：起点大厅、后方支路（回声板）、对岸
                    b.Floor("Start Hall", -3f, 10f, -5f, 5f, null);
                    b.Floor("Echo Spur", -3f, 6f, -12f, -5f, null);
                    b.Floor("Far Gallery", 16f, 30f, -5f, 5f, null);

                    // 缺口两侧的护边
                    b.Wall("Rail West A", 9.6f, 10f, -5f, -1.9f, 0.9f, null);
                    b.Wall("Rail West B", 9.6f, 10f, 1.9f, 5f, 0.9f, null);
                    b.Wall("Rail East A", 16f, 16.4f, -5f, -1.9f, 0.9f, null);
                    b.Wall("Rail East B", 16f, 16.4f, 1.9f, 5f, 0.9f, null);

                    // 回声板与玻璃：两条路看得见彼此，但不能互相替代
                    b.Glass("Spur Glass A", -3f, 3f, -5.15f, -5f, 2.6f);
                    b.Glass("Spur Glass B", 5f, 6f, -5.15f, -5f, 2.6f);
                    InteractionMechanisms.FitPlate(b,
                        b.Plate("A", "回声板", new Vector3(1.8f, 0.09f, -8.6f), new Vector2(2.2f, 2.0f)), "M01");

                    Transform intercom = InteractionArt.Place("P08", b.Root, new Vector3(2.95f, 0.96f, -10.35f),
                        Quaternion.identity, Vector3.one);
                    InteractionIndicators indicators = intercom.gameObject.AddComponent<InteractionIndicators>();
                    indicators.RecordingLamp = b.NewLight("Intercom REC", new Vector3(2.83f, 1.17f, -10.2f),
                        new Color(1f, 0.3f, 0.18f), 1.35f, 1.7f);
                    indicators.PlaybackLamp = b.NewLight("Intercom PLAY", new Vector3(3.07f, 1.17f, -10.2f),
                        new Color(0.28f, 0.97f, 1f), 1.35f, 1.7f);

                    // 桥：收回时藏在起点地板下，展开时跨过缺口
                    b.Box("Bridge Pocket", new Vector3(6.6f, -0.55f, 0f), new Vector3(7f, 0.5f, 3.2f), null, 0, true);
                    InteractionMechanisms.FitBridge(b, b.Bridge("BR", "缺口桥", new Vector3(6.5f, -0.22f, 0f),
                        new Vector3(6.6f, 0.36f, 3.0f), "A", new Vector3(6.5f, 0f, 0f)));

                    // 出口
                    b.Exit("出口", new Vector3(27f, 1.5f, 0f), new Vector3(2.4f, 3f, 3.2f));

                    // 外围墙体（高墙在 2.5D 总览中作为剖面隐藏）
                    b.Wall("Wall North", -4f, 31f, 5f, 5.4f, 3.6f, null);
                    // 南墙只贴真实地板：起点支路到 x=6 为止，对岸从 x=16 开始。
                    // 之前一条从 -4 拉到 31 的南墙会让 6～16 段悬在缺口上，2.5D 里看是一根飞出去的横条。
                    b.Wall("Wall South Spur", -4f, 6.4f, -12.4f, -12f, 3.6f, null);
                    b.Wall("Wall South Gallery", 16f, 30.4f, -5.4f, -5f, 3.6f, null);
                    b.Wall("Wall West", -4f, -3.6f, -12f, 5f, 3.6f, null);
                    b.Wall("Wall East", 30f, 30.4f, -5f, 5f, 3.6f, null);
                    b.Wall("Spur East Wall", 6f, 6.4f, -12f, -5f, 3.0f, null);

                    // 左侧高架观察廊：楼梯、走道、栏杆，给 2.5D 一个第二层
                    b.Stairs("Gallery Stairs", new Vector3(-3f, 0f, -11.2f), 10, 0.30f, 0.30f, 2.0f, true, null);
                    b.Catwalk("Control Gallery", -2f, 14f, -11.4f, -9.0f, 3.0f);

                    // 冷光窗与管线
                    b.Window("South Window", 0f, 12f, 1.0f, 3.0f, -11.96f, null);
                    b.Pipe("South Pipe A", new Vector3(-3f, 2.85f, -11.7f), new Vector3(14f, 2.85f, -11.7f), 0.08f, null);
                    b.Pipe("South Pipe B", new Vector3(-3f, 2.60f, -11.55f), new Vector3(14f, 2.60f, -11.55f), 0.05f, null);
                    b.Pipe("Bridge Cable A", new Vector3(2.2f, 0.12f, -8.6f), new Vector3(2.2f, 0.12f, -5.2f), 0.04f, null);
                    b.Pipe("Bridge Cable B", new Vector3(2.2f, 0.12f, -5.2f), new Vector3(9.4f, 0.12f, -5.2f), 0.04f, null);
                    b.Pipe("Bridge Cable C", new Vector3(9.4f, 0.12f, -5.2f), new Vector3(9.4f, 0.12f, 0f), 0.04f, null);
                    b.Pipe("Bridge Cable D", new Vector3(9.4f, 0.12f, 0f), new Vector3(12.6f, 0.12f, 0f), 0.04f, null);

                    // 墙面细节与道具
                    for (int i = 0; i < 5; i++)
                        b.Panel("North Panel " + i, new Vector3(1.5f + i * 5.6f, 1.8f, 4.92f),
                            new Vector3(3.6f, 2.2f, 0.05f), null);
                    b.Locker("Lockers", new Vector3(4.3f, 0f, -11.3f), 2.4f, 2.1f, 0.5f);
                    b.Bench("Start Bench", new Vector3(5.2f, 0f, 3.6f), 3.0f);
                    b.Bench("Spur Bench", new Vector3(-1.2f, 0f, -6.2f), 2.0f);
                    b.CrateProp("Cargo Crate A", new Vector3(22f, 0f, 3.4f), 1.0f);
                    b.CrateProp("Cargo Crate B", new Vector3(23.4f, 0f, 3.4f), 1.0f);
                    b.Barrel("Barrel A", new Vector3(28.2f, 0f, 3.2f), 0.3f, 0.9f, null);
                    b.Barrel("Barrel B", new Vector3(27.5f, 0f, 2.4f), 0.3f, 0.9f, null);
                    b.Box("Puddle A", new Vector3(9.0f, 0.012f, 2.6f), new Vector3(2.2f, 0.01f, 1.0f), null, 0, false);
                    b.WarningTape("Gap Tape West", 8.9f, 10.0f, -2.6f, 0.02f);

                    // 灯与光带
                    b.NewLight("Start Lamp", new Vector3(0f, 3.0f, -7.5f), new Color(1f, 0.72f, 0.42f), 1.1f, 9f);
                    b.NewLight("Bridge Lamp", new Vector3(13f, 3.0f, 0f), new Color(1f, 0.66f, 0.36f), 1.0f, 9f);
                    b.NewLight("Far Lamp", new Vector3(23f, 3.0f, 0f), new Color(1f, 0.72f, 0.45f), 1.0f, 10f);
                    b.NewLight("Gallery Lamp", new Vector3(6f, 4.2f, -10.2f), new Color(0.55f, 0.7f, 0.9f), 0.8f, 8f);

                    b.Strip("Echo Path", 3.0f, 6.0f, -7.6f, 0.012f, new Color(0.18f, 0.62f, 0.62f));
                    b.StripAcross("Echo Branch", -5.0f, 0.0f, 4.0f, 0.012f, new Color(0.18f, 0.62f, 0.62f));
                    b.StripAcross("Gap Lip West", -1.7f, 1.7f, 10.02f, 0.012f, new Color(0.85f, 0.55f, 0.18f));
                    b.StripAcross("Gap Lip East", -1.7f, 1.7f, 15.98f, 0.012f, new Color(0.85f, 0.55f, 0.18f));
                    b.Strip("Main Path", 3.5f, 9.6f, 0f, 0.012f, new Color(0.55f, 0.40f, 0.20f));
                    b.Strip("Far Path", 16.4f, 26f, 0f, 0.012f, new Color(0.55f, 0.40f, 0.20f));
                }
            };
        }

        private static LevelDef BuildL4()
        {
            return new LevelDef
            {
                Id = "L4",
                NextLevelId = "L5",
                Title = "二 · 错时门廊",
                Subtitle = "两条玻璃廊 + 货区",
                Objective = "两扇门共用一条电路：\nA 被压住，门一开；A 压过再松开，门二才开。\n录制时在 A 上多站几秒，再用货箱压住重量板 W，门三才开。",
                Anchor = new Vector3(3.5f, 0.05f, -1f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(22f, 2.2f, -3f), new Vector3(52f, 5.5f, 14f)),
                Build = b =>
                {
                    // 地面：起点、值班廊（主路）、观察廊、货区
                    b.Floor("Start Room", 0f, 9f, -7f, 1f, null);
                    b.Floor("Main Corridor", 9f, 44f, -3f, 1f, null);
                    b.Floor("Watch Corridor", 9f, 23f, -7f, -3f, null);

                    // 两廊之间是玻璃
                    b.Glass("Divider Glass", 9f, 23f, -3.1f, -2.98f, 2.8f);
                    b.Wall("Divider End", 23f, 23.4f, -7f, -3f, 3.2f, null);
                    // 观察廊只到 x=23；再往东只有主廊（z -3..1），南墙必须分段，否则会悬空在缺口外。
                    b.Wall("Watch South Wall", 9f, 23.4f, -7.4f, -7f, 3.2f, null);
                    b.Wall("Main South Wall", 23f, 44f, -3.4f, -3f, 3.2f, null);
                    b.Wall("Main North Wall", 9f, 44f, 1f, 1.4f, 3.2f, null);
                    b.Wall("Start West Wall", -0.4f, 0f, -7f, 1f, 3.2f, null);
                    b.Wall("Start North Wall", 0f, 9f, 1f, 1.4f, 3.2f, null);
                    b.Wall("Start South Wall", 0f, 9f, -7.4f, -7f, 3.2f, null);
                    b.Wall("End Wall", 44f, 44.4f, -3f, 1f, 3.2f, null);

                    // 观察廊的重量板 A
                    EchoPlate circuitPlate = InteractionMechanisms.FitPlate(b,
                        b.Plate("A", "转换板", new Vector3(13f, 0.09f, -5f), new Vector2(2.2f, 2.0f)), "M02");

                    // 两扇门：门一“压住才开”，门二“压过再松开才开”
                    InteractionMechanisms.FitGate(b, b.Gate("G1", "门一", new Vector3(16f, 1.5f, -1f),
                        new Vector3(0.5f, 3f, 4f), "A", PlateMode.Pressed, 0.9f), "M07");
                    InteractionMechanisms.FitGate(b, b.Gate("G2", "门二", new Vector3(23.5f, 1.5f, -1f),
                        new Vector3(0.5f, 3f, 4f), "A", PlateMode.ReleasedOnce, 0f), "M08");

                    // 货区：唯一货物箱 + 重量板 W + 门三
                    InteractionMechanisms.FitCrate(b,
                        b.Crate("07", new Vector3(33.0f, 0.61f, -1f), new Vector3(1.22f, 1.0f, 0.86f), 32.5f, 37.4f));
                    EchoPlate weight = b.Plate("W", "重量板", new Vector3(37.5f, 0.09f, -1f), new Vector2(2.4f, 2.0f));
                    weight.CrateOnly = true;
                    weight.RequiredCrateCenterTolerance = 0.55f;
                    InteractionMechanisms.FitPlate(b, weight, "M05");
                    InteractionMechanisms.FitGate(b, b.Gate("G3", "门三", new Vector3(40.5f, 1.5f, -1f),
                        new Vector3(0.5f, 3f, 4f), "W", PlateMode.Pressed, 0.5f), "M09");
                    b.Exit("出口", new Vector3(42.5f, 1.5f, -1f), new Vector3(2.2f, 3f, 3.4f));

                    // 凹室与货区之间的视觉分隔
                    b.Box("Alcove Bench", new Vector3(19.7f, 0.25f, 0.5f), new Vector3(3.2f, 0.5f, 0.7f), null, 0, true);

                    // 观察廊上方的第二层：楼梯与高架走道
                    b.Stairs("Watch Stairs", new Vector3(9f, 0f, -7.2f), 10, 0.32f, 0.30f, 1.4f, true, null);
                    b.Catwalk("Watch Catwalk", 12f, 30f, -7.2f, -5.8f, 3.2f);

                    // 窗与管线
                    b.Window("Cargo Window", 30f, 40f, 1.2f, 2.8f, -6.98f, null);
                    b.Pipe("North Pipe A", new Vector3(9f, 2.75f, 0.78f), new Vector3(44f, 2.75f, 0.78f), 0.08f, null);
                    b.Pipe("North Pipe B", new Vector3(9f, 2.50f, 0.62f), new Vector3(44f, 2.50f, 0.62f), 0.05f, null);
                    InteractionMechanisms.FitRelay(b, circuitPlate, new Vector3(19.8f, 1.20f, -3.02f), 3.70f);

                    // 货区道具
                    b.Locker("Start Lockers", new Vector3(1.6f, 0f, 0.3f), 2.8f, 2.1f, 0.5f);
                    b.Bench("Start Bench", new Vector3(6.0f, 0f, 0.2f), 2.4f);
                    b.CrateProp("Cargo Crate A", new Vector3(31.0f, 0f, 0.2f), 1.0f);
                    b.CrateProp("Cargo Crate B", new Vector3(39.0f, 0f, -2.2f), 1.0f);
                    b.Barrel("Barrel A", new Vector3(43.2f, 0f, 0.2f), 0.3f, 0.9f, null);
                    b.Barrel("Barrel B", new Vector3(42.6f, 0f, 0.8f), 0.3f, 0.9f, null);
                    b.WarningTape("Weight Tape North", 35.5f, 39.5f, 0.35f, 0.02f);
                    b.WarningTape("Weight Tape South", 35.5f, 39.5f, -2.35f, 0.02f);

                    // 墙面细节
                    for (int i = 0; i < 8; i++)
                        b.Panel("North Panel " + i, new Vector3(10.5f + i * 4.2f, 1.7f, 0.92f),
                            new Vector3(2.8f, 2.0f, 0.05f), null);
                    for (int i = 0; i < 6; i++)
                        b.Panel("South Panel " + i, new Vector3(11.5f + i * 4.0f, 1.7f, -6.92f),
                            new Vector3(2.6f, 2.0f, 0.05f), null);

                    // 灯与光带
                    b.NewLight("Start Lamp", new Vector3(5f, 3f, -1f), new Color(1f, 0.70f, 0.42f), 1.0f, 10f);
                    b.NewLight("Watch Lamp", new Vector3(13f, 3f, -5f), new Color(0.4f, 1f, 0.9f), 0.9f, 8f);
                    b.NewLight("Alcove Lamp", new Vector3(19.5f, 3f, -1f), new Color(1f, 0.70f, 0.42f), 0.9f, 9f);
                    b.NewLight("Cargo Lamp", new Vector3(34f, 3.2f, -1f), new Color(1f, 0.72f, 0.42f), 1.1f, 11f);
                    b.NewLight("Exit Lamp", new Vector3(41.5f, 3f, -1f), new Color(1f, 0.72f, 0.42f), 1.0f, 9f);
                    b.NewLight("Catwalk Lamp", new Vector3(20f, 4.4f, -6.5f), new Color(0.5f, 0.7f, 0.95f), 0.8f, 9f);

                    b.Strip("Value Strip", 3.5f, 22.5f, -1f, 0.012f, new Color(0.55f, 0.40f, 0.20f));
                    b.Strip("Light Strip", 3.5f, 13f, -5f, 0.012f, new Color(0.18f, 0.62f, 0.62f));
                    b.Strip("Cargo Strip", 30f, 43f, -1f, 0.012f, new Color(0.55f, 0.40f, 0.20f));
                }
            };
        }
    }
}
