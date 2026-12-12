using UnityEngine;

namespace YesterdaysMe
{
    // Lowers a moving platform while its light path is active. Used when one platform has separate
    // "raise" and "lower" light inputs, so the lower signal does not invert the raise signal.
    public class MovingPlatformLowerTarget : MonoBehaviour, ILightPowerTarget
    {
        [SerializeField] private MovingPlatform platform;

        public void SetPowered(bool powered)
        {
            if (platform != null)
                platform.SetLowered(powered);
        }
    }
}
