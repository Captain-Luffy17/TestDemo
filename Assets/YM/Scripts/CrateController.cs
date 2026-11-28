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
            private Quaternion[] _restWheels;

            private float _push;

            public void NotifyPush(Vector3 direction, Vector3 playerPosition)
            {
                if (Mathf.Abs(direction.x) < 0.3f)
                    return;
                float sign = Mathf.Sign(direction.x);
                // 只有站在箱子背后向箱子方向走才推得动，避免隔着箱子“吸”它。
                if ((sign > 0f && playerPosition.x > transform.position.x) ||
                    (sign < 0f && playerPosition.x < transform.position.x))
                    return;
                _push = sign;
            }

            private void Update()
            {
                if (Time.timeScale <= 0f || Mathf.Abs(_push) < 0.01f)
                    return;
                Vector3 position = transform.position;
                position.x = Mathf.Clamp(position.x + _push * Speed * Time.deltaTime, MinX, MaxX);
                transform.position = position;
                RollWheels();
                if (Body != null)
                    Body.position = position;
                _push = Mathf.MoveTowards(_push, 0f, Time.deltaTime * 5f);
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
                RollWheels();
            }
        }
}
