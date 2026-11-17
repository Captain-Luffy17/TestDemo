using UnityEngine;

namespace YesterdaysMe
{
    public class BlobShadow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private float rayLength = 20f;
        [SerializeField] private float surfaceOffset = 0.025f;

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 origin = target.position + Vector3.up * 0.1f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, groundMask, QueryTriggerInteraction.Ignore))
                return;

            transform.position = hit.point + hit.normal * surfaceOffset;
            transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            transform.position = new Vector3(target.position.x, transform.position.y, hit.point.z);
        }
    }
}
