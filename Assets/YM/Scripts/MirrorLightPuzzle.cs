using UnityEngine;

namespace YesterdaysMe.Game
{
    public enum MirrorAction
    {
        Take,
        Insert,
        Turn
    }

    public struct MirrorCommand
    {
        public readonly MirrorAction Action;
        public readonly string ObjectId;
        public readonly string TargetId;

        public MirrorCommand(MirrorAction action, string objectId, string targetId)
        {
            Action = action;
            ObjectId = objectId;
            TargetId = targetId;
        }
    }

    // Holds one physical mirror and one physical lamp. The receiver reads the current ray path.
    public class MirrorLightPuzzle : MonoBehaviour
    {
        public const string MirrorId = "MIR-01";
        public const string RackId = "M";
        public const string LampId = "LAMP-01";
        public const string SocketId = "L";
        private const float Reach = 1.6f;
        private const float RayLength = 24f;
        private const float SurfaceOffset = 0.015f;
        private const int SolidLayers = (1 << 0) | (1 << 11); // Default and Cutaway walls.

        public BoxCollider Mirror;
        public Transform MirrorModel;
        public Transform MirrorTongue;
        public Transform MirrorHome;
        public Transform Yoke;
        public Transform Rack;
        public Transform Lamp;
        public Transform LampHome;
        public Transform Socket;
        public Transform LampGrip;
        public Transform LampDock;
        public Transform BeamOrigin;
        public Transform LeftLatch;
        public Transform RightLatch;
        public Renderer LampLens;
        public Material LampLensOff;
        public Material LampLensOn;
        public Collider Receiver;
        public Renderer ReceiverFace;
        public Material ReceiverOff;
        public Material ReceiverOn;
        public Light ReceiverGlow;
        public Transform IncidentBeam;
        public Transform ReflectedBeam;
        public Mechanism Gate;
        public Light ImpactLight;

        private const float PickupTime = 0.18f;
        private const float SeatingTime = 0.30f;
        private const float LatchTime = 0.10f;
        private const float TurnTime = 0.24f;
        private PropMotion _mirrorMotion;
        private PropMotion _lampMotion;
        private Quaternion _rackRest;
        private Quaternion _leftRest;
        private Quaternion _rightRest;
        private float _turnAngle;
        private float _latch;
        private static readonly Vector3 MirrorGrip = new Vector3(0f, 0.44f, -0.037f);
        private bool _configured;
        private Transform _playerHandView;

        private enum MirrorLocation { Home, Player, Echo, Rack }
        private MirrorLocation _mirrorLocation;
        private Transform _mirrorCarrier;
        private Transform _lampCarrier;
        private bool _lampDocked;
        private bool _mirrorTurned;

        public bool ReceiverLit { get; private set; }
        public bool MirrorMounted => _mirrorLocation == MirrorLocation.Rack;
        public bool MountedByEcho { get; private set; }
        public bool LampDocked => _lampDocked && !_lampMotion.Moving && _latch >= 1f;
        public bool MirrorSeated => MirrorMounted && !_mirrorMotion.Moving;

        private void Configure()
        {
            if (_configured)
                return;

            _rackRest = Yoke.rotation;
            _leftRest = LeftLatch.rotation;
            _rightRest = RightLatch.rotation;
            _configured = true;
        }

        public bool IsNearStation(Vector3 position)
        {
            return WithinReach(position, MirrorHome.position) || WithinReach(position, Rack.position) ||
                WithinReach(position, LampHome.position) || WithinReach(position, Socket.position);
        }

        public void Use(Transform actor, bool recording, out MirrorCommand? command, out string message)
        {
            command = null;
            PlayerActor player = actor.GetComponent<PlayerActor>();
            if (player != null && player.Camera != null)
                _playerHandView = player.Camera.transform;
            if (WithinReach(actor.position, MirrorHome.position))
            {
                UseMirror(MirrorAction.Take, actor, out command, out message);
                return;
            }
            if (WithinReach(actor.position, Rack.position))
            {
                UseMirror(MirrorMounted ? MirrorAction.Turn : MirrorAction.Insert, actor, out command, out message);
                return;
            }

            if (WithinReach(actor.position, LampHome.position))
            {
                if (recording)
                    message = "留到正式尝试时再拿工作灯";
                else if (_lampCarrier != null || _lampDocked)
                    message = "工作灯已经取走";
                else if (_mirrorLocation == MirrorLocation.Player)
                    message = "手里拿着镜子，先去镜架 M 插镜";
                else
                {
                    _lampCarrier = actor;
                    _lampMotion.Begin(Lamp, PickupTime, 0.10f);
                    message = "已拿工作灯 · 到灯座 L 按 E 扣灯";
                }
                return;
            }
            if (WithinReach(actor.position, Socket.position))
            {
                if (_lampCarrier != actor)
                    message = _lampDocked ? "灯座 L 已接通" : "先从右路取工作灯";
                else
                {
                    _lampDocked = true;
                    _lampCarrier = null;
                    _lampMotion.Begin(Lamp, SeatingTime, 0.18f);
                    message = "工作灯正在入座";
                }
                return;
            }
            message = "靠近镜子、镜架、工作灯或灯座再按 E";
        }

