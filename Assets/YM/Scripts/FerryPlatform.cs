using UnityEngine;

namespace YesterdaysMe.Game
{
    public class FerryPlatform : MonoBehaviour
    {
        public Transform Carrier;
        public BoxCollider Deck;
        public EchoPlate Launch;
        public EchoPlate Power;
        public EchoPlate Brake;
        public bool Scheduled;
        public float CrossingTime = 4f;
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
        public bool Departed => _departed;
        public bool Missed { get; private set; }
        public bool ArrivedWithPassenger { get; private set; }
        private bool Powered => Power == null || Power.WasPressed;
        private bool BrakeReleased => Brake == null || Brake.Released;
        private bool Called => Scheduled ? Launch.Pressed : Launch.WasPressed;

        private void Configure()
        {
            if (_configured)
                return;
            _home = Carrier.position;
            _flagRest = Semaphore.rotation;
            if (BrakeLeft != null && BrakeRight != null)
            {
                _brakeLeftRest = BrakeLeft.position;
                _brakeRightRest = BrakeRight.position;
            }
            _configured = true;
        }

        public Vector3 Advance(PlayerActor player, float deltaTime)
        {
            Configure();
            if (Arrived || deltaTime <= 0f)
                return Vector3.zero;
            bool released = Scheduled ? BrakeReleased : Called;
            _release = Mathf.MoveTowards(_release, released || _departed ? 1f : 0f, deltaTime * 5f);
            ApplySignal();
            bool aboard = IsAboard(player.transform.position);
            if (!_departed)
            {
                bool attempt = !Scheduled || GameApp.Instance.Recording.State == RecState.Attempt;
                if (!attempt || !Powered || !Called || !released || (!Scheduled && (_release < 1f || !aboard)))
                    return Vector3.zero;

                _departed = true;
                Missed = !aboard;
                if (Missed)
                    GameApp.Instance.Toast("渡车已发出 · 按 T 保留录像重试");
            }

            Vector3 previous = Carrier.position;
            _progress = Mathf.MoveTowards(_progress, 1f, deltaTime / CrossingTime);
            Carrier.position = _home + Travel * Mathf.SmoothStep(0f, 1f, _progress);
            Physics.SyncTransforms();
            if (Arrived)
                ArrivedWithPassenger = aboard && !Missed;
            return aboard ? Carrier.position - previous : Vector3.zero;
        }

        public string Status()
        {
            if (Missed) return "已错过 · T 重试";
            if (Arrived) return "已到岸";
            if (_departed) return "渡车运行中";
            if (!Powered) return "等待 A 供电";
            if (!BrakeReleased) return "等待 B 松闸";
            return Called ? "准行 · 请登车" : "等待 C 呼车";
        }

        private void ApplySignal()
        {
            Semaphore.rotation = Quaternion.AngleAxis(Called || _departed ? -75f : 0f, Vector3.right) * _flagRest;
            if (BrakeLeft != null && BrakeRight != null)
            {
                BrakeLeft.position = _brakeLeftRest + Vector3.right * (0.10f * _release);
                BrakeRight.position = _brakeRightRest - Vector3.right * (0.10f * _release);
            }
            Signal.color = Called || _departed ? new Color(0.88f, 0.96f, 1f) : new Color(1f, 0.67f, 0.25f);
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
            Missed = false;
            ArrivedWithPassenger = false;
            Carrier.position = _home;
            _release = 0f;
            ApplySignal();
        }
    }
}
