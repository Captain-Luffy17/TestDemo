using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BagDrawing : MaskableGraphic
    {
        public enum Shape { Cell, Figure, Cursor }
        public Shape shape;
        [System.NonSerialized] public bool hovered, dragged;
        [System.NonSerialized] public CarryablePuzzleItem item;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            Vector2 center = r.center;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float alpha)
            {
                var ink = color; ink.a *= alpha;
                int i = mesh.currentVertCount;
                mesh.AddVert(a, ink, Vector2.zero); mesh.AddVert(b, ink, Vector2.zero);
                mesh.AddVert(c, ink, Vector2.zero); mesh.AddVert(d, ink, Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
            }
            void Line(Vector2 a, Vector2 b, float opacity, float width = 1)
            {
                var n = Vector2.Perpendicular((b-a).normalized) * (width/2);
                Quad(a-n,a+n,b+n,b-n,opacity);
            }
            if (shape == Shape.Figure)
            {
                // Trace one half of the outer contour, then reflect it about the spine.
                Vector2[] path = {new Vector2(0,112),new Vector2(10,109),new Vector2(15,101),new Vector2(14,87),new Vector2(9,79),new Vector2(9,73),new Vector2(28,66),new Vector2(34,58),new Vector2(41,25),new Vector2(47,2),new Vector2(46,-7),new Vector2(41,-10),new Vector2(36,0),new Vector2(26,29),new Vector2(21,41),new Vector2(17,11),new Vector2(23,-11),new Vector2(22,-40),new Vector2(15,-91),new Vector2(17,-102),new Vector2(19,-108),new Vector2(7,-108),new Vector2(4,-95),new Vector2(5,-46),new Vector2(0,-17)};
                for(int sign=-1;sign<=1;sign+=2)
                    for(int i=1;i<path.Length;i++) Line(center+Vector2.Scale(path[i-1],new Vector2(sign,1)),center+Vector2.Scale(path[i],new Vector2(sign,1)),.2f);
                return;
            }
            Vector2 lo = r.min + Vector2.one*.5f, hi = r.max - Vector2.one*.5f;
            Vector2[] corners = {lo,new Vector2(lo.x,hi.y),hi,new Vector2(hi.x,lo.y)};
            if(hovered || shape==Shape.Cursor) Quad(corners[0],corners[1],corners[2],corners[3],shape==Shape.Cursor?.78f:.06f);
            for(int i=0;i<4;i++)
            {
                Vector2 a=corners[i], b=corners[(i+1)%4];
                if(!dragged) Line(a,b,hovered?.35f:.18f);
                else
                {
                    Vector2 dir=(b-a).normalized;
                    float length=Vector2.Distance(a,b);
                    for(float d=0;d<length;d+=8) Line(a+dir*d,a+dir*Mathf.Min(d+4,length),.55f);
                }
            }
            if(!item || dragged) return;
            Vector2 P(float x,float y) => center+new Vector2(x,y);
            switch(item.ItemKind)
            {
                case PuzzleItemKind.Flashlight:
                    Quad(P(-11,-8),P(-8,-11),P(4,1),P(1,4),.85f);
                    Quad(P(1,4),P(4,1),P(11,5),P(5,11),.85f);
                    Line(P(6.5f,12),P(12,6.5f),.85f); break;
                case PuzzleItemKind.Mirror:
                    Quad(P(-10,1),P(-5,10),P(10,7),P(5,-2),.85f);
                    Line(P(0,-1),P(0,-8),.85f,2); Line(P(-7,-9),P(6,-9),.85f,2); break;
                default:
                    Quad(P(-10,6),P(-5,-2),P(4,-4),P(9,3),.85f);
                    Line(P(0,-3),P(0,-9),.85f,2); Line(P(-6,-10),P(7,-10),.85f,2);
                    Line(P(-1,2),P(3,9),.85f,1.5f); break;
            }
        }
    }
}
