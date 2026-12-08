using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Collider))]
    public class LightReceiver : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour powerTarget;
        [SerializeField] private MonoBehaviour[] additionalPowerTargets;

        private readonly HashSet<LightBeamEmitter> sources = new HashSet<LightBeamEmitter>();
        private bool powered;

        public bool IsPowered => powered;

        public bool IsLitBy(LightBeamEmitter source)
        {
            return source != null && sources.Contains(source);
        }

        public void SetSource(LightBeamEmitter source, bool active)
        {
            if (source == null)
                return;

            if (active)
                sources.Add(source);
            else
                sources.Remove(source);

            bool nextPowered = sources.Count > 0;
            if (powered == nextPowered)
                return;

            powered = nextPowered;
            SetPowerTargets(powered);
        }

        private void OnDisable()
        {
            sources.Clear();
            if (powered)
                SetPowerTargets(false);
            powered = false;
        }

        private void SetPowerTargets(bool value)
        {
            if (powerTarget is ILightPowerTarget target)
                target.SetPowered(value);

            if (additionalPowerTargets == null)
                return;

            foreach (MonoBehaviour behaviour in additionalPowerTargets)
            {
                if (behaviour is ILightPowerTarget additionalTarget)
                    additionalTarget.SetPowered(value);
            }
        }
    }
}
