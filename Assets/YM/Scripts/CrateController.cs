// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
        public class CrateController : MonoBehaviour
        {
            public float MinX;
            public float MaxX;
            public float Speed = 2.2f;
            public Rigidbody Body;
            public Vector3 StartPosition;
            public Transform[] Wheels;
            public bool GuidedPush;
            public bool Seated => Mathf.Abs(transform.position.x - MaxX) < 0.005f;
            private float _guidedProgress;
            private bool _rolling;
            private Quaternion[] _restWheels;

            private float _push;

            public void NotifyPush(Vector3 direction, Vector3 playerPosition)
            {
                if (GuidedPush || Mathf.Abs(direction.x) < 0.3f)
                    return;
                float sign = Mathf.Sign(direction.x);
                // 只有站在箱子背后向箱子方向走才推得动，避免隔着箱子“吸”它。
                if ((sign > 0f && playerPosition.x > transform.position.x) ||
                    (sign < 0f && playerPosition.x < transform.position.x))
                    return;
                _push = sign;
            }

            public bool NearHandle(Vector3 position)
            {
                Vector3 handle = transform.position - Vector3.right * 0.72f;
                return Mathf.Abs(position.y - StartPosition.y) < 1.1f &&
                    position.x < transform.position.x &&
                    Vector2.Distance(new Vector2(position.x, position.z), new Vector2(handle.x, handle.z)) < 1.3f;
            }

            public bool BeginGuidedPush(Vector3 actor, out string reason)
            {
                if (_rolling || Mathf.Abs(transform.position.x - StartPosition.x) > 0.01f)
                {
                    reason = "唯一的箱 07 已经离开起点";
                    return false;
                }

                if (!NearHandle(actor))
                {
                    reason = "当时的位置够不到箱 07 的把手";
                    return false;
                }

                _guidedProgress = 0f;
                _rolling = true;
                reason = "箱 07 沿轨道移向重量秤 W";
                return true;
            }

            private void Update()
            {
                if (Time.timeScale <= 0f)
                    return;
                if (_rolling)
                {
                    _guidedProgress = Mathf.MoveTowards(_guidedProgress, 1f, Time.deltaTime / 1.8f);
                    MoveTo(Mathf.Lerp(StartPosition.x, MaxX, Mathf.SmoothStep(0f, 1f, _guidedProgress)));
                    _rolling = _guidedProgress < 1f;
                }
                else if (Mathf.Abs(_push) >= 0.01f)
                {
                    MoveTo(Mathf.Clamp(transform.position.x + _push * Speed * Time.deltaTime, MinX, MaxX));
                    _push = Mathf.MoveTowards(_push, 0f, Time.deltaTime * 5f);
                }
            }

            private void MoveTo(float x)
            {
                Vector3 position = transform.position;
                position.x = x;
                transform.position = position;
                if (Body != null)
                    Body.position = position;
                RollWheels();
            }

            private void RollWheels()
            {
                if (Wheels == null || Wheels.Length == 0)
                    return;
                if (_restWheels == null)
                {
                    _restWheels = new Quaternion[Wheels.Length];
                    for (int i = 0; i < Wheels.Length; i++)
                        _restWheels[i] = Wheels[i].rotation;
                }
                float angle = -(transform.position.x - StartPosition.x) / 0.15f * Mathf.Rad2Deg;
                for (int i = 0; i < Wheels.Length; i++)
                    Wheels[i].rotation = Quaternion.AngleAxis(angle, Vector3.forward) * _restWheels[i];
            }

            public void ResetState()
            {
                transform.position = StartPosition;
                if (Body != null)
                    Body.position = StartPosition;
                _push = 0f;
                _rolling = false;
                _guidedProgress = 0f;
                RollWheels();
            }
        }
}
