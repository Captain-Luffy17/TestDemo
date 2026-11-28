// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
    [RequireComponent(typeof(CharacterController))]
        public class PlayerActor : MonoBehaviour
        {
            public Camera Camera;
            public float MoveSpeed = 4.6f;
            public float JumpSpeed = 6.2f;
            public float Gravity = -24f;
            public float MouseSensitivity = 2.0f;
            public float EyeHeight = 1.58f;

            private CharacterController _cc;
            private float _yaw;
            private float _pitch;
            private float _verticalVelocity;
            private bool _inputEnabled;
            private float _bobPhase;
            private float _bobAmount;

            public bool InputEnabled => _inputEnabled;
            public float PlanarSpeed { get; private set; }

            private void Awake()
            {
                _cc = GetComponent<CharacterController>();
                _cc.height = 1.8f;
                _cc.radius = 0.34f;
                _cc.center = new Vector3(0f, 0.9f, 0f);
                _cc.slopeLimit = 46f;
                _cc.stepOffset = 0.32f;
                _cc.skinWidth = 0.03f;
            }

            public void SetInputEnabled(bool value)
            {
                _inputEnabled = value;
                if (!value)
                    _verticalVelocity = 0f;
            }

            public void Teleport(Vector3 feetPosition, float yawDegrees)
            {
                _cc.enabled = false;
                transform.position = feetPosition;
                _cc.enabled = true;
                _yaw = yawDegrees;
                _pitch = 0f;
                _verticalVelocity = -1f;
                _bobPhase = 0f;
                _bobAmount = 0f;
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                ApplyCamera();
            }

            private void Update()
            {
                if (_inputEnabled && Cursor.lockState == CursorLockMode.Locked)
                {
                    float mouseX = Input.GetAxisRaw("Mouse X") * MouseSensitivity;
                    float mouseY = Input.GetAxisRaw("Mouse Y") * MouseSensitivity;
                    _yaw += mouseX;
                    _pitch = Mathf.Clamp(_pitch - mouseY, -85f, 85f);
                }

                float dt = Time.deltaTime;
                FerryPlatform ferry = GameApp.Instance != null && GameApp.Instance.Room != null
                    ? GameApp.Instance.Room.Ferry : null;
                if (ferry != null && dt > 0f)
                {
                    Vector3 transport = ferry.Advance(this, dt);
                    if (transport.sqrMagnitude > 0f)
                        _cc.Move(transport);
                }
                bool moving = false;
                if (_inputEnabled && dt > 0f)
                {
                    Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                    Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
                    Vector3 direction = yawRotation * new Vector3(input.x, 0f, input.y);
                    if (direction.sqrMagnitude > 1f)
                        direction.Normalize();

                    bool grounded = _cc.isGrounded;
                    if (grounded && _verticalVelocity < 0f)
                        _verticalVelocity = -1.5f;

                    if (grounded && Input.GetKeyDown(KeyCode.Space))
                        _verticalVelocity = JumpSpeed;

                    if (!grounded)
                        _verticalVelocity += Gravity * dt;

                    Vector3 motion = direction * MoveSpeed;
                    motion.y = _verticalVelocity;
                    _cc.Move(motion * dt);
                    moving = grounded && direction.sqrMagnitude > 0.01f;
                }
                else if (dt > 0f)
                {
                    // 即使输入被关闭，也保留重力，避免角色停在半空。
                    if (!_cc.isGrounded)
                        _verticalVelocity += Gravity * dt;
                    _cc.Move(new Vector3(0f, _verticalVelocity, 0f) * dt);
                }

                PlanarSpeed = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude;
                if (moving)
                    _bobPhase += dt * MoveSpeed * 1.7f;
                _bobAmount = Mathf.MoveTowards(_bobAmount, moving ? 0.028f : 0f, dt * 0.2f);

                ApplyCamera();
            }

            private void OnControllerColliderHit(ControllerColliderHit hit)
            {
                CrateController crate = hit.collider.GetComponentInParent<CrateController>();
                if (crate != null)
                    crate.NotifyPush(hit.moveDirection, transform.position);
            }

            private void ApplyCamera()
            {
                if (Camera == null)
                    return;
                Vector3 bob = new Vector3(0f, Mathf.Sin(_bobPhase) * _bobAmount, 0f);
                Camera.transform.position = transform.position + Vector3.up * EyeHeight + bob;
                Camera.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            /// <summary>自动化测试专用：直接以角色控制器速度走一步，仍受墙体、门和桥的碰撞约束。</summary>
            public void TestMove(Vector3 direction, float deltaTime)
            {
                if (direction.sqrMagnitude > 1f)
                    direction.Normalize();
                _verticalVelocity = _cc.isGrounded ? -1.5f : _verticalVelocity + Gravity * deltaTime;
                _cc.Move(new Vector3(direction.x * MoveSpeed, _verticalVelocity, direction.z * MoveSpeed) * deltaTime);
            }

            /// <summary>保存录像只有在“静止地面”上才成立：桥面、门、移动平台都不行。</summary>
            public bool StandingOnStaticGround()
            {
                if (!_cc.isGrounded)
                    return false;
                RaycastHit hit;
                if (!Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, out hit, 1.2f, 1 << 0,
                        QueryTriggerInteraction.Ignore))
                    return false;
                return hit.collider.GetComponentInParent<StaticFloor>() != null;
            }
        }
}
