using UnityEngine;

namespace YesterdaysMe
{
    public class MovingPlatform : MonoBehaviour, ILightPowerTarget
    {
        [SerializeField] private Vector3 raisedOffset = Vector3.up * 6f;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private bool startsRaised;
        [SerializeField] private bool reverseLightSignal;
        [SerializeField] private bool shuttleWhileRaised;
        [SerializeField] private float bottomPauseDuration;
        [SerializeField] private float topPauseDuration;
        [SerializeField] private Transform[] carriedObjects;

        private Vector3 lowerPosition;
        private float travelProgress;
        private int travelDirection = 1;
        private float bottomPauseRemaining;
        private float topPauseRemaining;
        private bool powered;
        private bool lowered;
        private bool blocked;
        private Rigidbody body;

        public bool IsRaised => powered && !lowered && !blocked;
        internal Vector3 AudioPosition => body != null ? body.position : transform.position;
        internal bool IsAtEndpoint => (AudioPosition - lowerPosition).sqrMagnitude <= .000225f ||
            (AudioPosition - (lowerPosition + raisedOffset)).sqrMagnitude <= .000225f;

        private void Awake()
        {
            lowerPosition = transform.position;
            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
            gameObject.layer = 10;
            if (startsRaised)
            {
                transform.position = lowerPosition + raisedOffset;
                travelProgress = 1f;
            }
        }

        private void FixedUpdate()
        {
            if (blocked)
                return;

            bool shouldRaise = !lowered && powered != reverseLightSignal;
            Vector3 target;
            if (shuttleWhileRaised)
            {
                float travelDistance = raisedOffset.magnitude;
                if (travelDistance > 0.0001f)
                {
                    float progressStep = moveSpeed * Time.fixedDeltaTime / travelDistance;
                    if (travelProgress <= 0f && bottomPauseRemaining > 0f)
                        bottomPauseRemaining = Mathf.Max(0f, bottomPauseRemaining - Time.fixedDeltaTime);
                    if (travelProgress >= 1f && topPauseRemaining > 0f)
                        topPauseRemaining = Mathf.Max(0f, topPauseRemaining - Time.fixedDeltaTime);

                    if (travelProgress <= 0f && bottomPauseRemaining > 0f)
                    {
                        travelProgress = 0f;
                    }
                    else if (travelProgress >= 1f && topPauseRemaining > 0f)
                    {
                        travelProgress = 1f;
                    }
                    else if (shouldRaise)
                    {
                        travelProgress = Mathf.Clamp01(travelProgress + travelDirection * progressStep);
                        if (travelProgress >= 1f)
                        {
                            travelDirection = -1;
                            topPauseRemaining = topPauseDuration;
                        }
                        else if (travelProgress <= 0f)
                        {
                            travelDirection = 1;
                            bottomPauseRemaining = bottomPauseDuration;
                        }
                    }
                    else
                    {
                        float previousProgress = travelProgress;
                        travelProgress = Mathf.MoveTowards(travelProgress, 0f, progressStep);
                        if (travelProgress <= 0f)
                        {
                            travelDirection = 1;
                            if (previousProgress > 0f)
                                bottomPauseRemaining = bottomPauseDuration;
                        }
                    }
                }

                target = lowerPosition + raisedOffset * travelProgress;
            }
            else
            {
                target = lowerPosition + (shouldRaise ? raisedOffset : Vector3.zero);
            }

            Vector3 previousPosition = body != null ? body.position : transform.position;
            Vector3 nextPosition = Vector3.MoveTowards(previousPosition, target, moveSpeed * Time.fixedDeltaTime);
            if (body != null)
                body.MovePosition(nextPosition);
            else
                transform.position = nextPosition;
            Vector3 delta = nextPosition - previousPosition;

            if (delta.sqrMagnitude > 0f && carriedObjects != null)
            {
                foreach (Transform carried in carriedObjects)
                {
                    if (carried != null)
                        carried.position += delta;
                }
            }
        }

        public void SetPowered(bool value)
        {
            powered = value;
        }

        // A second, higher-priority light input that sends the platform back down (Layer2 revisit).
        public void SetLowered(bool value)
        {
            lowered = value;
            if (value)
            {
                // The bridge signal overrides the top dwell and cancels the current shuttle leg.
                topPauseRemaining = 0f;
                travelDirection = 1;
            }
        }

        public void SetBlocked(bool value)
        {
            blocked = value;
        }
    }
}
