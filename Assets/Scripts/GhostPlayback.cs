using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    public class GhostPlayback : MonoBehaviour
    {
        [SerializeField] private int ghostLayer = 9;

        private List<RecordedFrame> playbackFrames;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Renderer[] renderers;
        private Collider[] colliders;
        private Rigidbody body;
        private float playbackElapsed;
        private bool deathTimeline;
        public static event System.Action<GhostPlayback> Erased;
        private BlobShadow[] blobShadows;
        public static event System.Action<GhostPlayback> Started;

        // Only reaching the final recorded frame stamps a completion for the HUD.
        public float LastFinishedAt { get; private set; } = float.NegativeInfinity;
        public float Elapsed => playbackElapsed;
        private TianCharacterMotion characterMotion;
        private readonly List<Vector2> jumpIntervals = new List<Vector2>();

        internal TianMotionFrame CurrentMotion { get; private set; } = TianMotionFrame.Idle;
        internal float MotionTime => playbackElapsed;
        internal float SourceMoveSpeed { get; private set; } = 4.6f;

        private void Start()
        {
            if (TianCharacterMotion.IsFinalScene(gameObject))
                characterMotion = gameObject.AddComponent<TianCharacterMotion>();
        }

        public bool IsPlaybackActive => playbackFrames != null && isActiveAndEnabled;

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            SetLayerRecursively(transform, ghostLayer);
            renderers = GetComponentsInChildren<Renderer>(true);
            foreach (var surface in renderers)
                if (surface is MeshRenderer && !surface.sharedMaterial && !surface.GetComponentInParent<BlobShadow>())
                    surface.sharedMaterial = GhostLightAsh.RestingMaterial;
            colliders = GetComponentsInChildren<Collider>(true);
            blobShadows = GetComponentsInChildren<BlobShadow>(true);
            body = GetComponent<Rigidbody>();

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }

            foreach (PlayerController controller in GetComponentsInChildren<PlayerController>(true))
                controller.enabled = false;
            foreach (Camera camera in GetComponentsInChildren<Camera>(true))
                camera.enabled = false;
            foreach (AudioListener listener in GetComponentsInChildren<AudioListener>(true))
                listener.enabled = false;
            foreach (MouseLook look in GetComponentsInChildren<MouseLook>(true))
                look.enabled = false;

            SetVisible(false);
        }

        private void FixedUpdate()
        {
            if (!deathTimeline)
                AdvancePlayback(Time.fixedDeltaTime);
        }

        // 死亡演出暂停物理时，由死亡流程用非缩放时间驱动残影。
        public void BeginDeathTimeline() => deathTimeline = true;
        public void EndDeathTimeline() => deathTimeline = false;

        public void AdvanceForDeath(float unscaledDeltaTime)
        {
            if (deathTimeline && unscaledDeltaTime > 0f)
                AdvancePlayback(unscaledDeltaTime);
        }

        private void AdvancePlayback(float deltaTime)
        {
            if (playbackFrames == null || playbackFrames.Count == 0)
                return;

            float duration = playbackFrames[playbackFrames.Count - 1].time;
            playbackElapsed += deltaTime;
            if (playbackElapsed >= duration)
            {
                StopPlayback();
                LastFinishedAt = Time.time;
                return;
            }

            if (!TryGetFrame(playbackElapsed, out RecordedFrame frame))
                return;

            ApplyFrame(frame);
        }

        public void BeginPlayback(List<RecordedFrame> frames, float sourceMoveSpeed = 4.6f)
        {
            if (frames == null || frames.Count == 0)
                return;

            LastFinishedAt = float.NegativeInfinity;
            playbackFrames = new List<RecordedFrame>(frames);
            SourceMoveSpeed = sourceMoveSpeed;
            CurrentMotion = frames[0].motion;
            BuildJumpIntervals();
            characterMotion?.ResetMotion();
            playbackElapsed = 0f;
            SetVisible(true);
            enabled = true;
            if (TryGetFrame(0f, out RecordedFrame first))
            {
                if (body != null)
                {
                    body.position = first.position;
                    body.rotation = first.rotation;
                }
                else
                {
                    transform.SetPositionAndRotation(first.position, first.rotation);
                }
            }
            Started?.Invoke(this);
        }

        public void StopPlayback()
        {
            LastFinishedAt = float.NegativeInfinity;
            playbackFrames = null;
            CurrentMotion = TianMotionFrame.Idle;
            jumpIntervals.Clear();
            characterMotion?.ResetMotion();
            playbackElapsed = 0f;
            if (body != null)
            {
                body.position = initialPosition;
                body.rotation = initialRotation;
            }
            else
            {
                transform.SetPositionAndRotation(initialPosition, initialRotation);
            }
            SetVisible(false);
        }

        public void EraseByLight() => EraseByLight(transform.position);

        public void EraseByLight(Vector3 hitWorldPos)
        {
            if (!IsPlaybackActive) return;
            // Bake the currently posed body and visible carried meshes before resetting their transforms.
            Renderer[] visible = System.Array.FindAll(GetComponentsInChildren<Renderer>(),
                renderer => renderer.enabled);
            GhostLightAsh.DieByLight(transform, transform.position, transform.rotation, hitWorldPos, visible);
            StopPlayback();
            Erased?.Invoke(this);
        }

        public void ResetState()
        {
            StopPlayback();
        }

        private bool TryGetFrame(float time, out RecordedFrame frame)
        {
            frame = default;
            if (playbackFrames == null || playbackFrames.Count == 0)
                return false;
            if (time <= playbackFrames[0].time)
            {
                frame = playbackFrames[0];
                return true;
            }
            if (time >= playbackFrames[playbackFrames.Count - 1].time)
            {
                frame = playbackFrames[playbackFrames.Count - 1];
                return true;
            }

            for (int i = 1; i < playbackFrames.Count; i++)
            {
                RecordedFrame next = playbackFrames[i];
                if (next.time < time)
                    continue;

                RecordedFrame previous = playbackFrames[i - 1];
                float t = Mathf.InverseLerp(previous.time, next.time, time);
                frame = new RecordedFrame
                {
                    time = time,
                    position = Vector3.Lerp(previous.position, next.position, t),
                    rotation = Quaternion.Slerp(previous.rotation, next.rotation, t),
                    motion = TianMotionFrame.Interpolate(previous.motion, next.motion, t)
                };
                return true;
            }

            return false;
        }

        private void ApplyFrame(RecordedFrame frame)
        {
            CurrentMotion = frame.motion;
            if (body != null)
            {
                body.MovePosition(frame.position);
                body.MoveRotation(frame.rotation);
            }
            else
            {
                transform.SetPositionAndRotation(frame.position, frame.rotation);
            }
        }

        private void BuildJumpIntervals()
        {
            jumpIntervals.Clear();
            float takeoff = -1f;
            for (int i = 1; i < playbackFrames.Count; i++)
            {
                RecordedFrame previous = playbackFrames[i - 1];
                RecordedFrame current = playbackFrames[i];
                if (previous.motion.jumpSequence != current.motion.jumpSequence)
                    takeoff = previous.time;
                if (takeoff < 0f || !current.motion.grounded || current.time - takeoff < .08f)
                    continue;
                jumpIntervals.Add(new Vector2(takeoff, current.time));
                takeoff = -1f;
            }
        }

        internal void GetJumpPose(out float sourceTime, out float weight)
        {
            sourceTime = weight = 0f;
            float previousEnd = 0f;
            for (int i = 0; i < jumpIntervals.Count; i++)
            {
                Vector2 jump = jumpIntervals[i];
                float start = Mathf.Max(jump.x - .17f, previousEnd);
                float end = jump.y + .46f;
                if (i + 1 < jumpIntervals.Count)
                    end = Mathf.Min(end, Mathf.Lerp(jump.y, jumpIntervals[i + 1].x, .65f));
                previousEnd = end;
                if (playbackElapsed < start)
                    return;
                if (playbackElapsed >= end)
                    continue;

                if (playbackElapsed < jump.x)
                {
                    float progress = Mathf.InverseLerp(start, jump.x, playbackElapsed);
                    sourceTime = Mathf.Lerp(.66f, .94f, progress);
                    weight = Mathf.SmoothStep(0f, 1f, progress);
                }
                else if (playbackElapsed < jump.y)
                {
                    sourceTime = Mathf.Lerp(.94f, 1.49f, Mathf.InverseLerp(jump.x, jump.y, playbackElapsed));
                    weight = 1f;
                }
                else
                {
                    float progress = Mathf.InverseLerp(jump.y, end, playbackElapsed);
                    sourceTime = Mathf.Lerp(1.49f, 2.17f, progress);
                    weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1f, progress));
                }
                return;
            }
        }

        private static void SetLayerRecursively(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            foreach (Transform child in target)
                SetLayerRecursively(child, layer);
        }

        private void SetVisible(bool visible)
        {
            foreach (var blob in blobShadows) if (blob) blob.enabled = visible;
            if (renderers != null)
            {
                foreach (Renderer renderer in renderers)
                {
                    if (renderer != null)
                        renderer.enabled = visible;
                }
            }

            if (colliders == null)
                return;

            foreach (Collider collider in colliders)
            {
                if (collider == null)
                    continue;
                collider.isTrigger = false;
                collider.enabled = visible;
            }
        }
    }
}
