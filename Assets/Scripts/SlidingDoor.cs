using UnityEngine;

namespace YesterdaysMe
{
    public class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private Vector3 openOffset = Vector3.up * 3f;
        [SerializeField] private float slideSpeed = 5f;

        private Vector3 closedPosition;
        private bool open;
        private Rigidbody body;

        private void Awake()
        {
            closedPosition = transform.position;
            body = GetComponent<Rigidbody>();
            if (body != null)
                body.isKinematic = true;
        }

        private void Update()
        {
            Vector3 target = closedPosition + (open ? openOffset : Vector3.zero);
            Vector3 position = Vector3.MoveTowards(transform.position, target, slideSpeed * Time.deltaTime);
            if (body != null)
                body.MovePosition(position);
            else
                transform.position = position;
        }

        public void SetOpen(bool value)
        {
            open = value;
        }

        public void ResetState()
        {
            open = false;
            transform.position = closedPosition;
        }
    }
}