        private void UseMirror(MirrorAction action, Transform actor, out MirrorCommand? command, out string message)
        {
            MirrorCommand candidate = new MirrorCommand(action, MirrorId, action == MirrorAction.Take ? MirrorId : RackId);
            command = null;
            if (TryApply(candidate, actor, false, out message))
                command = candidate;
        }

        public bool TryApply(MirrorCommand command, Transform actor, bool echo, out string message)
        {
            bool taking = command.Action == MirrorAction.Take;
            if (command.ObjectId != MirrorId || command.TargetId != (taking ? MirrorId : RackId))
            {
                message = "找不到记录中的镜子或镜架";
                return false;
            }
            if (!WithinReach(actor.position, taking ? MirrorHome.position : Rack.position))
            {
                message = "当时的位置够不到目标";
                return false;
            }

            switch (command.Action)
            {
                case MirrorAction.Take:
                    if (_mirrorLocation != MirrorLocation.Home || (!echo && _lampCarrier != null))
                    {
                        message = "镜子已被取走，或手里已有工作灯";
                        return false;
                    }
                    _mirrorLocation = echo ? MirrorLocation.Echo : MirrorLocation.Player;
                    _mirrorCarrier = actor;
                    _mirrorMotion.Begin(MirrorModel, PickupTime, 0.19f);
                    message = "已拿镜子 · 到镜架 M 按 E 插镜";
                    return true;
                case MirrorAction.Insert:
                    if (_mirrorCarrier != actor)
                    {
                        message = "须先拿起唯一的镜子";
                        return false;
                    }
                    _mirrorCarrier = null;
                    _mirrorLocation = MirrorLocation.Rack;
                    MountedByEcho = echo;
                    _mirrorMotion.Begin(MirrorModel, SeatingTime, 0.27f);
                    message = "镜片插入 M · 再按 E 可翻转镜面";
                    return true;
                case MirrorAction.Turn:
                    if (!MirrorMounted)
                    {
                        message = "镜架 M 上还没有镜子";
                        return false;
                    }
                    _mirrorTurned = !_mirrorTurned;
                    message = _mirrorTurned ? "镜架 M · 反向档" : "镜架 M · 接收器档";
                    return true;
                default:
                    message = "未知的镜子操作";
                    return false;
            }
        }

        private static bool WithinReach(Vector3 position, Vector3 target)
        {
            return ((position + Vector3.up) - target).sqrMagnitude <= Reach * Reach;
        }

        private void UpdateProps()
        {
            TickLatch();

            float target = _mirrorTurned ? 90f : 0f;
            _turnAngle = Mathf.MoveTowards(_turnAngle, target, 90f / TurnTime * Time.deltaTime);
            Quaternion rackRotation = Quaternion.AngleAxis(_turnAngle, Vector3.up) * _rackRest;
            Yoke.rotation = rackRotation;
            Quaternion mirrorRotation = rackRotation * Quaternion.Euler(90f, 0f, 0f);

            if (_mirrorCarrier != null)
            {
                Transform view = _mirrorLocation == MirrorLocation.Player ? _playerHandView : null;
                Pose held = HeldPose(_mirrorCarrier, view, true);
                held.position -= held.rotation * MirrorGrip;
                _mirrorMotion.Apply(MirrorModel, held);
            }
            else if (MirrorMounted)
            {
                Pose fit = InteractionArt.Fit(MirrorModel, MirrorTongue, Rack.position, mirrorRotation);
                _mirrorMotion.Apply(MirrorModel, fit);
            }

            if (_lampCarrier != null)
            {
                Pose held = HeldPose(_lampCarrier, _playerHandView, false);
                _lampMotion.Apply(Lamp, InteractionArt.Fit(Lamp, LampGrip, held.position, held.rotation));
            }
            else if (_lampDocked)
            {
                _lampMotion.Apply(Lamp, InteractionArt.Fit(Lamp, LampDock, Socket.position, Socket.rotation));
            }
            Mirror.enabled = MirrorSeated;
        }

