using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    // A single editable Graphic per instrument. Transparent areas contain no geometry.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FieldGauge : MaskableGraphic
    {
        public enum Face { Slot, Hand }
        public Face face;
        [Range(0, 1)] public float outlineAlpha = .22f, storedAlpha = .18f;
        [Min(1)] public float selectedHeight = 28, cursorSize = 4;
        public bool selected, stored;
        [Tooltip("-1 空手，0 便携灯，1 反射镜，2 接收器")] public int item = -1;

        [SerializeField] Color progressBlue = new Color32(105, 187, 224, 255);
        [SerializeField] Color fullRed = new Color32(235, 107, 103, 255);
        float fill;
        bool full;

        public void SetSlot(bool active, bool occupied, float progress, bool completed)
        {
            progress = Mathf.Clamp01(progress);
            if (selected == active && stored == occupied && Mathf.Approximately(fill, progress) && full == completed) return;
            fill = progress;
            full = completed;
            selected = active;
            stored = occupied;
            SetVerticesDirty();
        }
        public void SetItem(int value)
        {
            if (item == value) return;
            item = value;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width, h = face == Face.Slot && selected ? selectedHeight : r.height;
            Color pen = color;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float opacity)
            {
                Color ink = pen; ink.a *= opacity;
                int i = vh.currentVertCount;
                vh.AddVert(a+r.min, ink, Vector2.zero);
                vh.AddVert(b+r.min, ink, Vector2.zero);
                vh.AddVert(c+r.min, ink, Vector2.zero);
                vh.AddVert(d+r.min, ink, Vector2.zero);
                vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
            }
            void Box(float x,float y,float width,float height,float alpha) => Quad(new Vector2(x,y),new Vector2(x,y+height),new Vector2(x+width,y+height),new Vector2(x+width,y),alpha);
            void Stroke(float x,float y,float x2,float y2,float alpha)
            {
                var a = new Vector2(x,y); var b = new Vector2(x2,y2);
                var n = Vector2.Perpendicular((b-a).normalized)*.5f;
                Quad(a-n,a+n,b+n,b-n,alpha);
            }
            float edge = selected && face == Face.Slot ? 1 : outlineAlpha;
            Box(0,0,w,1,edge); Box(0,h-1,w,1,edge);
            Box(0,1,1,h-2,edge); Box(w-1,1,1,h-2,edge);
            if (face == Face.Slot)
            {
                if (stored) { Box(1,2,w-2,h-3,storedAlpha); Box(0,0,w,2,1); }
                if (fill > 0)
                {
                    pen = full ? fullRed : progressBlue;
                    Box(1, 1, w-2, (h-2)*fill, 1);
                    pen = color;
                }
                if (selected) Box((w-cursorSize)/2,h+2,cursorSize,cursorSize,1);
                return;
            }
            // Icons use a 22-unit drawing area, in the same ink as the labels.
            switch (item)
            {
                case 0: // torch handle, flared head and lens
                    Stroke(6,5,12,11,1); Stroke(8,4,14,10,1); Stroke(6,5,8,4,1);
                    Stroke(12,11,12,14,1); Stroke(14,10,17,11,1); Stroke(12,14,14,16,1); Stroke(14,16,18,12,1); break;
                case 1: // angled mirror on a foot
                    Stroke(6,10,13,17,1); Stroke(13,17,16,14,1); Stroke(16,14,9,7,1); Stroke(9,7,6,10,1);
                    Stroke(11,9,11,5,1); Stroke(7,5,15,5,1); break;
                case 2: // receiver dish and mast
                    Stroke(5,14,9,10,1); Stroke(9,10,13,10,1); Stroke(13,10,17,14,1);
                    Stroke(11,10,11,5,1); Stroke(7,5,15,5,1); Box(10,14,2,2,1); break;
                default: Stroke(4,4,w-4,h-4,.55f); break;
            }
        }
    }
}
