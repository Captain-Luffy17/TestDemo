using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    public class GhostPlayback : MonoBehaviour
    {
        [SerializeField] private PlaybackManager manager;
        [SerializeField] private int ghostLayer = 11;

        private List<RecordedFrame> playbackFrames;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Renderer[] renderers;
        private Collider[] colliders;

        public bool IsPlaybackActive => playbackFrames != null && isActiveAndEnabled;

        private void Awake()
        {
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            gameObject.layer = ghostLayer;
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            SetVisible(false);
        }

        private void LateUpdate()
        {
            if (manager == null)
                manager = PlaybackManager.Instance;
            if (manager == null || playbackFrames == null || !manager.IsPlaying)
                return;

            if (manager.Elapsed > playbackFrames[playbackFrames.Count - 1].time + 0.01f)
            {
                StopPlayback();
                return;
            }

            if (!manager.TryGetFrame(manager.Elapsed, out RecordedFrame frame))
                return;
            transform.position = frame.position;
            transform.rotation = frame.rotation;
        }

        public void BeginPlayback(List<RecordedFrame> frames)
        {
            playbackFrames = frames;
            SetVisible(true);
            enabled = true;
        }

        public void StopPlayback()
        {
            playbackFrames = null;
            transform.position = initialPosition;
            transform.rotation = initialRotation;
            SetVisible(false);
        }

        public void ResetState()
        {
            StopPlayback();
        }

        private void SetVisible(bool visible)
        {
            if (renderers != null)
            {
                foreach (Renderer renderer in renderers)
                    renderer.enabled = visible;
            }

            if (colliders != null)
            {
                foreach (Collider collider in colliders)
                    collider.enabled = visible;
            }
        }
    }
}
