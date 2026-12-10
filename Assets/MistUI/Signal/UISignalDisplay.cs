using UnityEngine;

namespace YesterdaysMe
{
    // The output canvas follows the physical display, independently of the capture texture.
    public sealed class UISignalDisplay : MonoBehaviour
    {
        public UIInterference owner;
        void OnRectTransformDimensionsChange() { if (owner) owner.ResizeOutput(); }
    }
}
