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
            public bool HoldClearAtThreshold;
            public bool CheckReplayPassage;
            public Bounds ClosedBounds => _threshold;
            public Transform[] BridgeLeaves;
            public Vector3[] LeafStart;
            public Vector3[] LeafEnd;

            public bool IsOpen { get; private set; }

            private Vector3 _closedPosition;
            private bool _latched;
            private float _lastPressedAt = -999f;
            private Material _lastMaterial;
            private Bounds _threshold;
            private float _bridgeProgress;
            private BoxCollider _bodyCollider;

            private void Awake()
            {
                _closedPosition = transform.position;
                _bodyCollider = GetComponent<BoxCollider>();
                _threshold = _bodyCollider.bounds;
                _threshold.Expand(new Vector3(0.42f, 0f, 0f));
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
                if (BridgeLeaves != null && BridgeLeaves.Length > 0)
                {
                    _bridgeProgress = Mathf.MoveTowards(_bridgeProgress, IsOpen ? 1f : 0f,
                        Speed / OpenOffset.magnitude * Time.deltaTime);
                    PositionBridgeLeaves();
                    return;
                }

                Vector3 target = _closedPosition + (IsOpen ? OpenOffset : Vector3.zero);
                PlayerActor player = GameApp.Instance != null ? GameApp.Instance.Player : null;
                if (!IsOpen && HoldClearAtThreshold && player != null)
                {
                    Bounds actor = player.GetComponent<CharacterController>().bounds;
                    // Continue closing above the player, then wait for the doorway to clear.
                    if (_threshold.Intersects(actor) && _bodyCollider.bounds.min.y >= actor.max.y - 0.08f)
                        target.y = Mathf.Min(transform.position.y, _closedPosition.y + actor.max.y - _threshold.min.y + 0.08f);
                }
                transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
            }

            public bool BlocksStep(Vector3 from, Vector3 to)
            {
                Vector3 delta = to - from;
                if (!CheckReplayPassage || delta.sqrMagnitude < 0.0000001f)
                    return false;
                Bounds leaf = _bodyCollider.bounds;
                leaf.Expand(new Vector3(0.18f, 1.58f, 0.18f));
                Vector3 chest = from + Vector3.up * 0.9f;
                if (leaf.Contains(chest))
                    return to.x != from.x && Mathf.Abs(to.x - leaf.center.x) < Mathf.Abs(from.x - leaf.center.x);
                return leaf.IntersectRay(new Ray(chest, delta.normalized), out float distance) && distance < delta.magnitude;
            }

            private void PositionBridgeLeaves()
            {
                float travel = Mathf.SmoothStep(0f, 1f, _bridgeProgress);
                for (int i = 0; i < BridgeLeaves.Length; i++)
                    BridgeLeaves[i].position = Vector3.Lerp(LeafStart[i], LeafEnd[i], travel);
            }

            public void ResetState()
            {
                IsOpen = false;
                _latched = false;
                _bridgeProgress = 0f;
                if (BridgeLeaves != null && BridgeLeaves.Length > 0)
                    PositionBridgeLeaves();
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
