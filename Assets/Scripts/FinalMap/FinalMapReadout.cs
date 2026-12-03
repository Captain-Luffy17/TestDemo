using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdaysMe.FinalMap
{
    // The readout is a permanent light-guide sculpture, fed by the three solved circuits.
    // Its E base remains the real first-floor beam; the other strokes have visible relay nodes.
    public sealed class FinalMapReadout : MonoBehaviour
    {
        sealed class Guide
        {
            public LineRenderer light;
            public Vector3[] points;
            public int circuit;
            public Color color;
            public bool feeder;
            public LineRenderer rail;
            public Transform sourceNode;
        }
        FinalFloorOne lower;
        FinalUpperLevels upper;
        FinalBeam bottom;
        Material filament, metal, ghost;
        Camera ending;
        readonly List<Guide> guides = new List<Guide>();
        readonly List<GameObject> owned = new List<GameObject>();
        readonly List<Renderer> hiddenLabels = new List<Renderer>();
        FinalBeam[] sourceBeams;
        readonly List<LineRenderer> peripheralLines=new List<LineRenderer>();
        bool inCloseUp;
        readonly Dictionary<Renderer,Material[]> originals = new Dictionary<Renderer,Material[]>();
        bool shown, built, faded;
        float started;
        Vector3 center, overviewCenter, readingDirection;
        float height, width;
        public bool Visible => shown;
        public bool PresentationComplete => shown && Time.unscaledTime-started>=10f;
        public bool HasLiveCrown => upper.TimingBeam.Lit && upper.TimingBeam.EndPoint.x>upper.TimingBeam.StartPoint.x && Mathf.Abs(upper.TimingBeam.EndPoint.y-upper.TimingBeam.StartPoint.y)<.001f;
        public bool HasStraightBase => bottom && bottom.Lit && Mathf.Abs(bottom.EndPoint.y-bottom.StartPoint.y)<.001f && Mathf.Abs(bottom.EndPoint.z-bottom.StartPoint.z)<.001f && (bottom.EndPoint-bottom.StartPoint).sqrMagnitude>4f;

        public void Configure(FinalFloorOne first, FinalUpperLevels last)
        {
            lower=first; upper=last;
            bottom=first.transform.Find("E bottom STRAIGHT").GetComponent<FinalBeam>();
            filament=new Material(Shader.Find("Sprites/Default"));
            metal=new Material(Shader.Find("Standard")); metal.color=new Color(.15f,.20f,.23f);metal.SetFloat("_Metallic",.7f);
        }
        void LateUpdate()
        {
            if(!built && bottom && (bottom.EndPoint-bottom.StartPoint).sqrMagnitude>4f && upper.TimingBeam.EndPoint.y>bottom.StartPoint.y) Build();
            if(!built) return;
            if(!shown && upper.Completed && lower.FinalSupplyLit && HasStraightBase) BeginEnding();
            foreach(var guide in guides)
            {
                bool powered=guide.circuit==0 ? lower.FinalSupplyLit : guide.circuit==1 ? upper.MirrorCircuitLit : upper.FinalGateLit;
                // Completion records the successful alignment. The finite replay may then finish.
                if (guide.feeder && guide.circuit==2 && (!shown || Time.unscaledTime-started<.05f))
                {
                    guide.points[0]=upper.MovingReceiver.position+Vector3.up*.4f;
                    guide.points[1].z=guide.points[0].z;
                    guide.rail.SetPositions(guide.points);
                    guide.sourceNode.position=guide.points[0];
                }
                // The reveal changes viewpoint. Lit segments must remain lit across the exit trigger.
                Reveal(guide,shown || powered ? 1f : 0f);
                float brightness=shown && guide.feeder ? Mathf.Lerp(1,.13f,Mathf.Clamp01((Time.unscaledTime-started-6.5f)/2)) : 1;
                Color lit=guide.color;lit.a*=brightness;guide.light.startColor=guide.light.endColor=lit;
            }
            if(shown) UpdateEnding();
        }
        void Build()
        {
            Vector3 e=bottom.StartPoint.x<bottom.EndPoint.x?bottom.StartPoint:bottom.EndPoint;
            // Look along the horizontal offset between the real lamps. Their two
            // left ends line up on screen even though they are two floors apart.
            Vector3 crown=upper.TimingBeam.StartPoint;
            Vector3 along=Vector3.ProjectOnPlane(crown-e,Vector3.up).normalized;
            readingDirection=(along+Vector3.up*.20f).normalized;
            Vector3 screenRight=Vector3.Cross(Vector3.up,-readingDirection).normalized;
            Vector3 screenUp=Vector3.Cross(-readingDirection,screenRight);
            width=Mathf.Abs(Vector3.Dot(bottom.EndPoint-bottom.StartPoint,screenRight));
            height=Vector3.Dot(crown-e,screenUp);
            Vector3 right=screenRight*width, up=screenUp*height;
            Vector3 m=e-right*1.35f;
            center=e+up*.5f-right*.175f;
            overviewCenter=new Vector3(2,16,-30);
            Color gold=new Color(1,.76f,.30f), blue=new Color(.35f,.83f,1), white=new Color(.8f,.96f,1);
            // Conduits start at the same receivers that open the three final doors.
            Vector3 first=upper.FirstDoorReceiver.position+Vector3.up*.4f;
            Vector3 mirror=upper.HighMirrorSocket.transform.position+Vector3.up*1.15f;
            Vector3 timed=upper.MovingReceiver.position+Vector3.up*.4f;
            AddGuide("01 receiver → E spine",0,gold,.065f,first,new Vector3(e.x,first.y,first.z),new Vector3(e.x,first.y,e.z),e);
            AddGuide("E riser to timing lamp",0,gold,.14f,e,crown);
            AddGuide("02 high mirror → M",1,blue,.065f,mirror,new Vector3(m.x,mirror.y,mirror.z),new Vector3(m.x,mirror.y,m.z),m);
            AddGuide("M mirror crown",1,blue,.14f,m,m+up,m+up*.43f+right*.5f,m+up+right,m+right);
            Vector3 middle=Vector3.Lerp(e,crown,.5f);
            AddGuide("03 stopped receiver → E middle",2,white,.065f,timed,new Vector3(e.x+width*1.15f,timed.y,timed.z),new Vector3(e.x+width*1.15f,middle.y,middle.z),middle+right*.82f);
            AddGuide("E middle",2,white,.14f,middle+right*.82f,middle);
            // Dark guide rails and mirrors are visible before power reaches them.
            Node("E bottom receiver",e); Node("E bottom source",bottom.StartPoint==e?bottom.EndPoint:bottom.StartPoint);
            built=true;
        }
        void AddGuide(string title,int circuit,Color color,float thickness,params Vector3[] points)
        {
            var rail=Line(title+" / metal guide",new Color(.14f,.20f,.22f,1),thickness*2.1f,points);
            rail.shadowCastingMode=ShadowCastingMode.Off;
            var light=Line(title+" / carried light",color,thickness,points);
            light.sortingOrder=3;
            var guide=new Guide{light=light,rail=rail,points=points,circuit=circuit,color=color,feeder=thickness<.1f};
            guides.Add(guide);
            guide.sourceNode=Node(title+" source",points[0]);
            for(int i=1;i<points.Length;i++)Node(title+" relay "+i,points[i]);
        }
        Transform Node(string name,Vector3 position)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(transform,true);
            go.transform.position=position;go.transform.localScale=Vector3.one*.24f;
            go.transform.rotation=Quaternion.Euler(0,0,45);Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial=metal;owned.Add(go);return go.transform;
        }
        LineRenderer Line(string title,Color color,float thickness,Vector3[] points)
        {
            var go=new GameObject(title);go.transform.SetParent(transform,true);owned.Add(go);
            var line=go.AddComponent<LineRenderer>();line.sharedMaterial=filament;line.useWorldSpace=true;
            line.startColor=line.endColor=color;line.startWidth=line.endWidth=thickness;line.numCapVertices=4;
            line.positionCount=points.Length;line.SetPositions(points);line.shadowCastingMode=ShadowCastingMode.Off;return line;
        }
        static void Reveal(Guide guide,float amount)
        {
            guide.light.enabled=amount>0;if(amount<=0)return;
            float total=0;for(int i=1;i<guide.points.Length;i++)total+=Vector3.Distance(guide.points[i-1],guide.points[i]);
            float remaining=total*amount;
            guide.light.positionCount=guide.points.Length;
            guide.light.SetPosition(0,guide.points[0]);
            for(int i=1;i<guide.points.Length;i++)
            {
                float length=Vector3.Distance(guide.points[i-1],guide.points[i]);
                if(remaining>=length){guide.light.SetPosition(i,guide.points[i]);remaining-=length;}
                else {guide.light.SetPosition(i, Vector3.Lerp(guide.points[i-1],guide.points[i],length>.001f?remaining/length:1));guide.light.positionCount=i+1;break;}
            }

        }
        void BeginEnding()
        {
            shown=true;started=Time.unscaledTime;sourceBeams=FindObjectsOfType<FinalBeam>();
            foreach (var line in FindObjectsOfType<LineRenderer>())
            {
                if (line.gameObject!=bottom.gameObject && line.gameObject!=upper.TimingBeam.gameObject && !owned.Contains(line.gameObject) && !line.forceRenderingOff)
                    peripheralLines.Add(line);
            }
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
                    if(owned.Contains(r.gameObject)||r.GetComponentInParent<FinalItem>())continue;
                    originals[r]=r.sharedMaterials;
                }
            }
            UpdateEnding();
        }
        void UpdateEnding()
        {
            float t=Time.unscaledTime-started;
            if(t>=8.5f && !inCloseUp)
            {
                inCloseUp=true;
                foreach(var line in peripheralLines) if(line) line.forceRenderingOff=true;
            }
            float beamAlpha=Mathf.Lerp(1,.13f,Mathf.Clamp01((t-6.5f)/2));
            foreach(var beam in sourceBeams)
            {
                var line=beam.GetComponent<LineRenderer>();if(!line)continue;
                if(beam==bottom || beam==upper.TimingBeam){line.startWidth=line.endWidth=Mathf.Lerp(.045f,.14f,Mathf.Clamp01((t-4f)/2));continue;}
                Color color=line.startColor;color.a=beamAlpha;line.startColor=line.endColor=color;
            }
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.5f)/5.5f));
            Vector3 target=Vector3.Lerp(overviewCenter,center,blend);
            Vector3 direction=Vector3.Slerp(new Vector3(-.70f,1.28f,.72f).normalized,readingDirection,blend);
            ending.transform.position=target+direction*125;ending.transform.LookAt(target);
            float finalSize=Mathf.Max(height*.68f,width*1.42f/Mathf.Max(.4f,ending.aspect));
            ending.orthographicSize=Mathf.Lerp(31,finalSize,blend);
            if(t>1.5f && !faded)
            {
                faded=true;
                foreach(var pair in originals)
                {
                    if(!pair.Key)continue;var mats=new Material[pair.Value.Length];for(int i=0;i<mats.Length;i++)mats[i]=ghost;pair.Key.sharedMaterials=mats;
                }
            }
        }
#if UNITY_EDITOR
        public void SaveFrame(string path)
        {
            if(!ending||!Visible)throw new System.InvalidOperationException("Ending camera not ready");
            var target=RenderTexture.GetTemporary(1280,720,24);var previous=RenderTexture.active;
            var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try{ending.targetTexture=target;ending.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();System.IO.File.WriteAllBytes(path,pixels.EncodeToPNG());}
            finally{ending.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);Destroy(pixels);}
        }
#endif
        void OnDestroy()
        {
            foreach(var pair in originals)if(pair.Key)pair.Key.sharedMaterials=pair.Value;
            foreach(var line in peripheralLines)if(line)line.forceRenderingOff=false;
            foreach(var label in hiddenLabels)if(label)label.enabled=true;
            foreach(var go in owned)if(go)Destroy(go);
            if(ending)Destroy(ending.gameObject);if(filament)Destroy(filament);if(metal)Destroy(metal);if(ghost)Destroy(ghost);
        }
    }
}
