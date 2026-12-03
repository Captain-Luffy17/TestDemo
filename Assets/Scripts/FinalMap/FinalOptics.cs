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
        public override bool CanInteract => base.CanInteract && Available && !InInventory && Socket==null;
        public override string Prompt => "拿起 "+DisplayName;
        public void Configure(string id,FinalItemKind kind,string displayName)
        {
            Id=id; Kind=kind; DisplayName=displayName;
            renderers=GetComponentsInChildren<Renderer>(true); colliders=GetComponentsInChildren<Collider>(true);
            originalScale=transform.localScale; RefreshVisible();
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
            item.transform.SetParent(transform,true);item.transform.position=transform.position+Vector3.up*.2f;item.transform.rotation=transform.rotation;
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
        public static bool TraceBeam(Vector3 start,Vector3 target,Transform ignoreRoot=null,Transform targetRoot=null,float endpointTolerance=.35f)
        {
            Vector3 delta=target-start;float distance=delta.magnitude;
            if(distance<.02f) return true;
            foreach(var hit in Physics.RaycastAll(start,delta/distance,Mathf.Max(0,distance-endpointTolerance),~0,QueryTriggerInteraction.Ignore))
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
