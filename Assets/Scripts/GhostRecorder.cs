using UnityEngine;

namespace YesterdaysMe
{
    public class GhostRecorder : MonoBehaviour
    {
        [SerializeField] private PlaybackManager manager;

        private void Update()
        {
            if (manager == null)
                manager = PlaybackManager.Instance;
            if (manager != null && manager.State == PlaybackState.Recording)
                manager.RecordCurrentFrame();
        }
    }
}
