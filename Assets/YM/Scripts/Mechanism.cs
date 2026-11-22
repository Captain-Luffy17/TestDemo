// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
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
}
