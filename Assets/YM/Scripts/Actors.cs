// 本文件：可控的“现在”（第一人称角色）与不可控的“昨天”（残影）。
// 关键设计：
// - 角色用 CharacterController，避免刚体在窄走廊和移动门之间抖动。
// - 残影只是回放姿态的演员：无碰撞伤害、不挡人，但它的触发器仍会被回声板读到。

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

    /// <summary>残影：按录像的“共同时间”取位；播完留在最后一帧，不消失、不循环。</summary>
    public class GhostActor : MonoBehaviour
    {
        public Light Glow;
        public Renderer[] Visuals;
        public Collider BodyCollider;
        public TextMesh Tag;

        public bool Present { get; private set; }

        public void SetPresent(bool present)
        {
            Present = present;
            if (Visuals != null)
            {
                for (int i = 0; i < Visuals.Length; i++)
                    if (Visuals[i] != null) Visuals[i].enabled = present;
            }
            if (BodyCollider != null)
                BodyCollider.enabled = present;
            if (Glow != null)
                Glow.enabled = present;
            if (Tag != null)
                Tag.gameObject.SetActive(present);
        }

        public void Apply(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;
        }
    }

    /// <summary>脚下的小圆影：让人和影子落在哪个面上更清楚，不影响物理。</summary>
    public class GroundShadow : MonoBehaviour
    {
        public Transform Target;

        private void LateUpdate()
        {
            if (Target == null) return;
            RaycastHit hit;
            if (Physics.Raycast(Target.position + Vector3.up * 0.2f, Vector3.down, out hit, 20f, 1 << 0,
                    QueryTriggerInteraction.Ignore))
            {
                transform.position = new Vector3(Target.position.x, hit.point.y + 0.015f, Target.position.z);
                transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
            }
        }
    }
}
