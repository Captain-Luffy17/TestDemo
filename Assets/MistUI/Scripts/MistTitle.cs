using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    // uGUI keeps the original editable Text and rebuilds its vertices only during the transition.
    public class MistTitle : BaseMeshEffect
    {
        [Min(0)] public float lift = 26f;
        [Range(0,1)] public float stagger = .45f;
        private float progress;
        public void SetProgress(float value)
        {
            progress = Mathf.Clamp01(value);
            graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || progress <= 0) return;
            int glyphs = vertices.currentVertCount / 4;
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                float delay = stagger * (i / 4) / Mathf.Max(1f, glyphs - 1);
                float amount = Mathf.SmoothStep(0, 1, (progress - delay) / (1 - stagger + .001f));
                UIVertex vertex = default;
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.position += new Vector3(amount * lift * .48f, amount * lift, 0);
                vertex.color.a = (byte)(vertex.color.a * (1 - amount));
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
