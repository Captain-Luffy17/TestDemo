using UnityEngine;

namespace YesterdaysMe
{
    // A stand that slides back and forth. Pressing its button freezes it, and it stays frozen
    // for good once the stand's receiver is lit while the button is held.
    public class MovingPuzzlePlace : MonoBehaviour, IPressureTarget
    {
        [SerializeField] private Vector3 travelOffset = Vector3.right * 6f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private LightReceiver receiver;
        [SerializeField] private PuzzlePlace socket;
        [SerializeField] private MonoBehaviour lockedTarget;

        private Vector3 startPosition;
        private float progress;
        private int direction = 1;
        private bool pressed;
        private bool latched;

        public bool IsStopped => pressed || latched;
        internal bool IsLatched => latched;
        internal LightReceiver TimingReceiver => receiver;
        internal DoorMover ExitDoor => lockedTarget as DoorMover;

        private void Awake()
        {
            startPosition = transform.position;
        }

        private void FixedUpdate()
        {
            if (latched)
                return;

            // While the button is held the stand stays put, so the receiver keeps being sampled:
            // the lock only happens if light actually lands on it during the hold.
            if (pressed)
            {
                TryLatch();
                return;
            }

            float distance = travelOffset.magnitude;
            if (distance < 0.0001f)
                return;

            progress += direction * moveSpeed * Time.fixedDeltaTime / distance;
            if (progress >= 1f)
            {
                progress = 1f;
                direction = -1;
            }
            else if (progress <= 0f)
            {
                progress = 0f;
                direction = 1;
            }

            transform.position = startPosition + travelOffset * progress;
        }

        public void SetPressed(bool value)
        {
            pressed = value;
            if (value)
                TryLatch();
        }

        private void TryLatch()
        {
            if (latched || receiver == null || !receiver.IsPowered)
                return;

            // The receiver may also be lit from elsewhere; the lock only counts when the lamp
            // installed on this sliding stand is the light source landing on it.
            if (socket != null && !SocketLampLightsReceiver())
                return;

            latched = true;
            if (lockedTarget is ILightPowerTarget target)
                target.SetPowered(true);
        }

        private bool SocketLampLightsReceiver()
        {
            CarryablePuzzleItem lamp = socket.PlacedItem;
            if (lamp == null)
                return false;

            LightBeamEmitter emitter = lamp.GetComponent<LightBeamEmitter>();
            return receiver.IsLitBy(emitter);
        }
    }
}
