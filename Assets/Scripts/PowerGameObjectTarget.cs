using UnityEngine;

namespace YesterdaysMe
{
    // Shows or hides a whole GameObject (for objects that start inactive, where PowerVisibilityTarget cannot help).
    public class PowerGameObjectTarget : MonoBehaviour, ILightPowerTarget
    {
        [SerializeField] private GameObject target;
        [SerializeField] private bool showWhenPowered = true;

        internal GameObject Target => target;

        private void Awake()
        {
            SetPowered(false);
        }

        public void SetPowered(bool powered)
        {
            if (target != null)
                target.SetActive(powered == showWhenPowered);
        }
    }
}
