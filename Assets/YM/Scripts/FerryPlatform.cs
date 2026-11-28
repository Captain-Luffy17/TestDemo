using UnityEngine;

namespace YesterdaysMe.Game
{
    public class FerryPlatform : MonoBehaviour
    {
        public Transform Carrier;
        public BoxCollider Deck;
        public EchoPlate Launch;
        public Light Signal;
        public Transform Semaphore;
        public Transform BrakeLeft;
        public Transform BrakeRight;
        public Vector3 Travel;
        private Vector3 _home;
        private float _progress;
        private bool _departed;
        private bool _configured;
        private Quaternion _flagRest;
        private Vector3 _brakeLeftRest;
        private Vector3 _brakeRightRest;
        private float _release;

        public bool Arrived => _progress >= 1f;

        private void Configure()
        {
            if (_configured)
                return;
            _home = Carrier.position;
            _flagRest = Semaphore.rotation;
            _brakeLeftRest = BrakeLeft.position;
            _brakeRightRest = BrakeRight.position;
            _configured = true;
        }

        public Vector3 Advance(PlayerActor player, float deltaTime)
        {
            Configure();
            if (Arrived || deltaTime <= 0f)
                return Vector3.zero;
            _release = Mathf.MoveTowards(_release, Launch.WasPressed ? 1f : 0f, deltaTime * 5f);
            ApplySignal();
            bool aboard = IsAboard(player.transform.position);
            if (!_departed)
            {
                if (_release < 1f || !aboard)
                    return Vector3.zero;
                _departed = true;

            }

            Vector3 previous = Carrier.position;
            _progress = Mathf.MoveTowards(_progress, 1f, deltaTime / 4f);
            Carrier.position = _home + Travel * Mathf.SmoothStep(0f, 1f, _progress);
            Physics.SyncTransforms();
            return aboard ? Carrier.position - previous : Vector3.zero;
        }

        private void ApplySignal()
        {
            Semaphore.rotation = Quaternion.AngleAxis(-75f * _release, Vector3.right) * _flagRest;
            BrakeLeft.position = _brakeLeftRest + Vector3.right * (0.10f * _release);
            BrakeRight.position = _brakeRightRest - Vector3.right * (0.10f * _release);
            Signal.color = Launch.WasPressed ? new Color(0.88f, 0.96f, 1f) : new Color(1f, 0.67f, 0.25f);
        }

        private bool IsAboard(Vector3 feet)
        {
            Bounds bounds = Deck.bounds;
            return feet.x >= bounds.min.x && feet.x <= bounds.max.x &&
                feet.z >= bounds.min.z && feet.z <= bounds.max.z &&
                Mathf.Abs(feet.y - bounds.max.y) < 0.13f;
        }

        public void ResetState()
        {
            Configure();
            _progress = 0f;
            _departed = false;
            Carrier.position = _home;
            _release = 0f;
            ApplySignal();
        }
    }
}
