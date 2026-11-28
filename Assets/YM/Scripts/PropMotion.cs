using UnityEngine;

namespace YesterdaysMe.Game
{
    // Transitions are driven by the room clock and pause with recording and playback.
    internal struct PropMotion
    {
        private Pose _start;
        private float _elapsed;
        private float _duration;
        private float _lift;

        public bool Moving => _elapsed < _duration;

        public void Begin(Transform model, float duration, float lift = 0f)
        {
            _start = new Pose(model.position, model.rotation);
            _elapsed = 0f;
            _duration = duration;
            _lift = lift;
        }

        public void Apply(Transform model, Pose target)
        {
            if (!Moving)
            {
                InteractionArt.SetPose(model, target);
                return;
            }

            _elapsed = Mathf.Min(_duration, _elapsed + Time.deltaTime);
            float progress = _elapsed / _duration;
            float amount = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 position = Vector3.Lerp(_start.position, target.position, amount);
            float arc = Mathf.Sin(progress * Mathf.PI);
            position.y += arc * arc * _lift;
            model.SetPositionAndRotation(position, Quaternion.Slerp(_start.rotation, target.rotation, amount));
        }
    }
}
