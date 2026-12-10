using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace YesterdaysMe
{
    public sealed class BagCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler
    {
        public BagPage page;
        public BagDrawing graphic;
        public TMP_Text count;
        public int index;
        public bool IsHand => index >= 30;
        public bool Right => index == 31;
        public void OnPointerEnter(PointerEventData e) { UIAudio.Play(UICue.Focus); graphic.hovered = true; graphic.SetVerticesDirty(); page.Inspect(this); }
        public void OnPointerExit(PointerEventData e) { graphic.hovered = false; graphic.SetVerticesDirty(); }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && !e.dragging && !page.Dragging) page.Click(this);
        }
        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && !IsHand && graphic.item) page.StartDrag(this,e);
        }
        public void OnDrag(PointerEventData e) { if (page.Source == this) page.MoveDrag(e); }
        public void OnEndDrag(PointerEventData e) { if(page.Source == this) page.StopDrag(); }
        public void OnDrop(PointerEventData e) { if(IsHand && e.pointerDrag == page.Source?.gameObject) page.DropOn(this); }
        void OnDisable() { graphic.hovered = false; }
    }
}
