using UnityEngine;
using UnityEngine.UI;
namespace YesterdaysMe
{
    public sealed class TapeRecordDot : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var rect = rectTransform.rect;
            mesh.AddVert(rect.center, color, Vector2.zero);
            for (int i=0; i<16; i++)
            {
                float a=i*Mathf.PI/8;
                mesh.AddVert(rect.center + new Vector2(Mathf.Cos(a)*rect.width,Mathf.Sin(a)*rect.height)*.5f, color, Vector2.zero);
                mesh.AddTriangle(0,1+(i+1)%16,1+i);
            }
        }
    }
}
