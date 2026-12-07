using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    public enum FinalItemKind { Lamp, Mirror }

    public sealed class FinalItem : FinalInteractable
    {
        public string Id, DisplayName;
        public FinalItemKind Kind;
        public bool Available=true;
        public FinalSocket Socket;
        public bool InInventory;
        Renderer[] renderers;
        Collider[] colliders;
        Vector3 originalScale;
        readonly List<Material> opticalMaterials=new List<Material>();
        void OnDestroy(){foreach(var material in opticalMaterials)if(material)Destroy(material);}
        public override bool CanInteract => base.CanInteract && Available && !InInventory && Socket==null;
        public override string Prompt => "拿起 "+DisplayName;
        public void Configure(string id,FinalItemKind kind,string displayName)
        {
            Id=id; Kind=kind; DisplayName=displayName;
            renderers=GetComponentsInChildren<Renderer>(true); colliders=GetComponentsInChildren<Collider>(true);
            originalScale=transform.localScale;
            foreach(var renderer in renderers){
                if(!renderer.name.StartsWith("P03_001")&&!renderer.name.StartsWith("P01_004"))continue;
                var surface=new Material(renderer.sharedMaterial);opticalMaterials.Add(surface);renderer.sharedMaterial=surface;
                surface.EnableKeyword("_EMISSION");surface.SetTexture("_EmissionMap",null);
                surface.SetColor("_EmissionColor",kind==FinalItemKind.Mirror?new Color(.12f,.17f,.18f):new Color(.4f,.32f,.13f));
                if(kind==FinalItemKind.Mirror){surface.color=new Color(.65f,.78f,.8f);surface.SetFloat("_Metallic",.65f);surface.SetFloat("_Glossiness",.95f);}
            }
            RefreshVisible();
        }
        public void SetAvailable(bool value) {Available=value; RefreshVisible();}
        public override void Interact(FinalPlayerRig player) {Take();}
        public void Take()
        {
            var player=FinalPlayerRig.Instance;
            if(!Available || InInventory || player==null) return;
            if(Socket) {Socket.Remove();return;}
            InInventory=true;
            if(!player.Inventory.Contains(this)) player.Inventory.Add(this);
            player.SelectedItemIndex=player.Inventory.IndexOf(this);
            RefreshVisible(); player.Notify("已携带 "+DisplayName+"；在对应放置台按 E 安装。");
        }
        public void RefreshVisible()
        {
            if(renderers==null) renderers=GetComponentsInChildren<Renderer>(true);
            if(colliders==null) colliders=GetComponentsInChildren<Collider>(true);
            foreach(var r in renderers) if(r) r.enabled=Available&&!InInventory;
            foreach(var c in colliders) if(c) c.enabled=Available&&!InInventory&&Socket==null;
        }
    }

    public sealed class FinalSocket : FinalInteractable
    {
        public string Id,DisplayName,RequiredItemId,LockedHint="此装置尚未解锁。";
        public FinalItemKind AcceptedKind;
        public FinalItem Installed;
        public bool Unlocked=true;
        public Func<bool> CanInstall;
        public event Action Changed;
        Transform oldParent;
        Vector3 oldScale;
        Vector3 opticalPoint, opticalNormal;
        bool hasOpticalPose;
        Transform supportPost, emptyMount;
        Material mountMaterial;
        public Vector3 OpticalPoint => opticalPoint;
        public override Vector3 InteractionPoint => hasOpticalPose ? opticalPoint : transform.position;
        public Vector3 OpticalNormal => opticalNormal;
        public void SetOpticalPose(Vector3 point,Vector3 normal)
        {
            opticalPoint=point;opticalNormal=normal;hasOpticalPose=true;
            if(Installed) ApplyOpticalPose();
            UpdateMountVisual();
        }
        void ApplyOpticalPose()
        {
            var item=Installed;
            // Keep a world-space pose without inheriting the nonuniform socket scale.
            item.transform.rotation=Quaternion.LookRotation(opticalNormal,Mathf.Abs(Vector3.Dot(opticalNormal,Vector3.up))>.98f?Vector3.forward:Vector3.up);
            var local=item.Kind==FinalItemKind.Lamp?FinalOpticalMounts.LampMouth:FinalOpticalMounts.MirrorFace;
            item.transform.position=opticalPoint-item.transform.TransformVector(local);
            FinalOpticalMounts.Contact(item.transform,"Optical contact",local);
        }
        void UpdateMountVisual()
        {
            if(!supportPost){
                var post=GameObject.CreatePrimitive(PrimitiveType.Cylinder);post.name="Optical mounting adapter";
                post.GetComponent<Collider>().enabled=false;Destroy(post.GetComponent<Collider>());supportPost=post.transform;supportPost.SetParent(transform,true);
                mountMaterial=new Material(Shader.Find("Standard"));mountMaterial.color=new Color(.24f,.26f,.25f);post.GetComponent<Renderer>().sharedMaterial=mountMaterial;
                var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);marker.name="Empty optical mount";
                marker.GetComponent<Collider>().enabled=false;Destroy(marker.GetComponent<Collider>());emptyMount=marker.transform;emptyMount.SetParent(transform,true);marker.GetComponent<Renderer>().sharedMaterial=mountMaterial;
            }
            Vector3 a=transform.position+Vector3.up*.16f;
            Vector3 b=Installed?(Installed.Kind==FinalItemKind.Mirror?Installed.transform.TransformPoint(new Vector3(-.03597f,-.24f,.02143f)):Installed.transform.position-Vector3.up*.1f):opticalPoint-Vector3.up*.05f;
            // Solve the cylinder endpoints in its parent's space: a tilted child under
            // a nonuniform socket scale otherwise misses the mirror stem through shear.
            Vector3 localA=transform.InverseTransformPoint(a),localB=transform.InverseTransformPoint(b);
            supportPost.localPosition=(localA+localB)*.5f;
            supportPost.localRotation=Quaternion.FromToRotation(Vector3.up,localB-localA);
            supportPost.localScale=Vector3.one;var scale=supportPost.lossyScale;
            supportPost.localScale=new Vector3(.055f/Mathf.Abs(scale.x),Vector3.Distance(localA,localB)*.5f,.055f/Mathf.Abs(scale.z));
            emptyMount.position=opticalPoint;emptyMount.up=opticalNormal;emptyMount.localScale=Vector3.one;scale=emptyMount.lossyScale;
            emptyMount.localScale=new Vector3(.12f/Mathf.Abs(scale.x),.018f/Mathf.Abs(scale.y),.12f/Mathf.Abs(scale.z));
            emptyMount.gameObject.SetActive(!Installed);
        }
        void OnDestroy(){if(mountMaterial)Destroy(mountMaterial);}

        public override string Prompt => Installed ? "取下 "+Installed.DisplayName+" · "+DisplayName : "安装 "+(AcceptedKind==FinalItemKind.Lamp?"手电筒":"镜子")+" · "+DisplayName;
        public void Configure(string id,FinalItemKind kind,string displayName,string requiredId=null)
        {Id=id;AcceptedKind=kind;DisplayName=displayName;RequiredItemId=requiredId;}
        public bool Accepts(FinalItem item) => item && item.Kind==AcceptedKind && (string.IsNullOrEmpty(RequiredItemId)||item.Id==RequiredItemId);
        public override void Interact(FinalPlayerRig player)
        {
            if(Installed) {Remove();return;}
            if(!Unlocked || (CanInstall!=null&&!CanInstall())) {player.Notify(LockedHint);return;}
            FinalItem candidate=Accepts(player.SelectedItem)?player.SelectedItem:null;
            if(!candidate) foreach(var item in player.Inventory) if(Accepts(item)) {candidate=item;break;}
            if(!candidate) {player.Notify("需要携带对应的"+(AcceptedKind==FinalItemKind.Lamp?"手电筒":"镜子")+"。" );return;}
            TryInstall(candidate);
        }
        public bool TryInstall(FinalItem item)
        {
            if(Installed || !Unlocked || (CanInstall!=null&&!CanInstall()) || !Accepts(item) || !item.InInventory) return false;
            var player=FinalPlayerRig.Instance;
            if(!player || !player.Inventory.Contains(item)) return false;
            oldParent=item.transform.parent; oldScale=item.transform.localScale;
            player.Inventory.Remove(item);player.SelectedItemIndex=Mathf.Clamp(player.SelectedItemIndex,0,Mathf.Max(0,player.Inventory.Count-1));
            Installed=item;item.InInventory=false;item.Socket=this;
            // Preserve original world scale: mounts in the map may have strongly nonuniform scale.
            item.transform.SetParent(null,true);
            if(hasOpticalPose) ApplyOpticalPose();
            else {item.transform.position=transform.position+Vector3.up*.2f;item.transform.rotation=transform.rotation;}
            item.RefreshVisible(); Changed?.Invoke();player.Notify("已安装 "+item.DisplayName+" → "+DisplayName);return true;
        }
        public FinalItem Remove()
        {
            if(!Installed || !FinalPlayerRig.Instance) return null;
            
            var item=Installed; Installed=null;item.Socket=null;item.transform.SetParent(oldParent,true);item.transform.localScale=oldScale;
            item.InInventory=true;
            var player=FinalPlayerRig.Instance;
            if(!player.Inventory.Contains(item)) player.Inventory.Add(item);
            player.SelectedItemIndex=player.Inventory.IndexOf(item);item.RefreshVisible();Changed?.Invoke();player.Notify("已取回 "+item.DisplayName);return item;
        }
    }

    public static class FinalOptics
    {
        private static readonly int PuzzleCollisionMask = ~LayerMask.GetMask("Reservoir Exterior");

        public static bool TraceBeam(Vector3 start,Vector3 target,Transform ignoreRoot=null,Transform targetRoot=null,float endpointTolerance=.35f)
        {
            Vector3 delta=target-start;float distance=delta.magnitude;
            if(distance<.02f) return true;
            foreach(var hit in Physics.RaycastAll(start,delta/distance,Mathf.Max(0,distance-endpointTolerance),PuzzleCollisionMask,QueryTriggerInteraction.Ignore))
            {
                var t=hit.transform;
                if(ignoreRoot&&(t==ignoreRoot||t.IsChildOf(ignoreRoot))) continue;
                if(targetRoot&&(t==targetRoot||t.IsChildOf(targetRoot))) continue;
                if(hit.collider.GetComponentInParent<FinalItem>() || hit.collider.GetComponentInParent<FinalPlayerRig>() || hit.collider.GetComponentInParent<FinalEcho>()) continue;
                return false;
            }
            return true;
        }
        public static void BurnEchoes(Vector3 start,Vector3 end,float radius=.32f)
        {
            if(!FinalPlayerEchoes.Instance) return;
            Vector3 delta=end-start;float length=delta.sqrMagnitude;
            foreach(var echo in FinalPlayerEchoes.Instance.Echoes)
            {
                if(!echo || !echo.Active) continue;
                // Capsule axis gives a fair hit volume without adding a physical ghost collider.
                for(int i=0;i<=4;i++)
                {
                    Vector3 p=echo.Feet+Vector3.up*(.15f+i*.38f);
                    float t=length>.0001f ? Mathf.Clamp01(Vector3.Dot(p-start,delta)/length):0;
                    if((p-(start+delta*t)).sqrMagnitude<=radius*radius) {echo.Dissolve();break;}
                }
            }
        }
    }
    public sealed class FinalBeam : MonoBehaviour
    {
        public bool Lit {get;private set;}
        public Vector3 StartPoint {get;private set;}
        public Vector3 EndPoint {get;private set;}
        LineRenderer line;
        Material material;
        public void SetPath(Vector3 start,Vector3 end,bool enabled,Color color)
        {
            if(!line)
            {
                line=gameObject.AddComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=2;
                line.startWidth=.045f;line.endWidth=.045f;
                material=new Material(Shader.Find("Sprites/Default"));line.sharedMaterial=material;
                line.numCapVertices=4;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Lit=enabled;StartPoint=start;EndPoint=end;line.enabled=enabled;
            if(!enabled) return;
            line.SetPosition(0,start);line.SetPosition(1,end);line.startColor=color;line.endColor=color;
            FinalOptics.BurnEchoes(start,end);
        }
        void OnDestroy() {if(material) Destroy(material);}
    }
}
