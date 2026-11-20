// 机关三件套：回声板 / 可动件（桥、门） / 出口。
// 规则来自提案“物件合同”：
// - 回声板接受“人”或“正在回放的影子”持续占板；影子播完留在最后位置，仍算占板。
// - 门与桥只读实时条件，不复现录像里的开门瞬间；条件一撤就收回。
// - 出口只接受本人，影子不能结算。

using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>回声板：每帧用重叠盒检测身上是否站着本人或影子，并记住“是否曾经被压下”。</summary>
    public class EchoPlate : MonoBehaviour
    {
        public string Id;
        public string Label;
        public Vector3 SurfaceCenter;
        public Vector3 HalfExtents;
        public MeshRenderer TopRenderer;
        public Material OnMaterial;
        public Material OffMaterial;
        public Light Lamp;

        public bool Pressed { get; private set; }
        public bool WasPressed { get; private set; }
        public bool Released => WasPressed && !Pressed;

        private int _mask;

        private void Awake()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int ghostLayer = LayerMask.NameToLayer("Ghost");
            _mask = (1 << Mathf.Max(0, playerLayer)) | (1 << Mathf.Max(0, ghostLayer));
        }

        public void Tick(float now)
        {
            Vector3 center = SurfaceCenter + Vector3.up * 0.55f;
            Collider[] hits = Physics.OverlapBox(center, HalfExtents, Quaternion.identity, _mask, QueryTriggerInteraction.Collide);
            bool pressed = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hit = hits[i];
                if (hit == null) continue;
                if (hit.GetComponentInParent<PlayerActor>() != null)
                {
                    pressed = true;
                    break;
                }
                GhostActor ghost = hit.GetComponentInParent<GhostActor>();
                if (ghost != null && ghost.Present)
                {
                    pressed = true;
                    break;
                }
            }

            Pressed = pressed;
            if (pressed)
                WasPressed = true;

            if (TopRenderer != null)
                TopRenderer.sharedMaterial = pressed ? OnMaterial : OffMaterial;
            if (Lamp != null)
            {
                Lamp.color = pressed ? new Color(0.35f, 1f, 0.9f) : new Color(0.25f, 0.45f, 0.48f);
                Lamp.intensity = pressed ? 1.6f : 0.55f;
            }
        }

        public void ResetState()
        {
            Pressed = false;
            WasPressed = false;
            if (TopRenderer != null)
                TopRenderer.sharedMaterial = OffMaterial;
            if (Lamp != null)
            {
                Lamp.color = new Color(0.25f, 0.45f, 0.48f);
                Lamp.intensity = 0.55f;
            }
        }
    }

    /// <summary>门 / 桥：一个可动方块，按所属回声板的实时条件在关与开之间滑动。</summary>
    public class Mechanism : MonoBehaviour
    {
        public string Id;
        public string Label;
        public string PlateId;
        public PlateMode Mode;
        public float ReleaseGrace;
        public Vector3 OpenOffset;
        public Material ClosedMaterial;
        public Material OpenMaterial;
        public MeshRenderer BodyRenderer;
        public MeshRenderer StripRenderer;
        public Rigidbody BodyRigidbody;
        public Light Lamp;
        public Color LampOffColor;
        public Color LampOnColor;
        public MeshRenderer IndicatorRenderer;
        public Material IndicatorClosed;
        public Material IndicatorOpen;
        public float Speed = 3.2f;

        public bool IsOpen { get; private set; }

        private Vector3 _closedPosition;
        private bool _latched;
        private float _lastPressedAt = -999f;
        private Material _lastMaterial;

        private void Awake()
        {
            _closedPosition = transform.position;
        }

        public void Tick(bool pressed, bool wasPressed, float now)
        {
            if (pressed)
                _lastPressedAt = now;

            bool open;
            if (Mode == PlateMode.Pressed)
            {
                // 门一：压住就开；离板后留一小段过门宽限，避免夹人。
                open = pressed || now - _lastPressedAt <= ReleaseGrace;
            }
            else
            {
                // 门二：必须“压过再松开”，一旦成立就锁存，直到整间房复位。
                if (wasPressed && !pressed)
                    _latched = true;
                open = _latched;
            }

            IsOpen = open;
            if (BodyRenderer != null && _lastMaterial != (open ? OpenMaterial : ClosedMaterial))
            {
                _lastMaterial = open ? OpenMaterial : ClosedMaterial;
                BodyRenderer.sharedMaterial = _lastMaterial;
                if (StripRenderer != null)
                    StripRenderer.sharedMaterial = _lastMaterial;
            }
            if (Lamp != null)
            {
                Lamp.color = open ? LampOnColor : LampOffColor;
                Lamp.intensity = open ? 1.4f : 0.65f;
            }
            if (IndicatorRenderer != null)
                IndicatorRenderer.sharedMaterial = open ? IndicatorOpen : IndicatorClosed;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
                return;
            // 直接移动 transform：运动学刚体的 MovePosition 会等到物理步才生效，
            // 在灰盒里容易出现“状态已开、门还没升起来”的视觉错位。
            Vector3 target = _closedPosition + (IsOpen ? OpenOffset : Vector3.zero);
            transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
        }

        public void ResetState()
        {
            IsOpen = false;
            _latched = false;
            _lastPressedAt = -999f;
            transform.position = _closedPosition;
            if (BodyRigidbody != null)
                BodyRigidbody.position = _closedPosition;
            if (BodyRenderer != null)
            {
                _lastMaterial = ClosedMaterial;
                BodyRenderer.sharedMaterial = ClosedMaterial;
                if (StripRenderer != null)
                    StripRenderer.sharedMaterial = ClosedMaterial;
            }
            if (Lamp != null)
            {
                Lamp.color = LampOffColor;
                Lamp.intensity = 0.65f;
            }
            if (IndicatorRenderer != null)
                IndicatorRenderer.sharedMaterial = IndicatorClosed;
        }
    }

    /// <summary>出口：只检测本人。影子站在里面不算数。</summary>
    public class ExitZone : MonoBehaviour
    {
        public Vector3 HalfExtents;
        private bool _triggered;

        public void ResetState()
        {
            _triggered = false;
        }

        private void Update()
        {
            if (_triggered || Time.timeScale <= 0f)
                return;

            int playerLayer = LayerMask.NameToLayer("Player");
            Collider[] hits = Physics.OverlapBox(transform.position, HalfExtents, Quaternion.identity,
                1 << Mathf.Max(0, playerLayer), QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].GetComponentInParent<PlayerActor>() != null)
                {
                    _triggered = true;
                    if (GameApp.Instance != null)
                        GameApp.Instance.NotifyExitReached();
                    return;
                }
            }
        }
    }
}
