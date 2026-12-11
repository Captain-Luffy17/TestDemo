using UnityEngine;

namespace YesterdaysMe
{
    public class BridgeMover : MonoBehaviour, IPressureTarget, ILightPowerTarget
    {
        [SerializeField] private Vector3 extendedOffset = Vector3.right * 5f;
        [SerializeField] private float moveSpeed = 3f;

        private Vector3 retractedPosition;
        private bool pressurePressed;
        private bool lightPowered;
        private Rigidbody body;

        internal bool IsFullyExtended => extendedOffset.sqrMagnitude > .0001f &&
            ((body != null ? body.position : transform.position) -
             (retractedPosition + extendedOffset)).sqrMagnitude <= .000225f;

        private void Awake()
        {
            retractedPosition = transform.position;
            SetLayerRecursively(transform, 10);
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }

        private void FixedUpdate()
        {
            Vector3 destination = retractedPosition + ((pressurePressed || lightPowered) ? extendedOffset : Vector3.zero);
            Vector3 nextPosition = Vector3.MoveTowards(
                body != null ? body.position : transform.position,
                destination,
                moveSpeed * Time.fixedDeltaTime);
            if (body != null)
                body.MovePosition(nextPosition);
            else
                transform.position = nextPosition;
        }

        public void SetPressed(bool pressed)
        {
            pressurePressed = pressed;
        }

        public void SetPowered(bool powered)
        {
            lightPowered = powered;
        }

        private static void SetLayerRecursively(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            foreach (Transform child in target)
                SetLayerRecursively(child, layer);
        }
    }
}
