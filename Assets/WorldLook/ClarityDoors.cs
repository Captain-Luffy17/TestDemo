using UnityEngine;
using YesterdaysMe;

[DisallowMultipleComponent]
public sealed class ClarityDoors : MonoBehaviour
{
    public int Count { get; private set; }
    public bool Initialized { get; private set; }
    public event System.Action<int> Advanced;

    private DoorMover[] doors;
    private readonly bool[] counted = new bool[3];

    private void Start()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name != "Layer3") continue;
            doors = root.GetComponentsInChildren<DoorMover>(true);
            break;
        }

        if (doors == null || doors.Length != counted.Length)
        {
            Debug.LogWarning($"Clarity expected 3 doors under Layer3, found {doors?.Length ?? 0}.", this);
            enabled = false;
            return;
        }

        SampleDoors();
        Initialized = true;
    }

    // Match FinalSceneAudio.BindDoor's endpoint and sampling phase.
    private void LateUpdate() => SampleDoors();

    private void SampleDoors()
    {
        for (int i = 0; i < doors.Length; i++)
        {
            var door = doors[i];
            if (counted[i] || !door || !door.isActiveAndEnabled || !door.IsFullyOpen) continue;
            counted[i] = true;
            Count++;
            Advanced?.Invoke(Count);
        }

        if (Count == doors.Length) enabled = false;
    }
}
