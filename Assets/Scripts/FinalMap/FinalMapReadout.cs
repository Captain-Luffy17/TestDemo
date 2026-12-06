using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdaysMe.FinalMap
{
    // This component owns only the camera and its scenery treatment. All strokes
    // are drawn by devices that already ran in the playable level.
    public sealed class FinalMapReadout : MonoBehaviour
    {
        FinalFloorOne lower;
        FinalUpperLevels upper;
        FinalBeam bottom;
        FinalOpticalLink[] contacts;
        Camera ending;
        Material ghost;
        readonly List<Renderer> hiddenLabels = new List<Renderer>();
        readonly Dictionary<Renderer,Material[]> originals = new Dictionary<Renderer,Material[]>();
        // Only the eight live letter strokes remain in the ending. Renderer overrides
        // are independent of SetPath/Lit, so per-frame optical updates cannot undo them.
        sealed class EndingLine
        {
            public LineRenderer Line;
            public MaterialPropertyBlock Original = new MaterialPropertyBlock();
            public MaterialPropertyBlock Fading = new MaterialPropertyBlock();
            public bool WasForcedOff;
        }
        readonly List<EndingLine> auxiliaryLines = new List<EndingLine>();
        bool shown, faded;
        float started;
        Vector3 center, readingDirection;
        float height, width;
        public bool Visible => shown;
        public bool PresentationComplete => shown && Time.unscaledTime-started >= 10f;
        public bool HasLiveCrown => upper.TimingBeam.Lit && upper.FinalGateLit;
        public bool HasStraightBase => bottom.Lit && Mathf.Abs(bottom.StartPoint.y-bottom.EndPoint.y)<.001f && Mathf.Abs(bottom.StartPoint.z-bottom.EndPoint.z)<.001f;
        public void Configure(FinalFloorOne first, FinalUpperLevels last)
        {
            lower=first;
            upper=last;
            bottom=first.transform.Find("E bottom STRAIGHT").GetComponent<FinalBeam>();
            contacts=FindObjectsOfType<FinalOpticalLink>();
        }
        void LateUpdate()
        {
            if(!shown && upper.Completed && lower.FinalSupplyLit && HasStraightBase && HasLiveCrown) BeginEnding();
            if(shown) UpdateEnding();
        }
        void BeginEnding()
        {
            shown=true;
            started=Time.unscaledTime;
            var along=Vector3.ProjectOnPlane(upper.TimingBeam.StartPoint-bottom.StartPoint,Vector3.up).normalized;
            readingDirection=(along+Vector3.up*Mathf.Tan(12.8f*Mathf.Deg2Rad)).normalized;
            var right=Vector3.Cross(Vector3.up,-readingDirection).normalized;
            var up=Vector3.Cross(-readingDirection,right);
            Bounds bounds=new Bounds(bottom.StartPoint,Vector3.zero);
            foreach(var link in contacts){bounds.Encapsulate(link.Emitter.position);bounds.Encapsulate(link.Receiver.position);}
            center=bounds.center;
            float xMin=0,xMax=0,yMin=0,yMax=0;
            foreach(var beam in FindObjectsOfType<FinalBeam>())
            {
                if(beam!=bottom && beam!=upper.TimingBeam && !beam.GetComponent<FinalOpticalLink>()) continue;
                foreach(var point in new[]{beam.StartPoint,beam.EndPoint})
                {
                    float x=Vector3.Dot(point-center,right), y=Vector3.Dot(point-center,up);
                    xMin=Mathf.Min(xMin,x); xMax=Mathf.Max(xMax,x);
                    yMin=Mathf.Min(yMin,y); yMax=Mathf.Max(yMax,y);
                }
                var line=beam.GetComponent<LineRenderer>();
                line.startWidth=line.endWidth=.14f;
            }
            center+=right*((xMin+xMax)/2)+up*((yMin+yMax)/2);
            width=xMax-xMin; height=yMax-yMin;
            var rig=FinalPlayerRig.Instance;rig.SetOverview(false);rig.ExternalInput=true;rig.MovementInput=Vector2.zero;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            var frame=new GameObject("Final ME observation");ending=frame.AddComponent<Camera>();
            ending.orthographic=true;ending.clearFlags=CameraClearFlags.SolidColor;
            ending.backgroundColor=new Color(.025f,.035f,.05f);ending.cullingMask=~0;ending.nearClipPlane=.1f;ending.farClipPlane=400;ending.depth=10;
            ghost=new Material(Shader.Find("Standard"));ghost.color=new Color(.19f,.25f,.28f,.16f);
            ghost.SetFloat("_Mode",3);ghost.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);ghost.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            ghost.SetInt("_ZWrite",0);ghost.DisableKeyword("_ALPHATEST_ON");ghost.EnableKeyword("_ALPHABLEND_ON");ghost.renderQueue=3000;
            // Preserve the original world geometry while exposing the complete connected light network.
            foreach(string name in new[]{"Layer1","Layer2","Layer3"})
            {
                var root=GameObject.Find(name);if(!root)continue;
                foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if(r.GetComponent<TextMesh>()){if(r.enabled){hiddenLabels.Add(r);r.enabled=false;}continue;}
                    if(r.GetComponentInParent<FinalOpticalLink>() || r.GetComponentInParent<FinalItem>())continue;
                    originals[r]=r.sharedMaterials;
                }
            }
            var letterLines = new HashSet<LineRenderer>();
            letterLines.Add(bottom.GetComponent<LineRenderer>());
            letterLines.Add(upper.TimingBeam.GetComponent<LineRenderer>());
            foreach(var link in contacts) letterLines.Add(link.Beam.GetComponent<LineRenderer>());
            foreach(var line in FindObjectsOfType<LineRenderer>())
            {
                if(letterLines.Contains(line)) continue;
                var auxiliary = new EndingLine {Line=line, WasForcedOff=line.forceRenderingOff};
                line.GetPropertyBlock(auxiliary.Original);
                line.GetPropertyBlock(auxiliary.Fading);
                auxiliaryLines.Add(auxiliary);
            }
            UpdateEnding();
        }
        void UpdateEnding()
        {
            float t=Time.unscaledTime-started;
            // Fade together with the existing camera/scenery transition, not at victory detection.
            float auxiliaryAlpha=1f-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.6f)/1.4f));
            foreach(var auxiliary in auxiliaryLines)
            {
                if(!auxiliary.Line) continue;
                auxiliary.Fading.SetColor("_Color",new Color(1,1,1,auxiliaryAlpha));
                auxiliary.Line.SetPropertyBlock(auxiliary.Fading);
                auxiliary.Line.forceRenderingOff=auxiliary.WasForcedOff || auxiliaryAlpha<=0;
            }
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.6f)/6.4f));
            var target=Vector3.Lerp(new Vector3(2,16,-30),center,blend);
            var direction=Vector3.Slerp(new Vector3(-.70f,1.28f,.72f).normalized,readingDirection,blend);
            ending.transform.position=target+direction*120;
            ending.transform.LookAt(target);
            ending.orthographicSize=Mathf.Lerp(34,Mathf.Max(height*.68f,width*.63f/ending.aspect),blend);
            if(t>1 && !faded)
            {
                faded=true;
                foreach(var pair in originals)
                {
                    if(!pair.Key)continue;
                    var mats=new Material[pair.Value.Length];
                    for(int i=0;i<mats.Length;i++) mats[i]=ghost;
                    pair.Key.sharedMaterials=mats;
                }
            }
        }

        void OnDestroy()
        {
            foreach(var auxiliary in auxiliaryLines)
            {
                if(!auxiliary.Line) continue;
                auxiliary.Line.SetPropertyBlock(auxiliary.Original);
                auxiliary.Line.forceRenderingOff=auxiliary.WasForcedOff;
            }
            foreach(var pair in originals)if(pair.Key)pair.Key.sharedMaterials=pair.Value;
            foreach(var label in hiddenLabels)if(label)label.enabled=true;
            if(ending)Destroy(ending.gameObject);
            if(ghost)Destroy(ghost);
        }
    }
}
