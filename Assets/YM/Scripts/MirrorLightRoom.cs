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
            MirrorLightPuzzle puzzle = BuildOptics(b, 16f);
            puzzle.Gate = b.Gate("ML", "镜光门", new Vector3(13.1f, 1.5f, -2.69f),
                new Vector3(0.52f, 3f, 5.02f), "", PlateMode.Pressed, 0f);
            InteractionMechanisms.FitGate(b, puzzle.Gate, "M09");
            b.Exit("测试房出口", new Vector3(15.0f, 1.5f, -2.7f), new Vector3(1.45f, 3f, 4.9f));

            puzzle.ResetState();
        }

        internal static MirrorLightPuzzle BuildOptics(RoomBuilder b, float farWall, float dividerHeight = 3f)
        {
            Palette m = b.Materials;
            b.Wall("Divider west", 2f, 6.46f, -0.16f, 0.16f, dividerHeight, m.WallDark);
            b.Wall("Divider east", 9.54f, farWall, -0.16f, 0.16f, dividerHeight, m.WallDark);
            Transform slit = InteractionArt.Place("A02", b.Root, new Vector3(8f, 0f, 0f), Quaternion.identity, Vector3.one);
            foreach (MeshRenderer panel in slit.GetComponentsInChildren<MeshRenderer>())
            {
                if (panel.sharedMaterial.name != "YM_stone")
                    continue;

                Bounds bounds = panel.bounds;
                b.Box("Slit wall collision", bounds.center, bounds.size, m.WallDark, 11, true)
                    .GetComponent<MeshRenderer>().enabled = false;
            }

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
            Transform caseModel = InteractionArt.Place("P06", b.Root, mirrorHome + Vector3.down * 0.40f,
                Quaternion.identity, Vector3.one);
            puzzle.MirrorHome = Station(b, "取镜", mirrorHome, 0.84f, m, teal,
                caseModel.position + new Vector3(-0.40f, 0.41f, 0f), Quaternion.Euler(-90f, -90f, 0f));
            puzzle.LampHome = Station(b, "取灯", lampHome, 1.06f, m, gold,
                new Vector3(lampHome.x, 1.077f, lampHome.z), Quaternion.Euler(0f, 90f, 0f));

            Transform rackModel = InteractionArt.Place("P04", b.Root, rack + Vector3.down * 0.81f,
                Quaternion.Euler(0f, 135f, 0f), Vector3.one);
            puzzle.Yoke = InteractionArt.Node(rackModel, "CTRL_MirrorYoke");
            puzzle.Rack = InteractionArt.Node(puzzle.Yoke, "SOCKET_GlassFit");
            // The slot datum is inside the cradle. Seat the tongue at its open front.
            puzzle.Rack.position += rackModel.forward * 0.060f + Vector3.up * 0.035f;
            puzzle.MirrorModel = InteractionArt.Place("P03", b.Root, puzzle.MirrorHome.position,
                puzzle.MirrorHome.rotation, Vector3.one);
            puzzle.MirrorTongue = InteractionArt.Node(puzzle.MirrorModel, "SOCKET_Tongue");
            Transform mirrorFace = InteractionArt.Node(puzzle.MirrorModel, "SOCKET_MirrorFace");
            puzzle.Mirror = puzzle.MirrorModel.gameObject.AddComponent<BoxCollider>();
            puzzle.Mirror.size = new Vector3(0.468f, 0.622f, 0.008f);
            puzzle.Mirror.center = new Vector3(0f, 0.453f, 0.043f);
            Pose seated = InteractionArt.Fit(puzzle.MirrorModel, puzzle.MirrorTongue, puzzle.Rack.position, rackModel.rotation);
            InteractionArt.SetPose(puzzle.MirrorModel, seated);
            rackModel.position += rack - mirrorFace.position;
            Station(b, "镜架 M", rack, rackModel.position.y, m, teal, rack, Quaternion.identity);

            Transform dock = InteractionArt.Place("P02", b.Root, socket + Vector3.down * 0.235f,
                Quaternion.identity, Vector3.one);
            Transform dockFit = InteractionArt.Node(dock, "SOCKET_LampFit");
            // The fit marker denotes the cradle centre, the lamp marker denotes its rear contacts.
            puzzle.Socket = InteractionArt.Anchor("Dock contacts", dock, dockFit.position + Vector3.up * 0.025f - dock.forward * 0.26f, dock.rotation);
            puzzle.LeftLatch = InteractionArt.Node(dock, "CTRL_Latch_L");
            puzzle.RightLatch = InteractionArt.Node(dock, "CTRL_Latch_R");
            Station(b, "灯座 L", socket, dock.position.y, m, gold, socket, Quaternion.identity);
            puzzle.Lamp = InteractionArt.Place("P01", b.Root, puzzle.LampHome.position, puzzle.LampHome.rotation, Vector3.one);
            puzzle.LampDock = InteractionArt.Node(puzzle.Lamp, "SOCKET_Dock");
            puzzle.LampGrip = InteractionArt.Node(puzzle.Lamp, "SOCKET_Grip");
            puzzle.BeamOrigin = InteractionArt.Node(puzzle.Lamp, "SOCKET_BeamOrigin");
            puzzle.LampLens = InteractionArt.Node(puzzle.Lamp, "P01_004_glow").GetComponent<MeshRenderer>();
            puzzle.LampLensOff = puzzle.LampLens.sharedMaterial;
            puzzle.LampLensOn = m.LampWarm;

            Transform sensor = InteractionArt.Place("P05", b.Root, receiver + new Vector3(0.31f, -0.24f, 0f),
                Quaternion.Euler(0f, -90f, 0f), Vector3.one);
            Transform sensorHit = InteractionArt.Node(sensor, "SOCKET_HitCenter");
            Transform sensorTarget = InteractionArt.Anchor("Receiver aperture", sensor, sensorHit.position, sensor.rotation);
            BoxCollider target = sensorTarget.gameObject.AddComponent<BoxCollider>();
            target.size = new Vector3(0.32f, 0.32f, 0.018f);
            puzzle.Receiver = target;
            puzzle.ReceiverFace = InteractionArt.Node(sensor, "P05_002_mirror").GetComponent<MeshRenderer>();
            puzzle.ReceiverOn = m.LampGreen;
            puzzle.ReceiverOff = puzzle.ReceiverFace.sharedMaterial;
            puzzle.ReceiverGlow = b.NewLight("Receiver glow", receiver + Vector3.left * 0.25f, teal, 1.2f, 3.4f);
            Station(b, "光接收器", receiver, sensor.position.y, m, teal, receiver, Quaternion.identity);
            puzzle.IncidentBeam = b.Box("Incident ray", Vector3.zero, Vector3.one, m.LampWarm, 0, false).transform;
            puzzle.ReflectedBeam = b.Box("Reflected ray", Vector3.zero, Vector3.one, m.LampWarm, 0, false).transform;
            puzzle.ImpactLight = b.NewLight("Reflected spot", receiver, gold, 0.65f, 0.75f);
            b.NewLight("Entry light", new Vector3(0f, 2.8f, 0f), new Color(0.65f, 0.82f, 1f), 0.9f, 9f);
            b.NewLight("Mirror bench light", new Vector3(6.2f, 2.7f, 3f), teal, 0.8f, 9f);
            b.NewLight("Lamp bench light", new Vector3(6.2f, 2.7f, -3f), gold, 0.8f, 9f);
            b.NewLight("Door light", new Vector3(12f, 2.7f, -3f), gold, 0.7f, 7f);
            puzzle.ResetState();
            return puzzle;
        }

        private static Transform Station(RoomBuilder builder, string label, Vector3 center, float height,
            Palette materials, Color color, Vector3 position, Quaternion rotation)
        {
            builder.WorldLabel(label, center + Vector3.up * 0.74f, color, 0.024f);
            builder.Box(label + " base", new Vector3(center.x, height * 0.5f, center.z),
                new Vector3(0.90f, height, 0.80f), materials.Metal, 0, true);
            return InteractionArt.Anchor(label + " anchor", builder.Root, position, rotation);
        }
    }
}
