using UnityEngine;

namespace YesterdaysMe
{
    public class MovingReceiver : MonoBehaviour
    {
        [SerializeField] private Vector3 localTravelDirection = Vector3.right;
        [SerializeField] private float travelDistance = 5f;
        [SerializeField] private float moveSpeed = 1.5f;
        [SerializeField] private PressurePlateSwitch stopButton;
        [SerializeField] private LightReceiver lightReceiver;
        [SerializeField] private DoorMover[] doors;
        [SerializeField] private float doorAlignmentDistance = 1.75f;

        private Vector3 startPosition;
        private float progress;
        private int direction = 1;

        private void Awake()
        {
            startPosition = transform.localPosition;
        }

        private void Update()
        {
            bool stopped = stopButton != null && stopButton.IsPressed;
            if (!stopped)
            {
                progress += direction * moveSpeed * Time.deltaTime;
                if (progress >= travelDistance)
                {
                    progress = travelDistance;
                    direction = -1;
                }
                else if (progress <= 0f)
                {
                    progress = 0f;
                    direction = 1;
                }

                transform.localPosition = startPosition + localTravelDirection.normalized * progress;
            }

            if (doors == null)
                return;

            DoorMover alignedDoor = null;
            float closestDistance = doorAlignmentDistance;
            if (lightReceiver != null && lightReceiver.IsPowered)
            {
                foreach (DoorMover door in doors)
                {
                    if (door == null)
                        continue;

                    float distance = Vector3.Distance(transform.position, door.transform.position);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        alignedDoor = door;
                    }
                }
            }

            foreach (DoorMover door in doors)
            {
                if (door != null)
                    door.SetOpen(door == alignedDoor);
            }
        }
    }
}
