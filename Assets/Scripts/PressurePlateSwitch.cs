using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    public class PressurePlateSwitch : MonoBehaviour
    {
        public enum ActivationMode
        {
            Hold,
            Toggle
        }

        [SerializeField] private MonoBehaviour target;
        [SerializeField] private MonoBehaviour[] additionalTargets;
        [SerializeField] private ActivationMode mode = ActivationMode.Hold;
        [SerializeField] private bool allowPlayer = true;
        [SerializeField] private bool allowGhost = true;
        [SerializeField] private float releaseDelay = 0.15f;

        private readonly HashSet<Collider> occupants = new HashSet<Collider>();
        private bool toggled;
        private bool lastPressed;
        private float releaseAt = -1f;
        private Collider plate;
        private float surfaceOffset;

        private void Awake()
        {
            gameObject.layer = 10;
            plate = GetComponent<Collider>();
            if (plate == null || !TianCharacterMotion.IsFinalScene(gameObject))
                return;

            // The trigger extends into the floor. Use the visible metal surface for the shoes.
            float surface = plate.bounds.max.y;
            foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>())
                surface = Mathf.Max(surface, renderer.bounds.max.y);
            surfaceOffset = surface - transform.position.y;
        }

        private void OnEnable() => GhostPlayback.Erased += ForgetGhost;
        private void ForgetGhost(GhostPlayback ghost)
        {
            if (occupants.RemoveWhere(c => c && c.GetComponentInParent<GhostPlayback>() == ghost) == 0 || occupants.Count != 0) return;
            releaseAt = Time.time + releaseDelay;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsAllowed(other) || !occupants.Add(other))
                return;

            if (other.GetComponentInParent<PlayerController>() &&
                (target is BridgeMover || (additionalTargets != null && System.Array.Exists(additionalTargets, t => t is BridgeMover))))
                DialogueDirector.Current?.Trigger("onBridgePlate");

            SetActorPose(other, true);
            releaseAt = -1f;
            if (mode == ActivationMode.Toggle)
            {
                toggled = !toggled;
                SendState(toggled);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsAllowed(other) && occupants.Add(other))
                SetActorPose(other, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (occupants.Remove(other))
                SetActorPose(other, false);
            if (occupants.Count == 0)
                releaseAt = Time.time + releaseDelay;
        }

        private void SetActorPose(Collider actor, bool occupied)
        {
            actor.GetComponentInParent<TianCharacterMotion>()?.TrackPlate(this, occupied);
        }

        internal float VisualRise(Vector3 feet)
        {
            if (!isActiveAndEnabled || plate == null || !plate.enabled)
                return 0f;

            Bounds bounds = plate.bounds;
            float edge = Mathf.Min(bounds.extents.x - Mathf.Abs(feet.x - bounds.center.x),
                bounds.extents.z - Mathf.Abs(feet.z - bounds.center.z));
            float overPlate = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.14f, .09f, edge));
            return Mathf.Clamp(transform.position.y + surfaceOffset - feet.y, 0f, .31f) * overPlate;
        }

        private void OnDisable()
        {
            GhostPlayback.Erased -= ForgetGhost;
            foreach (Collider actor in occupants)
            {
                if (actor != null)
                    SetActorPose(actor, false);
            }
        }

        private void Update()
        {
            occupants.RemoveWhere(collider => !IsAllowed(collider));

            if (mode != ActivationMode.Hold)
                return;

            bool pressed = occupants.Count > 0 || (releaseAt >= 0f && Time.time < releaseAt);
            if (pressed == lastPressed)
                return;

            lastPressed = pressed;
            SendState(pressed);
        }

        public bool IsPressed => occupants.Count > 0;
        internal bool IsAudiblyPressed => mode == ActivationMode.Hold ? lastPressed : toggled;
        internal bool ControlsTimingStand => target is MovingPuzzlePlace ||
            (additionalTargets != null && System.Array.Exists(additionalTargets, t => t is MovingPuzzlePlace));

        private bool IsAllowed(Collider other)
        {
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy)
                return false;

            if (allowPlayer && other.GetComponentInParent<PlayerController>() != null)
                return true;

            GhostPlayback ghost = other.GetComponentInParent<GhostPlayback>();
            return allowGhost && ghost != null && ghost.IsPlaybackActive;
        }

        private void SendState(bool state)
        {
            SendState(target, state);

            if (additionalTargets == null)
                return;

            foreach (MonoBehaviour additionalTarget in additionalTargets)
                SendState(additionalTarget, state);
        }

        private static void SendState(MonoBehaviour behaviour, bool state)
        {
            if (behaviour is IPressureTarget pressureTarget)
                pressureTarget.SetPressed(state);
            else if (behaviour is ILightPowerTarget powerTarget)
                powerTarget.SetPowered(state);
        }
    }
}
