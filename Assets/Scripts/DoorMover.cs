using UnityEngine;

namespace YesterdaysMe
{
    public class DoorMover : MonoBehaviour, ILightPowerTarget, IPressureTarget
    {
        [SerializeField] private Vector3 openOffset = Vector3.up * 3f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private bool startsOpen;

        private Vector3 closedPosition;
        private bool manuallyOpen;
        private bool lightPowered;
        private bool pressurePressed;
        private Rigidbody body;

        internal bool WantsOpen => manuallyOpen || lightPowered || pressurePressed;
        internal bool IsFullyOpen => openOffset.sqrMagnitude > .0001f &&
            ((body != null ? body.position : transform.position) -
             (closedPosition + openOffset)).sqrMagnitude <= .000225f;

        private void Awake()
        {
            closedPosition = transform.position;
            manuallyOpen = startsOpen;
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        private void FixedUpdate()
        {
            bool isOpen = WantsOpen;
            Vector3 destination = closedPosition + (isOpen ? openOffset : Vector3.zero);
            Vector3 nextPosition = Vector3.MoveTowards(
                body != null ? body.position : transform.position,
                destination,
                moveSpeed * Time.fixedDeltaTime);
            if (body != null)
                body.MovePosition(nextPosition);
            else
                transform.position = nextPosition;
        }

        public void SetOpen(bool open)
        {
            manuallyOpen = open;
        }

        public void SetPowered(bool powered)
        {
            lightPowered = powered;
        }

        public void SetPressed(bool pressed)
        {
            pressurePressed = pressed;
        }
    }
}