        private void TickLatch()
        {
            float target = _lampDocked && !_lampMotion.Moving ? 1f : 0f;
            _latch = Mathf.MoveTowards(_latch, target, Time.deltaTime / LatchTime);
            SetLatchPose();
        }

        private void SetLatchPose()
        {
            float spread = Mathf.Lerp(42f, 0f, _latch);
            LeftLatch.rotation = Quaternion.AngleAxis(-spread, Socket.forward) * _leftRest;
            RightLatch.rotation = Quaternion.AngleAxis(spread, Socket.forward) * _rightRest;
        }

        private static Pose HeldPose(Transform actor, Transform view, bool mirror)
        {
            float side = mirror ? -1f : 1f;
            if (view != null)
            {
                return new Pose(view.TransformPoint(new Vector3(side * 0.40f, mirror ? -0.49f : -0.32f, 0.73f)),
                    view.rotation * Quaternion.Euler(mirror ? 24f : -4f, mirror ? -28f : 5f, mirror ? -19f : 0f));
            }
            return new Pose(actor.TransformPoint(new Vector3(side * 0.39f, 1.16f, 0.56f)), actor.rotation);
        }

        public void Tick()
        {
            Configure();
            UpdateProps();
            Physics.SyncTransforms();
            LampLens.sharedMaterial = LampDocked ? LampLensOn : LampLensOff;
            ImpactLight.enabled = false;
            if (!LampDocked)
            {
                SetBeam(IncidentBeam, Vector3.zero, Vector3.zero);
                SetBeam(ReflectedBeam, Vector3.zero, Vector3.zero);
                SetReceiver(false);
                return;
            }

            Vector3 origin = BeamOrigin.position;
            Vector3 incoming = Lamp.forward;
            bool hit = Physics.Raycast(origin, incoming, out RaycastHit entry, RayLength, SolidLayers,
                QueryTriggerInteraction.Ignore);
            SetBeam(IncidentBeam, origin, hit ? entry.point : origin + incoming * RayLength);

            if (!hit || entry.collider != Mirror || !MirrorSeated || Vector3.Dot(entry.normal, MirrorModel.forward) < 0.9f)
            {
                SetBeam(ReflectedBeam, Vector3.zero, Vector3.zero);
                SetReceiver(false);
                return;
            }

            Vector3 reflected = Vector3.Reflect(incoming, entry.normal);
            Vector3 bounce = entry.point + entry.normal * SurfaceOffset;
            bool hitReflected = Physics.Raycast(bounce, reflected, out RaycastHit exit, RayLength, SolidLayers,
                QueryTriggerInteraction.Ignore);
            SetBeam(ReflectedBeam, entry.point, hitReflected ? exit.point : bounce + reflected * RayLength);
            bool lit = hitReflected && exit.collider == Receiver;
            if (hitReflected && !lit)
            {
                ImpactLight.transform.position = exit.point + exit.normal * 0.08f;
                ImpactLight.enabled = true;
            }
            SetReceiver(lit);
        }

        private static void SetBeam(Transform beam, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            bool visible = delta.sqrMagnitude > 0.0001f;
            if (beam.gameObject.activeSelf != visible)
                beam.gameObject.SetActive(visible);
            if (!visible)
                return;
            beam.SetPositionAndRotation((start + end) * 0.5f, Quaternion.LookRotation(delta));
            beam.localScale = new Vector3(0.035f, 0.035f, delta.magnitude);
        }

        private void SetReceiver(bool lit)
        {
            ReceiverLit = lit;
            if (ReceiverFace.sharedMaterial != (lit ? ReceiverOn : ReceiverOff))
                ReceiverFace.sharedMaterial = lit ? ReceiverOn : ReceiverOff;
            if (ReceiverGlow.enabled != lit)
                ReceiverGlow.enabled = lit;
        }

        public void ResetState()
        {
            _mirrorLocation = MirrorLocation.Home;
            _mirrorCarrier = null;
            _lampCarrier = null;
            _lampDocked = false;
            _mirrorTurned = false;
            MountedByEcho = false;
            Configure();
            _mirrorMotion = default;
            _lampMotion = default;
            _turnAngle = 0f;
            _latch = 0f;
            Yoke.rotation = _rackRest;
            SetLatchPose();
            Mirror.enabled = false;
            MirrorModel.SetPositionAndRotation(MirrorHome.position, MirrorHome.rotation);
            Lamp.SetPositionAndRotation(LampHome.position, LampHome.rotation);
            ImpactLight.enabled = false;
            LampLens.sharedMaterial = LampLensOff;
            SetBeam(IncidentBeam, Vector3.zero, Vector3.zero);
            SetBeam(ReflectedBeam, Vector3.zero, Vector3.zero);
            SetReceiver(false);
        }
    }
}
