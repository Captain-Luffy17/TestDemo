using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YesterdaysMe
{
    [RequireComponent(typeof(Button))]
    public sealed class UIFocus : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        Graphic label;
        bool selected, hovered;
        void Awake()
        {
            foreach (var graphic in GetComponentsInChildren<Graphic>(true))
                if (graphic is Text || graphic is TMPro.TMP_Text) { label = graphic; break; }
        }
        void Paint()
        {
            if (!label) return;
            Color ink = label.color;
            ink.a = selected || hovered ? 1 : .76f;
            label.color = ink;
        }
        public void OnSelect(BaseEventData e) { selected = true; if (!hovered) UIAudio.Play(UICue.Focus); Paint(); }
        public void OnDeselect(BaseEventData e) { selected = false; Paint(); }
        public void OnPointerEnter(PointerEventData e) { hovered = true; if (!selected) UIAudio.Play(UICue.Focus); Paint(); }
        public void OnPointerExit(PointerEventData e) { hovered = false; Paint(); }
        void OnEnable() { selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject; Paint(); }
        void OnDisable() { hovered = selected = false; }
    }
}
