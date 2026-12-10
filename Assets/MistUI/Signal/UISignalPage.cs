using UnityEngine;

namespace YesterdaysMe
{
    public sealed class UISignalPage : MonoBehaviour
    {
        public RectTransform[] backgroundArt;
        public RectTransform staticReadout;
        public bool dampOnPage;
        void OnEnable() { UIInterference.Instance?.Subscribe(transform); }
        void OnDisable() { UIInterference.Instance?.Unsubscribe(transform); }
    }
}
