using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public sealed class DialogueStrips : BaseMeshEffect
    {
        [Range(0,6)] public float letterSpacing;
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || letterSpacing == 0) return;
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++) {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.position.x += (i / 4) * letterSpacing;
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
