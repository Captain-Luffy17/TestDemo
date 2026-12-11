using UnityEngine;

namespace YesterdaysMe
{
    public class DoorPairSwitch : MonoBehaviour, IPressureTarget
    {
        [SerializeField] private DoorMover firstDoor;
        [SerializeField] private DoorMover secondDoor;

        internal DoorMover FirstDoor => firstDoor;
        internal DoorMover SecondDoor => secondDoor;

        private void Start()
        {
            // Runs after DoorMover.Awake so the initial state is not overwritten by startsOpen.
            ApplyState(false);
        }

        public void SetPressed(bool pressed)
        {
            ApplyState(pressed);
        }

        private void ApplyState(bool pressed)
        {
            if (firstDoor != null)
                firstDoor.SetOpen(!pressed);
            if (secondDoor != null)
                secondDoor.SetOpen(pressed);
        }
    }
}
