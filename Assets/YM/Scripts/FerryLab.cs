using UnityEngine;

namespace YesterdaysMe.Game
{
    internal static class FerryLab
    {
        public static LevelDef Create()
        {
            return new LevelDef
            {
                Id = "FerryLab",
                Title = "渡车测试台",
                Subtitle = "站台 / 甲板接口",
                Objective = "先踩 A 点亮发车信号，再步行登车。\n站稳随车到对岸，从甲板走到出口。\nTab 暂停，T 回到出发岸。",
                Anchor = new Vector3(0f, 0.05f, 0f),
                AnchorYaw = 90f,
                OverviewBounds = new Bounds(new Vector3(7f, 0f, 0f), new Vector3(19f, 7f, 8f)),
                Build = Build
            };
        }

        private static void Build(RoomBuilder b)
        {
            Palette m = b.Materials;
            b.Floor("Departure", -2f, 3.7f, -2.5f, 2.5f, null);
            b.Floor("Arrival", 12f, 16f, -2.5f, 2.5f, null);
            b.Wall("N side", -2f, 16f, 2.5f, 2.8f, 3f, null);
            b.Wall("S side", -2f, 16f, -2.8f, -2.5f, 3f, null);
            b.Wall("Back", -2.3f, -2f, -2.5f, 2.5f, 3f, null);
            b.Wall("End", 16f, 16.3f, -2.5f, 2.5f, 3f, null);
            InteractionArt.Place("A12", b.Root, new Vector3(3.13f, -0.20f, 0f),
                Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            InteractionArt.Place("A12", b.Root, new Vector3(12.57f, -0.20f, 0f),
                Quaternion.Euler(0f, -90f, 0f), Vector3.one);

            Transform model = InteractionArt.Place("M13", b.Root, new Vector3(4.50f, -0.5875f, 0f),
                Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            // The imported boarding axis is +Z; rotate to match the two banks.
            Transform carrier = InteractionArt.Node(model, "CTRL_Carrier");
            GameObject deck = b.Box("Ferry deck collision", new Vector3(4.50f, -0.05f, 0f),
                new Vector3(1.60f, 0.10f, 2.78f), m.Metal, 10, true);
            deck.transform.SetParent(carrier, true);
            deck.GetComponent<MeshRenderer>().enabled = false;
            FerryPlatform ferry = b.Root.gameObject.AddComponent<FerryPlatform>();
            ferry.Carrier = carrier;
            ferry.Deck = deck.GetComponent<BoxCollider>();
            ferry.Travel = Vector3.right * 6.70f;
            ferry.Launch = InteractionMechanisms.FitPlate(b,
                b.Plate("A", "发车测试板", new Vector3(1.75f, 0.09f, 0f), new Vector2(1.45f, 1.45f)), "M04");
            Transform flag = InteractionArt.Place("M15", b.Root, new Vector3(3.1f, 0f, 1.42f),
                Quaternion.Euler(0f, -90f, 0f), Vector3.one);
            Transform brake = InteractionArt.Place("M14", b.Root, new Vector3(4.91f, -0.59f, -1.10f),
                Quaternion.identity, Vector3.one);
            ferry.Semaphore = InteractionArt.Node(flag, "CTRL_Semaphore");
            ferry.BrakeLeft = InteractionArt.Node(brake, "CTRL_BrakeJaw_L");
            ferry.BrakeRight = InteractionArt.Node(brake, "CTRL_BrakeJaw_R");
            ferry.Signal = b.NewLight("Departure signal", new Vector3(3.10f, 1.05f, 1.42f),
                new Color(1f, 0.67f, 0.25f), 1.5f, 3f);
            b.WorldLabel("发车板 A", new Vector3(1.75f, 1.1f, 0f), new Color(1f, 0.8f, 0.5f), 0.030f);
            b.NewLight("Departure", new Vector3(1.4f, 2.9f, 0f), new Color(0.58f, 0.83f, 1f), 1.7f, 8f);
            b.NewLight("Arrival", new Vector3(13f, 2.8f, 0f), new Color(1f, 0.82f, 0.48f), 1.8f, 9f);
            b.Exit("渡车测试出口", new Vector3(14.7f, 1.3f, 0f), new Vector3(1.4f, 2.6f, 4f));
        }
    }
}
