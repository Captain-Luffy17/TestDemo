// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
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
            public Transform Tread;
            public Transform Dial;
            public float RequiredCrateCenterTolerance;
            private Vector3 _treadRest;
            private Quaternion _dialRest;
            private float _depression;
            private bool _poseStored;
            public bool CrateOnly;   // 重量板：只接受可推箱，不接受人和影子

            public bool Pressed { get; private set; }
            public bool WasPressed { get; private set; }
            public bool Released => WasPressed && !Pressed;

            private int _mask;

            private void Awake()
            {
                // 用全部图层查询，再按类型区分：普通回声板只认人与影子，重量板只认货物箱。
                _mask = ~0;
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
                    if (CrateOnly)
                    {
                        CrateController crate = hit.GetComponentInParent<CrateController>();
                        if (crate != null && (!crate.GuidedPush || crate.Seated) && (RequiredCrateCenterTolerance <= 0f ||
                            Mathf.Abs(crate.transform.position.x - SurfaceCenter.x) <= RequiredCrateCenterTolerance))
                        {
                            pressed = true;
                            break;
                        }
                    }
                    else if (hit.GetComponentInParent<PlayerActor>() != null)
                    {
                        pressed = true;
                        break;
                    }
                    else
                    {
                        GhostActor ghost = hit.GetComponentInParent<GhostActor>();
                        if (ghost != null && ghost.Present)
                        {
                            pressed = true;
                            break;
                        }
                    }
                }

                Pressed = pressed;
                _depression = Mathf.MoveTowards(_depression, pressed ? 1f : 0f, Time.deltaTime * 9f);
                UpdatePose();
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

            private void UpdatePose()
            {
                if (Tread == null)
                    return;
                if (!_poseStored)
                {
                    _treadRest = Tread.position;
                    if (Dial != null)
                        _dialRest = Dial.rotation;
                    _poseStored = true;
                }
                Tread.position = _treadRest + Vector3.down * (_depression * 0.045f);
                if (Dial != null)
                    Dial.rotation = Quaternion.AngleAxis(-110f * _depression, Vector3.forward) * _dialRest;
            }

            public void ResetState()
            {
                Pressed = false;
                _depression = 0f;
                UpdatePose();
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
}
