// 两间可玩关卡的数据。所有坐标以米为单位，y=0 是地面顶面。
// L1「留在昨天」：从提案 L1 抽出的最小闭环——过去的自己站上回声板，桥为现在的人伸出。
// L4「错时门廊」：从提案 L4 抽出的双门单板——门一靠“压住”，门二靠“压过再松开”。

using UnityEngine;

namespace YesterdaysMe.Game
{
    public static class LevelCatalog
    {
        public static readonly LevelDef[] All =
        {
            BuildL1(),
            BuildL4()
        };

        private static LevelDef BuildL1()
        {
            return new LevelDef
            {
                Id = "L1",
                Title = "一 · 留在昨天",
                Subtitle = "中继大厅",
                Objective = "你离开踏板，桥就收回去。\n把“走到 A 并留下”录下来，让昨天的自己替你踩住它。\n出口在对岸右侧。",
                Anchor = new Vector3(1.5f, 0.05f, 0f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(13.5f, 1.5f, -3.5f), new Vector3(38f, 4f, 21f)),
                Build = b =>
                {
                    // 地面：起点大厅、后方支路（回声板）、对岸
                    b.Floor("Start Hall", -3f, 10f, -5f, 5f, null);
                    b.Floor("Echo Spur", -3f, 6f, -12f, -5f, null);
                    b.Floor("Far Gallery", 16f, 30f, -5f, 5f, null);

                    // 缺口两侧的护边，避免玩家一出门就掉下去
                    b.Wall("Rail West A", 9.6f, 10f, -5f, -1.9f, 0.9f, null);
                    b.Wall("Rail West B", 9.6f, 10f, 1.9f, 5f, 0.9f, null);
                    b.Wall("Rail East A", 16f, 16.4f, -5f, -1.9f, 0.9f, null);
                    b.Wall("Rail East B", 16f, 16.4f, 1.9f, 5f, 0.9f, null);

                    // 回声板与它背后的玻璃：两条路看得见彼此，但不能互相替代
                    b.Glass("Spur Glass A", -3f, 3f, -5.15f, -5f, 2.6f);
                    b.Glass("Spur Glass B", 5f, 6f, -5.15f, -5f, 2.6f);
                    b.Plate("A", "回声板", new Vector3(1.8f, 0.09f, -8.6f), new Vector2(2.2f, 2.0f));

                    // 桥：收回时藏在起点地板下，展开时跨过缺口
                    b.Box("Bridge Pocket", new Vector3(6.6f, -0.55f, 0f), new Vector3(7f, 0.5f, 3.2f), null, 0, true);
                    Mechanism bridge = b.Bridge("BR", "缺口桥", new Vector3(6.5f, -0.22f, 0f),
                        new Vector3(6.6f, 0.36f, 3.0f), "A", new Vector3(6.5f, 0f, 0f));

                    // 出口
                    b.Exit("出口", new Vector3(27f, 1.5f, 0f), new Vector3(2.4f, 3f, 3.2f));

                    // 外围墙体
                    b.Wall("Wall North", -4f, 31f, 5f, 5.4f, 3.6f, null);
                    b.Wall("Wall South", -4f, 31f, -12.4f, -12f, 3.6f, null);
                    b.Wall("Wall West", -4f, -3.6f, -12f, 5f, 3.6f, null);
                    b.Wall("Wall East", 30f, 30.4f, -5f, 5f, 3.6f, null);
                    b.Wall("Spur East Wall", 6f, 6.4f, -12f, -5f, 3.0f, null);
                    b.Wall("Spur West Gap", -4f, -3.6f, -12f, -5f, 3.6f, null);

                    // 天花板压条与灯，给灰盒一点夜班记录楼的气氛
                    b.Box("Beam 1", new Vector3(3f, 3.4f, 0f), new Vector3(0.3f, 0.3f, 10f), null, 0, false);
                    b.Box("Beam 2", new Vector3(13f, 3.4f, 0f), new Vector3(0.3f, 0.3f, 6f), null, 0, false);
                    b.Box("Beam 3", new Vector3(24f, 3.4f, 0f), new Vector3(0.3f, 0.3f, 10f), null, 0, false);

                    b.NewLight("Start Lamp", new Vector3(0f, 3.0f, -7.5f), new Color(1f, 0.72f, 0.42f), 1.1f, 9f);
                    b.NewLight("Bridge Lamp", new Vector3(13f, 3.0f, 0f), new Color(1f, 0.66f, 0.36f), 1.0f, 9f);
                    b.NewLight("Far Lamp", new Vector3(23f, 3.0f, 0f), new Color(1f, 0.72f, 0.45f), 1.0f, 10f);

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
                Title = "二 · 错时门廊",
                Subtitle = "两条玻璃廊",
                Objective = "两扇门共用一条电路：\nA 被压住，门一开；A 压过再松开，门二才开。\n先让门一为你打开，再让门二等到你。",
                Anchor = new Vector3(3.5f, 0.05f, -1f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(16f, 1.5f, -3f), new Vector3(34f, 4f, 13f)),
                Build = b =>
                {
                    // 三条地面：共同起点、值班廊（主路）、观察廊（放 A）
                    b.Floor("Start Room", 0f, 9f, -7f, 1f, null);
                    b.Floor("Main Corridor", 9f, 32f, -3f, 1f, null);
                    b.Floor("Watch Corridor", 9f, 23f, -7f, -3f, null);

                    // 两廊之间是玻璃：看得见，过不去
                    b.Glass("Divider Glass", 9f, 23f, -3.1f, -2.98f, 2.8f);
                    b.Wall("Divider End", 23f, 23.4f, -7f, -3f, 3.2f, null);
                    b.Wall("Watch South Wall", 9f, 30f, -7.4f, -7f, 3.2f, null);
                    b.Wall("Main North Wall", 9f, 32f, 1f, 1.4f, 3.2f, null);
                    b.Wall("Start West Wall", -0.4f, 0f, -7f, 1f, 3.2f, null);
                    b.Wall("Start North Wall", 0f, 9f, 1f, 1.4f, 3.2f, null);
                    b.Wall("Start South Wall", 0f, 9f, -7.4f, -7f, 3.2f, null);
                    b.Wall("End Wall", 32f, 32.4f, -3f, 1f, 3.2f, null);

                    // 回声板 A：只能从共同起点绕进观察廊
                    b.Plate("A", "普通回声板", new Vector3(13f, 0.09f, -5f), new Vector2(2.2f, 2.0f));

                    // 两扇门：门一“压住才开”，门二“压过再松开才开”
                    b.Gate("G1", "门一", new Vector3(16f, 1.5f, -1f), new Vector3(0.5f, 3f, 4f),
                        "A", PlateMode.Pressed, 0.9f);
                    b.Gate("G2", "门二", new Vector3(23.5f, 1.5f, -1f), new Vector3(0.5f, 3f, 4f),
                        "A", PlateMode.ReleasedOnce, 0f);

                    b.Exit("出口", new Vector3(29f, 1.5f, -1f), new Vector3(2.2f, 3f, 3.4f));

                    // 凹室：两扇门之间唯一的等候区
                    b.Box("Alcove Bench", new Vector3(19.7f, 0.25f, 0.5f), new Vector3(3.2f, 0.5f, 0.7f), null, 0, true);

                    // 灯与光带
                    b.NewLight("Start Lamp", new Vector3(5f, 3f, -1f), new Color(1f, 0.70f, 0.42f), 1.0f, 10f);
                    b.NewLight("Watch Lamp", new Vector3(13f, 3f, -5f), new Color(0.4f, 1f, 0.9f), 0.9f, 8f);
                    b.NewLight("Alcove Lamp", new Vector3(19.5f, 3f, -1f), new Color(1f, 0.70f, 0.42f), 0.9f, 9f);
                    b.NewLight("Exit Lamp", new Vector3(28f, 3f, -1f), new Color(1f, 0.72f, 0.42f), 1.0f, 9f);

                    b.Strip("Value Strip", 3.5f, 22.5f, -1f, 0.012f, new Color(0.55f, 0.40f, 0.20f));
                    b.Strip("Light Strip", 3.5f, 13f, -5f, 0.012f, new Color(0.18f, 0.62f, 0.62f));
                }
            };
        }
    }
}
