using UnityEngine;

namespace YesterdaysMe.Game
{
    public class InteractionIndicators : MonoBehaviour
    {
        public Light RecordingLamp;
        public Light PlaybackLamp;

        private void LateUpdate()
        {
            GameApp app = GameApp.Instance;
            if (app == null || !app.InLevel || app.Room == null || !transform.IsChildOf(app.Room.transform))
                return;
            RecState state = app.Recording.State;
            RecordingLamp.enabled = state == RecState.Recording;
            PlaybackLamp.enabled = state == RecState.Attempt || app.Recording.HasTrack;
        }
    }
}
