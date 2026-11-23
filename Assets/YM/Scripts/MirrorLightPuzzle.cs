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
        public Transform MirrorHome;
        public Transform Rack;
        public Transform Lamp;
        public Transform LampHome;
        public Transform Socket;
        public Collider Receiver;
        public Renderer ReceiverFace;
        public Material ReceiverOff;
        public Material ReceiverOn;
        public Light ReceiverGlow;
        public Transform IncidentBeam;
        public Transform ReflectedBeam;
        public Mechanism Gate;

        private enum MirrorLocation { Home, Player, Echo, Rack }
        private MirrorLocation _mirrorLocation;
        private Transform _mirrorCarrier;
        private Transform _lampCarrier;
        private bool _lampDocked;
        private bool _mirrorTurned;

        public bool ReceiverLit { get; private set; }
        public bool MirrorMounted => _mirrorLocation == MirrorLocation.Rack;
        public bool MountedByEcho { get; private set; }
        public bool LampDocked => _lampDocked;

        public void Use(Transform actor, bool recording, out MirrorCommand? command, out string message)
        {
            command = null;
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
                    Lamp.SetPositionAndRotation(Socket.position, Socket.rotation);
                    message = "工作灯已扣入 L";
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
                    SeatMirror();
                    message = "已插镜 · 再按 E 可翻转镜面";
                    return true;
                case MirrorAction.Turn:
                    if (!MirrorMounted)
                    {
                        message = "镜架 M 上还没有镜子";
                        return false;
                    }
                    _mirrorTurned = !_mirrorTurned;
                    SeatMirror();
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

        private void SeatMirror()
        {
            Quaternion rotation = Rack.rotation * Quaternion.Euler(0f, _mirrorTurned ? 45f : -45f, 0f);
            Mirror.transform.SetPositionAndRotation(Rack.position, rotation);
            Mirror.enabled = true;
            Physics.SyncTransforms();
        }

        private void LateUpdate()
        {
            if (_mirrorCarrier != null)
                Carry(Mirror.transform, _mirrorCarrier, -0.36f);
            if (_lampCarrier != null)
                Carry(Lamp, _lampCarrier, 0.36f);
        }

        private static void Carry(Transform item, Transform actor, float side)
        {
            item.SetPositionAndRotation(actor.position + actor.right * side + actor.forward * 0.63f + Vector3.up * 1.18f,
                actor.rotation);
        }

        public void Tick()
        {
            if (!_lampDocked)
            {
                SetBeam(IncidentBeam, Vector3.zero, Vector3.zero);
                SetBeam(ReflectedBeam, Vector3.zero, Vector3.zero);
                SetReceiver(false);
                return;
            }

            Vector3 origin = Socket.position + Socket.forward * 0.22f;
            Vector3 incoming = Socket.forward;
            bool hit = Physics.Raycast(origin, incoming, out RaycastHit entry, RayLength, SolidLayers,
                QueryTriggerInteraction.Ignore);
            SetBeam(IncidentBeam, origin, hit ? entry.point : origin + incoming * RayLength);

            if (!hit || entry.collider != Mirror || !MirrorMounted)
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
            SetReceiver(hitReflected && exit.collider == Receiver);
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
            Mirror.enabled = false;
            Mirror.transform.SetPositionAndRotation(MirrorHome.position, MirrorHome.rotation);
            Lamp.SetPositionAndRotation(LampHome.position, LampHome.rotation);
            Tick();
        }
    }
}
