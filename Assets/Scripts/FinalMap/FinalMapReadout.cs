using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    // An optical readout in the plane of the actual first-floor beam. Its bottom stroke is
    // the existing playable beam, so the finale never needs a second, decorative copy of it.
    public sealed class FinalMapReadout : MonoBehaviour
    {
        FinalFloorOne lower;
        FinalUpperLevels upper;
        FinalBeam bottom;
        int readoutLayer;
        Material filament;
        Camera ending;
        bool shown;
        public bool Visible => shown;
        public bool HasStraightBase => bottom && bottom.Lit && Mathf.Abs(bottom.EndPoint.y-bottom.StartPoint.y)<.001f && Mathf.Abs(bottom.EndPoint.z-bottom.StartPoint.z)<.001f && (bottom.EndPoint-bottom.StartPoint).sqrMagnitude>4f;

        public void Configure(FinalFloorOne first, FinalUpperLevels last)
        {
            lower=first; upper=last;
            bottom=first.transform.Find("E bottom STRAIGHT").GetComponent<FinalBeam>();
            readoutLayer=LayerMask.NameToLayer("FinalReadout");
            bottom.gameObject.layer=readoutLayer;
            filament=new Material(Shader.Find("Sprites/Default"));
        }
        void LateUpdate()
        {
            if(shown || !upper || !upper.Completed || !lower.FinalSupplyLit || !HasStraightBase) return;
            Vector3 e = bottom.StartPoint.x < bottom.EndPoint.x ? bottom.StartPoint : bottom.EndPoint;
            Vector3 right = Vector3.right * Vector3.Distance(bottom.StartPoint, bottom.EndPoint);
            Vector3 up=Vector3.up*right.magnitude*1.4f;
            Vector3 m=e-right*1.45f;
            Color warm=new Color(1f,.78f,.34f);
            Color cold=new Color(.48f,.88f,1f);
            Stroke("M · 镜路",cold,m,m+up,m+up*.42f+right*.50f,m+up+right,m+right);
                Stroke("E · 竖线与上横",warm,e,e+up,e+up+right);
                Stroke("E · 中横",warm,e+up*.50f,e+up*.50f+right*.83f);
            // Preserve the solved image after the finite stop-button replay runs out.
            var frame=new GameObject("Final ME observation"); ending=frame.AddComponent<Camera>();
            ending.orthographic=true; ending.orthographicSize=Mathf.Max(up.magnitude*.72f, right.magnitude*1.65f/Mathf.Max(.5f,ending.aspect));
            Vector3 center=e+up*.50f-right*.225f;
            ending.transform.position=center+Vector3.back*2.8f; ending.transform.rotation=Quaternion.identity;
            ending.clearFlags=CameraClearFlags.SolidColor; ending.backgroundColor=new Color(.025f,.035f,.05f);
            ending.cullingMask=1 << readoutLayer;
            ending.nearClipPlane=.05f; ending.farClipPlane=3.5f; ending.depth=10;
            var rig=FinalPlayerRig.Instance; rig.ExternalInput=true;rig.MovementInput=Vector2.zero;
            shown=true;
        }
        LineRenderer Stroke(string title,Color color,params Vector3[] points)
        {
            var go=new GameObject(title); go.layer=readoutLayer; go.transform.SetParent(transform,true);
            var line=go.AddComponent<LineRenderer>(); line.sharedMaterial=filament; line.useWorldSpace=true;
            line.startColor=line.endColor=color; line.startWidth=line.endWidth=.075f; line.numCapVertices=4;
            line.positionCount=points.Length; line.SetPositions(points); return line;
        }
#if UNITY_EDITOR
        public void SaveFrame(string path)
        {
            if (!ending || !Visible) throw new System.InvalidOperationException("Ending camera not ready");
            var target = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                ending.targetTexture = target;
                ending.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                System.IO.File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                ending.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(pixels);
            }
        }
#endif
        void OnDestroy(){if(ending)Destroy(ending.gameObject); if(filament)Destroy(filament);}
    }
}
