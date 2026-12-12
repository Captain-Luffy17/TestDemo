using UnityEngine;

namespace YesterdaysMe
{
    // Shows or hides a whole GameObject (for objects that start inactive, where PowerVisibilityTarget cannot help).
    public class PowerGameObjectTarget : MonoBehaviour, ILightPowerTarget
    {
        [SerializeField] private GameObject target;
        [SerializeField] private bool showWhenPowered = true;
        [SerializeField] private bool latchWhenPowered;

        private bool revealed;

        internal GameObject Target => target;

        private void Awake()
        {
            SetPowered(false);
        }

        public void SetPowered(bool powered)
        {
            if (target == null)
                return;

            // Once a revealed pickup has appeared, later light-path changes must not hide it again.
            if (latchWhenPowered && powered && showWhenPowered)
                revealed = true;

            target.SetActive(revealed || powered == showWhenPowered);
        }
    }
}
