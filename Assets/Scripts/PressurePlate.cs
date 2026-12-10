using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    public class PressurePlate : MonoBehaviour
    {
        [SerializeField] private SlidingDoor door;
        [SerializeField] private float releaseDelay = 0.2f;

        private readonly HashSet<Collider> occupants = new HashSet<Collider>();
        private float releasedAt = -1f;

        private void OnEnable() => GhostPlayback.Erased += ForgetGhost;
        private void OnDisable() => GhostPlayback.Erased -= ForgetGhost;
        private void ForgetGhost(GhostPlayback ghost)
        {
            if (occupants.RemoveWhere(c => c && c.GetComponentInParent<GhostPlayback>() == ghost) == 0 || occupants.Count != 0) return;
            releasedAt = Time.time + releaseDelay;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() != null ||
                other.GetComponentInParent<GhostPlayback>() != null)
            {
                occupants.Add(other);
                releasedAt = -1f;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            occupants.Remove(other);
            if (occupants.Count == 0)
                releasedAt = Time.time + releaseDelay;
        }

        private void Update()
        {
            RemoveInactiveOccupants();
            bool pressed = occupants.Count > 0 || (releasedAt >= 0f && Time.time < releasedAt);
            if (door != null)
                door.SetOpen(pressed);
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsValidActivator(other))
                occupants.Add(other);
        }

        private bool IsValidActivator(Collider other)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int ghostLayer = LayerMask.NameToLayer("Ghost");
            if (other == null || !other.enabled || !other.gameObject.activeInHierarchy)
                return false;
            if (other.gameObject.layer == playerLayer)
                return other.GetComponentInParent<PlayerController>() != null;
            if (other.gameObject.layer == ghostLayer)
            {
                GhostPlayback ghost = other.GetComponentInParent<GhostPlayback>();
                return ghost != null && ghost.IsPlaybackActive;
            }
            return false;
        }

        private void RemoveInactiveOccupants()
        {
            bool removed = false;
            List<Collider> staleOccupants = new List<Collider>();
            foreach (Collider occupant in occupants)
            {
                if (!IsValidActivator(occupant))
                    staleOccupants.Add(occupant);
            }

            foreach (Collider staleOccupant in staleOccupants)
            {
                occupants.Remove(staleOccupant);
                removed = true;
            }

            if (removed && occupants.Count == 0)
                releasedAt = Time.time + releaseDelay;
        }

        public void ResetState()
        {
            occupants.Clear();
            releasedAt = -1f;
        }
    }
}
