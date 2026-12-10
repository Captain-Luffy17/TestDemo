using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesterdaysMe
{
    public sealed class TapePauseOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public TMP_Text label;
        public GameObject cursor;
        bool hovered, selected;
        void Paint()
        {
            if (cursor && cursor.activeSelf) cursor.SetActive(false);
        }
        public void OnPointerEnter(PointerEventData data) { hovered = true; Paint(); UIInterference.Instance?.PauseHover(this, true); }
        public void OnPointerExit(PointerEventData data) { hovered = false; Paint(); UIInterference.Instance?.PauseHover(this, false); }
        public void OnSelect(BaseEventData data) { selected = true; Paint(); }
        public void OnDeselect(BaseEventData data) { selected = false; Paint(); }
        void OnDisable() { if (hovered) UIInterference.Instance?.PauseHover(this, false); hovered = selected = false; if (label && cursor) Paint(); }
    }
}
