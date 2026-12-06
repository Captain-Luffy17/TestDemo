using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    // Serialized on the team's Layer1 root so opening the scene and pressing Play always uses this map.
    public sealed class FinalMapBootstrap : MonoBehaviour
    {
        public static Transform Find(string path) => GameObject.Find(path)?.transform;
        static void AddFloor(string path)
        {
            Transform floor = Find(path);
            Bounds bounds = new Bounds();
            bool any = false;
            foreach (Renderer tile in floor.GetComponentsInChildren<Renderer>())
            {
                if (!tile.name.StartsWith("Jointed slab")) continue;
                if (!any) bounds = tile.bounds; else bounds.Encapsulate(tile.bounds);
                any = true;
            }
            if (!any) throw new System.InvalidOperationException("Missing slabs in " + path);
            var deck = new GameObject("Floor collider");
            deck.transform.position = new Vector3(bounds.center.x, floor.position.y - .12f, bounds.center.z);
            var collider = deck.AddComponent<BoxCollider>();
            collider.size = new Vector3(bounds.size.x, .24f, bounds.size.z);
            deck.transform.SetParent(floor, true);
        }
        void Start()
        {
            foreach (var path in new[]{"Layer1/Plane/Plane1", "Layer1/Plane/Plane2", "Layer2/Plane/Plane (3)", "Layer2/Plane/Plane (4)", "Layer3/Plane"}) AddFloor(path);
            foreach (var c in FindObjectsOfType<Camera>()) c.enabled = false;
            foreach (var a in FindObjectsOfType<AudioListener>()) a.enabled = false;
            var rig = new GameObject("Player · 昨日的我").AddComponent<FinalPlayerRig>();
            var lower = gameObject.AddComponent<FinalFloorOne>();
            var upper = gameObject.AddComponent<FinalUpperLevels>();
            rig.Initialize(lower.SpawnFeet, new Bounds(new Vector3(3,15,-30), new Vector3(45,28,85)));
            rig.LookAt(lower.SpawnFeet + Vector3.back * 10 + Vector3.up * 1.62f);
            rig.gameObject.AddComponent<FinalPlayerEchoes>();
            lower.Initialize();
            // The final Layer1 lamp supplies this gate independently of the early lift circuit.
            upper.FirstDoorSupply = () => lower.FinalSupplyLit;
            upper.FinalBottomSupply = () => lower.EBottomLit;
            upper.Initialize();
            lower.SetFinalTarget(upper.FirstDoorReceiver);
            gameObject.AddComponent<FinalMapReadout>().Configure(lower, upper);
            rig.Objective = "一层 · 找到 01 踏板，录下站在踏板上的自己，再让残影替你守桥。";
            Debug.Log("FinalMap ready: TestFinalScene");
        }
    }
}
