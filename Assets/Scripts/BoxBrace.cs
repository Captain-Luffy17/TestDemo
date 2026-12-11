using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Rigidbody))]
    public class BoxBrace : MonoBehaviour
    {
        [SerializeField] private MovingPlatform platform;
        [SerializeField, Min(0f)] private float maxTravelDistance = 2.2f;
        [SerializeField, Min(0f)] private float maxStepHeight = 0.5f;
        [SerializeField, Min(0f)] private float stepSpeed = 6f;
        [SerializeField, Min(0f)] private float fallSpeed = 6f;
        [SerializeField, Min(0f)] private float returnSpeed = 3f;
        [SerializeField, Min(0f)] private float returnAcceleration = 6f;
        [SerializeField, Min(0f)] private float platformReach = 0.25f;

        private Rigidbody body;
        private Collider boxCollider;
        private Collider platformCollider;
        private Vector3 homePosition;
        private Vector3 travelDirection;
        private float halfHeight;

        internal Vector3 OutboundDirection => travelDirection;
        internal float Displacement => Vector3.Dot(body.position - homePosition, travelDirection);

        private void Awake()
        {
            gameObject.layer = 10;
            body = GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            homePosition = body.position;

            boxCollider = GetComponent<Collider>();
            if (boxCollider == null)
                Debug.LogError("BoxBrace requires a collider on the box.", this);
            else
                halfHeight = boxCollider.bounds.extents.y;

            travelDirection = Vector3.right;
            if (platform != null)
            {
                platformCollider = platform.GetComponent<Collider>();
                if (platformCollider == null)
                    Debug.LogError("BoxBrace target platform requires a collider.", platform);

                if (Vector3.Dot(travelDirection, platform.transform.position - homePosition) < 0f)
                    travelDirection = -travelDirection;
            }
            else
            {
                Debug.LogError("BoxBrace has no moving platform assigned.", this);
            }
        }

        private void FixedUpdate()
        {
            ApplyTravelLimits();
            ApplySupportHeight();
            ApplyReturnForce();
        }

        private void ApplyTravelLimits()
        {
            float distance = Vector3.Dot(body.position - homePosition, travelDirection);
            float clampedDistance = Mathf.Clamp(distance, 0f, maxTravelDistance);
            if (!Mathf.Approximately(distance, clampedDistance))
            {
                Vector3 railPosition = homePosition + travelDirection * clampedDistance;
                body.position = new Vector3(railPosition.x, body.position.y, railPosition.z);
            }

            float speed = Vector3.Dot(body.velocity, travelDirection);
            if ((distance <= 0f && speed < 0f) || (distance >= maxTravelDistance && speed > 0f))
                body.velocity -= travelDirection * speed;
        }

        private void ApplySupportHeight()
        {
            if (boxCollider == null)
                return;

            float bottom = body.position.y - halfHeight;
            float offset = GetSupportHeight(bottom) + halfHeight - body.position.y;
            Vector3 velocity = body.velocity;
            if (offset > 0.005f)
                velocity.y = Mathf.Min(stepSpeed, offset / Time.fixedDeltaTime);
            else if (offset < -0.005f)
                velocity.y = -Mathf.Min(fallSpeed, -offset / Time.fixedDeltaTime);
            else
                velocity.y = 0f;
            body.velocity = velocity;
        }

        private float GetSupportHeight(float bottom)
        {
            float support = float.NegativeInfinity;
            Bounds bounds = boxCollider.bounds;

            Vector3 origin = body.position + Vector3.up * 0.05f;
            Vector3 castExtents = new Vector3(bounds.extents.x * 0.85f, 0.02f, bounds.extents.z * 0.85f);
            float castDistance = bounds.extents.y + maxStepHeight;
            if (Physics.BoxCast(origin, castExtents, Vector3.down, out RaycastHit hit, Quaternion.identity,
                    castDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider != null && !hit.collider.transform.IsChildOf(transform))
            {
                support = Mathf.Max(support, hit.point.y);
            }

            // Step assist: the platform edge stays climbable while it is close enough in height.
            if (platformCollider != null)
            {
                Bounds plate = platformCollider.bounds;
                bool withinReach =
                    bounds.min.x <= plate.max.x + platformReach &&
                    bounds.max.x >= plate.min.x - platformReach &&
                    bounds.min.z <= plate.max.z + platformReach &&
                    bounds.max.z >= plate.min.z - platformReach;
                if (withinReach && plate.max.y <= bottom + maxStepHeight)
                    support = Mathf.Max(support, plate.max.y);
            }

            return float.IsNegativeInfinity(support) ? bottom - 1f : support;
        }

        private void ApplyReturnForce()
        {
            if (Vector3.Dot(body.position - homePosition, travelDirection) <= 0f)
                return;

            body.AddForce(-travelDirection * returnAcceleration, ForceMode.Acceleration);
            float returnVelocity = Vector3.Dot(body.velocity, travelDirection);
            if (returnVelocity < -returnSpeed)
                body.velocity += travelDirection * (-returnSpeed - returnVelocity);
        }

        private void Update()
        {
            UpdatePlatformBlock();
        }

        private void OnDisable()
        {
            if (platform != null)
                platform.SetBlocked(false);
        }

        private void UpdatePlatformBlock()
        {
            if (platform == null || boxCollider == null || platformCollider == null)
                return;

            Bounds box = boxCollider.bounds;
            Bounds plate = platformCollider.bounds;
            bool overlapsHorizontally =
                box.min.x < plate.max.x && box.max.x > plate.min.x &&
                box.min.z < plate.max.z && box.max.z > plate.min.z;
            bool restingOnTop = box.min.y >= plate.max.y - 0.12f && box.min.y <= plate.max.y + 0.12f;
            platform.SetBlocked(overlapsHorizontally && restingOnTop);
        }
    }
}
