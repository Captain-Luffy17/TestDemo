using UnityEngine;

namespace YesterdaysMe.Game
{
    internal static class InteractionMechanisms
    {
        private static readonly Vector3 GateScaleBase = new Vector3(2.08f, 2.332f, 0.46f);

        public static void FitGate(RoomBuilder builder, Mechanism gate, string modelId)
        {
            Bounds target = gate.BodyRenderer.bounds;
            bool exit = modelId == "M09";
            Vector3 sourceSize = exit ? new Vector3(1.74f, 2.8f, 0.46f) : GateScaleBase;
            Vector3 scale = new Vector3(target.size.z / sourceSize.x, target.size.y / sourceSize.y, 1f);
            Vector3 foot = new Vector3(target.center.x, target.min.y - (exit ? 0.05f : 0.08f) * scale.y, target.center.z);
            Transform model = InteractionArt.Place(modelId, builder.Root, foot, Quaternion.Euler(0f, 90f, 0f), scale);
            Transform leaf = InteractionArt.Node(model, "CTRL_DoorLeaf");
            leaf.SetParent(gate.transform, true);
            gate.HoldClearAtThreshold = true;
            gate.BodyRenderer.enabled = false;
            gate.StripRenderer.enabled = false;
        }

        public static EchoPlate FitPlate(RoomBuilder builder, EchoPlate plate, string id)
        {
            plate.GetComponent<MeshRenderer>().enabled = false;
            plate.TopRenderer.enabled = false;
            Vector3 size = plate.HalfExtents * 2f;
            Bounds surface = plate.GetComponent<BoxCollider>().bounds;
            bool scale = id == "M05";
            // Keep the existing walking height. The mechanism is recessed into the floor.
            float top = scale ? 0.3525f : id == "M02" ? 0.3587f : 0.3425f;
            Transform model = InteractionArt.Place(id, builder.Root, plate.SurfaceCenter + Vector3.up * (surface.max.y - plate.SurfaceCenter.y - top),
                Quaternion.identity, new Vector3(size.x / (scale ? 1.815f : 1.22f), 1f, size.z / (scale ? 1.25f : 1f)));
            plate.Tread = InteractionArt.Node(model, scale ? "CTRL_WeighDeck" : "CTRL_Tread");
            if (scale)
                plate.Dial = InteractionArt.Node(model, "CTRL_DialNeedle");
            return plate;
        }

        public static void FitBridge(RoomBuilder builder, Mechanism bridge)
        {
            Bounds body = bridge.BodyRenderer.bounds;
            Vector3 extendedCenter = body.center + bridge.OpenOffset;
            float leafLength = body.size.x / 3f + 0.03f;
            Vector3 artScale = new Vector3(leafLength / 1.12f, 0.88f, body.size.z / 1.31f);
            Transform model = InteractionArt.Place("M06", builder.Root,
                new Vector3(body.max.x - 1.465f * artScale.x, -0.50f, body.center.z),
                Quaternion.identity, artScale);

            bridge.BridgeLeaves = new Transform[3];
            bridge.LeafStart = new Vector3[3];
            bridge.LeafEnd = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                Transform leaf = InteractionArt.Node(model, "CTRL_BridgeLeaf" + (i + 1));
                Renderer deck = leaf.GetChild(0).GetComponent<Renderer>();
                Bounds initial = deck.bounds;
                Vector3 targetCenter = new Vector3(extendedCenter.x + (i - 1) * (leafLength - 0.03f),
                    -initial.extents.y, body.center.z);
                bridge.BridgeLeaves[i] = leaf;
                bridge.LeafStart[i] = leaf.position;
                bridge.LeafEnd[i] = leaf.position + targetCenter - initial.center;
                BoxCollider collider = leaf.gameObject.AddComponent<BoxCollider>();
                collider.center = leaf.InverseTransformPoint(initial.center);
                Vector3 localSize = leaf.InverseTransformVector(initial.size);
                collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
                leaf.gameObject.layer = bridge.gameObject.layer;
            }

            bridge.BodyRenderer.enabled = false;
            bridge.StripRenderer.enabled = false;
            bridge.GetComponent<BoxCollider>().enabled = false;
        }

        public static void FitRelay(RoomBuilder builder, EchoPlate source, Vector3 position, float branchLength)
        {
            Palette m = builder.Materials;
            Transform relay = InteractionArt.Place("M11", builder.Root, position, Quaternion.identity, Vector3.one);
            Transform conduits = InteractionArt.Place("D16", builder.Root, position + Vector3.up * 1.38f,
                Quaternion.identity, Vector3.one);
            RelayFeedback control = relay.gameObject.AddComponent<RelayFeedback>();
            control.Source = source;
            control.FirstContact = InteractionArt.Node(relay, "CTRL_Contact_L");
            control.SecondContact = InteractionArt.Node(relay, "CTRL_Contact_R");
            control.Idle = m.Metal;
            control.Energized = m.LampWarm;
            control.FirstLine = builder.Box("Power to gate one", position + new Vector3(-branchLength * 0.5f - 0.08f, 1.32f, 0.07f),
                new Vector3(branchLength, 0.027f, 0.028f), m.Metal, 0, false).GetComponent<MeshRenderer>();
            control.SecondLine = builder.Box("Power to gate two", position + new Vector3(branchLength * 0.5f, 1.42f, 0.07f),
                new Vector3(branchLength, 0.027f, 0.028f), m.Metal, 0, false).GetComponent<MeshRenderer>();
            conduits.name = "D16 Relay conduits";
            control.Init();
        }

        public static void FitCrate(RoomBuilder builder, CrateController crate)
        {
            MeshRenderer body = crate.GetComponent<MeshRenderer>();
            Bounds bounds = body.bounds;
            body.enabled = false;

            Transform model = InteractionArt.Place("P07", builder.Root,
                new Vector3(bounds.center.x, bounds.min.y - 0.01f, bounds.center.z),
                Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            model.SetParent(crate.transform, true);
            crate.Wheels = new[]
            {
                InteractionArt.Node(model, "CTRL_Wheel_L1"),
                InteractionArt.Node(model, "CTRL_Wheel_L2"),
                InteractionArt.Node(model, "CTRL_Wheel_R1"),
                InteractionArt.Node(model, "CTRL_Wheel_R2")
            };

            // Rails follow the same centreline as the crate and stop just before the scale.
            float lastRailEnd = crate.MaxX - 1f;
            float firstRailEnd = (crate.MinX - 0.7f + lastRailEnd) * 0.5f;
            Rail(builder, crate.MinX - 0.7f, firstRailEnd, bounds.center.z, false);
            Rail(builder, firstRailEnd, lastRailEnd, bounds.center.z, true);
        }

        private static void Rail(RoomBuilder builder, float start, float end, float z, bool removeStop)
        {
            Transform rail = InteractionArt.Place("M12", builder.Root, new Vector3((start + end) * 0.5f, -0.106f, z),
                Quaternion.identity, new Vector3((end - start) / 2.96f, 1f, 0.35f / 0.37f));
            if (!removeStop)
                return;

            InteractionArt.Node(rail, "M12_001_rubber").gameObject.SetActive(false);
            InteractionArt.Node(rail, "M12_003_rubber").gameObject.SetActive(false);
        }
    }
}
