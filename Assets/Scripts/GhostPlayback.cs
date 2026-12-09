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

        public float Elapsed => playbackElapsed;
        public bool IsPlaybackActive => playbackFrames != null && isActiveAndEnabled;

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            SetLayerRecursively(transform, ghostLayer);
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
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
            if (playbackFrames == null || playbackFrames.Count == 0)
                return;

            float duration = playbackFrames[playbackFrames.Count - 1].time;
            playbackElapsed += Time.fixedDeltaTime;
            if (playbackElapsed >= duration)
            {
                StopPlayback();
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
        }

        public void StopPlayback()
        {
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

        public void EraseByLight()
        {
            StopPlayback();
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
