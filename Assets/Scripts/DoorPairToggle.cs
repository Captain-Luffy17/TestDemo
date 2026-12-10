using UnityEngine;

namespace YesterdaysMe
{
    public class DoorPairToggle : MonoBehaviour
    {
        [SerializeField] private DoorMover firstDoor;
        [SerializeField] private DoorMover secondDoor;
        [SerializeField] private bool firstDoorStartsOpen = true;
        [SerializeField] private bool allowGhost = true;

        private bool firstDoorOpen;

        private void Awake()
        {
            gameObject.layer = 10;
            firstDoorOpen = firstDoorStartsOpen;
            ApplyState();
        }

        private void OnTriggerEnter(Collider other)
        {
            bool player = other.GetComponentInParent<PlayerController>() != null;
            GhostPlayback ghost = other.GetComponentInParent<GhostPlayback>();
            if (!player && (!allowGhost || ghost == null || !ghost.IsPlaybackActive))
                return;

            firstDoorOpen = !firstDoorOpen;
            ApplyState();
        }

        private void ApplyState()
        {
            if (firstDoor != null)
                firstDoor.SetOpen(firstDoorOpen);
            if (secondDoor != null)
                secondDoor.SetOpen(!firstDoorOpen);
        }
    }
}
