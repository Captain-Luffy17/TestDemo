using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Collider))]
    public class MirrorSurface : MonoBehaviour
    {
        [SerializeField] private Vector3 localSurfaceNormal = Vector3.forward;

        public bool IsInstalled
        {
            get
            {
                CarryablePuzzleItem item = GetComponentInParent<CarryablePuzzleItem>();
                return item == null || item.CurrentPlace != null;
            }
        }

        public Vector3 Reflect(Vector3 incomingDirection)
        {
            Vector3 normal = transform.TransformDirection(localSurfaceNormal).normalized;
            return Vector3.Reflect(incomingDirection, normal).normalized;
        }
    }
}
