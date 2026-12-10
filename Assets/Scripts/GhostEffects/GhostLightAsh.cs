using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdaysMe
{
    // A detached render-only snapshot. The live slot never receives an erosion material or MPB.
    public sealed class GhostLightAsh : MonoBehaviour
    {
        class Surface { public Mesh mesh; public Matrix4x4 matrix; public Color tint; public Vector3[] vertices; public int[] triangles; }
        struct Speck { public Vector3 start, velocity; public float birth, life, angle, phase; public Vector2 size; public Color color; }
        static Material erosion, dustMaterial;
        public static Material RestingMaterial => erosion ? erosion : erosion = new Material(Resources.Load<Shader>("GhostLightErosion")) { hideFlags=HideFlags.HideAndDontSave };
        bool outlineOnly;
        readonly List<MeshRenderer> skins = new List<MeshRenderer>();
        readonly List<Mesh> baked = new List<Mesh>();
        readonly List<Speck> specks = new List<Speck>();
        MaterialPropertyBlock props;
        void Awake() { props = new MaterialPropertyBlock(); }
        ParticleSystem dust;
        ParticleSystem.Particle[] buffer;
        Vector3 hit;
        float age, radius, unitsPerPixel;
        System.Random random = new System.Random();
        float Next(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        public static void DieByLight(Transform source,Vector3 position,Quaternion rotation,Vector3 impact, Renderer[] originals)
        {
            _ = RestingMaterial;
            if (!dustMaterial) {
                dustMaterial=new Material(Resources.Load<Shader>("GhostAshSpeck")) { hideFlags=HideFlags.HideAndDontSave };
                dustMaterial.mainTexture=Resources.Load<Texture2D>("GhostAsh32");
            }
            var root=new GameObject("光蚀余像 · "+source.name); root.transform.SetPositionAndRotation(position,rotation);
            var fx=root.AddComponent<GhostLightAsh>(); fx.Build(source,originals,impact);
        }
        void Build(Transform source,Renderer[] originals,Vector3 impact)
        {
            hit=impact;var surfaces=new List<Surface>(); radius=.01f;
            foreach (var r in originals) {
                if (!r || !r.gameObject.activeInHierarchy || r.GetComponentInParent<BlobShadow>()) continue;
                Mesh mesh=null;
                if(r is SkinnedMeshRenderer skinned) {mesh=new Mesh();skinned.BakeMesh(mesh);baked.Add(mesh);}
                else if(r.TryGetComponent<MeshFilter>(out var filter)) mesh=filter.sharedMesh;
                if(!mesh) continue;
                var node=new GameObject(r.name+" · 光蚀");node.layer=r.gameObject.layer;
                node.transform.SetParent(transform,false);
                node.transform.localPosition=source.InverseTransformPoint(r.transform.position);
                node.transform.localPosition=Vector3.Scale(node.transform.localPosition,source.lossyScale);
                node.transform.localRotation=Quaternion.Inverse(source.rotation)*r.transform.rotation;
                node.transform.localScale=r.transform.lossyScale;
                node.AddComponent<MeshFilter>().sharedMesh=mesh;var skin=node.AddComponent<MeshRenderer>();
                var materials=new Material[mesh.subMeshCount];for(int k=0;k<materials.Length;k++) materials[k]=erosion;
                skin.sharedMaterials=materials;skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;
                var tint=new Color(.615f,.75f,.706f,.65f);
                if(r.sharedMaterial && r.sharedMaterial.HasProperty("_Color")) {tint=r.sharedMaterial.color;tint.a=Mathf.Clamp(tint.a,.42f,.8f);}
                props.Clear();props.SetColor("_BodyColor",tint);skin.SetPropertyBlock(props);skins.Add(skin);
                var s=new Surface {mesh=mesh,matrix=node.transform.localToWorldMatrix,tint=tint};
                if(mesh.isReadable){s.vertices=mesh.vertices;s.triangles=mesh.triangles;}
                surfaces.Add(s);
                var bounds=skin.bounds; var far=Abs(bounds.center-hit)+bounds.extents;radius=Mathf.Max(radius,far.magnitude);
            }
            if(surfaces.Count==0){Destroy(gameObject);return;}
            var ui = MistInterface.Current;
            var camera = ui && ui.hand && ui.hand.ViewCamera && ui.hand.ViewCamera.isActiveAndEnabled
                ? ui.hand.ViewCamera : Camera.main;
            if(!camera || !camera.isActiveAndEnabled) foreach(var c in Camera.allCameras) if(!c.targetTexture && (c.cullingMask & 1<<source.gameObject.layer)!=0) {camera=c;break;}
            unitsPerPixel=camera ? (camera.orthographic?2*camera.orthographicSize:2*Mathf.Max(.1f,Vector3.Dot(hit-camera.transform.position,camera.transform.forward))*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad/2))/Mathf.Max(1,camera.pixelHeight) : .003f;
            BuildDust(surfaces); Draw();
        }
        static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
        static float Frac(float f)=>f-Mathf.Floor(f);
        static float Hash(Vector3 v){v*=.1031f;v=new Vector3(Frac(v.x),Frac(v.y),Frac(v.z));v+=Vector3.one*Vector3.Dot(v,new Vector3(v.y,v.z,v.x)+Vector3.one*33.33f);return Frac((v.x+v.y)*v.z);}
        static float Noise(Vector3 p){var a=new Vector3(Mathf.Floor(p.x),Mathf.Floor(p.y),Mathf.Floor(p.z));var f=p-a; f=new Vector3(Mathf.SmoothStep(0,1,f.x),Mathf.SmoothStep(0,1,f.y),Mathf.SmoothStep(0,1,f.z));
            float layer(float z){var b=a+Vector3.forward*z;return Mathf.Lerp(Mathf.Lerp(Hash(b),Hash(b+Vector3.right),f.x),Mathf.Lerp(Hash(b+Vector3.up),Hash(b+Vector3.up+Vector3.right),f.x),f.y);}return Mathf.Lerp(layer(0),layer(1),f.z);}
        float Front(Vector3 p){float d=Mathf.Clamp01(Vector3.Distance(p,hit)/radius);return Mathf.Clamp01(.45f*d+.55f*(1-.6f*Noise(p*6)-.4f*Noise(p*19))*Mathf.SmoothStep(0,1,d/.35f));}
        Vector3 Sample(Surface s){if(s.triangles!=null && s.triangles.Length>=3){int i=random.Next(s.triangles.Length/3)*3;float u=Next(0,1),v=Next(0,1);if(u+v>1){u=1-u;v=1-v;}var a=s.vertices[s.triangles[i]];return s.matrix.MultiplyPoint3x4(a+u*(s.vertices[s.triangles[i+1]]-a)+v*(s.vertices[s.triangles[i+2]]-a));}
            // A GPU-only imported mesh has no CPU triangles. Use the nearest point on its bounds.
            var b=s.mesh.bounds; var pt=new Vector3(Next(-1,1),Next(-1,1),Next(-1,1));pt[random.Next(3)]=random.Next(2)==0?-1:1;return s.matrix.MultiplyPoint3x4(b.center+Vector3.Scale(pt,b.extents));}
        void BuildDust(List<Surface> surfaces){
            dust=gameObject.AddComponent<ParticleSystem>();var main=dust.main;main.playOnAwake=false; main.simulationSpace=ParticleSystemSimulationSpace.World; main.startSize3D=true;
            var emission=dust.emission;emission.enabled=false;dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var draw=dust.GetComponent<ParticleSystemRenderer>();draw.sharedMaterial=dustMaterial;draw.minParticleSize=0;draw.maxParticleSize=1;
            int count=random.Next(40,61), sparks=random.Next(3,6);
            for(int i=0;i<count+sparks;i++) { bool spark=i>=count; float level=Next(.04f,.96f),best=float.PositiveInfinity; Vector3 point=Vector3.zero;
                if (!spark)
                {
                    // Pick a point on the advancing dissolve contour, then stagger its emission
                    // to the matching point in the ease-out sweep.
                    for (int sample=0;sample<72;sample++) { var candidate=Sample(surfaces[random.Next(surfaces.Count)]); float error=Mathf.Abs(Front(candidate)-level); if(error<best){best=error;point=candidate;} if(error<.025f)break; }
                }
                else point=Sample(surfaces[random.Next(surfaces.Count)]);
                float size=Next(0,1),tone=Next(0,1);
                specks.Add(new Speck{start=point,birth=spark?.55f:.55f*(1-Mathf.Sqrt(1-Front(point))),life=spark?.3f:Next(.4f,1),angle=Next(-180,180),phase=Next(0,6.28f),
                    velocity=((spark?Vector3.zero:(point-hit).normalized*Next(30,80))+Vector3.up*20)*unitsPerPixel,
                    size=(spark||size<.65f?Vector2.one:size<.9f?new Vector2(2,3):new Vector2(3,5))*unitsPerPixel,
                    color=tone<.7f?new Color32(157,191,180,255):tone<.9f?new Color32(111,138,132,255):new Color32(201,164,106,255)});}
            buffer=new ParticleSystem.Particle[specks.Count];}
        void Update(){if(Time.deltaTime<=0)return;age+=Time.deltaTime;if(age>=1.75f){Destroy(gameObject);return;}Draw();}
        void KeepOnlyOutline()
        {
            // The original body snapshot expires at 0.7s; the thin outline has its own lifetime.
            for (int i = 0; i < skins.Count; i++)
            {
                var body = skins[i];
                var contour = new GameObject("光蚀 · 轮廓");
                contour.layer = body.gameObject.layer;
                contour.transform.SetParent(transform, false);
                contour.transform.localPosition = body.transform.localPosition;
                contour.transform.localRotation = body.transform.localRotation;
                contour.transform.localScale = body.transform.localScale;
                contour.AddComponent<MeshFilter>().sharedMesh = body.GetComponent<MeshFilter>().sharedMesh;
                var renderer = contour.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = body.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                skins[i] = renderer;
                body.enabled = false;
                Destroy(body.gameObject);
            }
            outlineOnly = true;
        }
        void Draw(){
            if (age >= .7f && !outlineOnly) KeepOnlyOutline();
            float t=Mathf.Clamp01(age/.55f);float p=1-(1-t)*(1-t);
            foreach(var skin in skins){skin.GetPropertyBlock(props);props.SetVector("_HitPoint",hit);props.SetFloat("_Radius",radius);props.SetFloat("_P",p);props.SetFloat("_Echo",age<.55f?0:.15f*Mathf.Clamp01(1-(age-.55f)/1.2f));skin.SetPropertyBlock(props);}
            int n=0;foreach(var s in specks){float a=age-s.birth;if(a<0||a>=s.life)continue;float life=a/s.life;var color=s.color;color.a=1-Mathf.InverseLerp(.4f,1,life);
                // A stream-function curl in the x/y plane, integrated along the outward trajectory.
                Vector3 curl=new Vector3(Mathf.Sin(s.phase+8*a)-Mathf.Sin(s.phase),Mathf.Cos(s.phase+6*a)-Mathf.Cos(s.phase),0)*unitsPerPixel*3;
                buffer[n++]=new ParticleSystem.Particle {position=s.start+s.velocity*a+curl,startSize3D=new Vector3(s.size.x,s.size.y,s.size.x),rotation=s.angle+35*a,startColor=color,startLifetime=2,remainingLifetime=2};}
            dust.SetParticles(buffer,n);}
        void OnDestroy(){foreach(var mesh in baked) if(mesh) Destroy(mesh);}
    }
}
