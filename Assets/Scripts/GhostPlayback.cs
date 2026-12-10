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

        public void BeginPlayback(List<RecordedFrame> frames)
        {
            if (frames == null || frames.Count == 0)
                return;

            LastFinishedAt = float.NegativeInfinity;
            playbackFrames = new List<RecordedFrame>(frames);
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
            // StopPlayback resets the root pose. Read the pose before the synchronous stop.
            var position = transform.position;
            var rotation = transform.rotation;
            StopPlayback();
            Erased?.Invoke(this);
            GhostLightAsh.DieByLight(transform, position, rotation, hitWorldPos, renderers);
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
                    rotation = Quaternion.Slerp(previous.rotation, next.rotation, t)
                };
                return true;
            }

            return false;
        }

        private void ApplyFrame(RecordedFrame frame)
        {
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
