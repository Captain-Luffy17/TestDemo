using UnityEngine;

namespace YesterdaysMe
{
    // Powers a target only while the lamp installed on the given socket is the light reaching the receiver,
    // so a receiver shared by several light paths does not trigger an unrelated mechanism.
    public class PlaceLightLink : MonoBehaviour
    {
        [SerializeField] private PuzzlePlace socket;
        [SerializeField] private LightReceiver receiver;
        [SerializeField] private MonoBehaviour target;

        private bool powered;

        private void Update()
        {
            bool next = IsLitFromSocket();
            if (next == powered)
                return;

            powered = next;
            if (target is ILightPowerTarget powerTarget)
                powerTarget.SetPowered(powered);
        }

        private bool IsLitFromSocket()
        {
            if (socket == null || receiver == null)
                return false;

            CarryablePuzzleItem lamp = socket.PlacedItem;
            if (lamp == null)
                return false;

            return receiver.IsLitBy(lamp.GetComponent<LightBeamEmitter>());
        }
    }
}
