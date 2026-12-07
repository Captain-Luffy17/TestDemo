using System;
using UnityEngine;
#if UNITY_6000_0_OR_NEWER
using PhysicMaterial = UnityEngine.PhysicsMaterial;
using PhysicMaterialCombine = UnityEngine.PhysicsMaterialCombine;
#endif

namespace YesterdaysMe.FinalMap
{
    /// <summary>Layer1's two visits use the same physical props and light paths. Bindings refer to the
    /// team's TestFinalScene hierarchy; missing mechanics are added to those models at startup.</summary>
    public sealed class FinalFloorOne : MonoBehaviour
    {
        public static FinalFloorOne Instance { get; private set; }
        public bool FinalSupplyLit { get; private set; }
        public bool LiftAndMirrorPowered => liftContact.Beam.Lit && mirrorContact.Beam.Lit;
        public bool EBottomLit { get; private set; }
        public bool DarkPassageOpen => darkBridge && darkBridge.Open;
        public bool BoxBlockingRight { get; private set; }
        public bool FirstMirrorSolved { get; private set; }
        public Transform LeftLift, RightLift, BridgeButton;
        public FinalSocket BridgeSocket, FinalSocket, DarkSocket, LiftSocket, MirrorSocket;
        public FinalItem PrimaryLamp, BridgeLamp, ExtraLamp, MirrorItem;
        public FinalFloorOneMotion LeftMotion, RightMotion;
        public FinalFloorOneBridge CrossingBridge;
        public Vector3 SpawnFeet => new Vector3(2, 4.75f, 1);
        public Vector3 RightLiftTop => RightMotion ? RightMotion.Top : new Vector3(14.29f,11.3f,-17.75f);
        public Bounds ButtonBounds { get; private set; }
        Transform root, crate, liftReceiver, bottomReceiver, darkReceiver, finalTarget, mirrorTarget;
        FinalBeam liftBeam, mirrorBeam, bottomBeam, darkBeam, finalBeam;
        FinalFloorOneBridge darkBridge;
        FinalOpticalLink liftContact, mirrorContact, returnContact;
        bool ready;
        GameObject bridgeBarrier;
        float nextHint;
        readonly Color gold = new Color(1f,.78f,.34f);
        readonly Color cyan = new Color(.4f,.82f,1f);

        public void Initialize()
        {
            if (ready) return;
            Instance = this;
            root = Require("Layer1");
            LeftLift = Require("Layer1/UpPlate"); RightLift = Require("Layer1/UpPlate2");
            BridgeButton = Require("Layer1/Button&Bridge/Button");
            crate = Require("Layer1/Box");
            liftReceiver = Require("Layer1/LigherReceiper");
            bottomReceiver = Require("Layer1/LigherReceiper 2");
            darkReceiver = Require("Layer1/LigherReceiper 2 (1)");
            finalTarget = Find("Layer3/LigherReceiper");
            Transform high = Require("Layer1/MirrorPlace (1)");
            // The supplied model put this socket 22m above its base. A 5.5m service lift places
            // the mirror within reach and gives enough height for the designed leap across the gap.
            high.position = new Vector3(15.15f,10.47f,-4.25f);
            // Put the reflective surface above the rider eye so the silver front is visible from the lift.
            liftReceiver.position = new Vector3(15.15f,12.8f,-4.25f);
            high.rotation = Quaternion.Euler(0,180,0);
            MakeSolid("High mirror support column",new Vector3(15.8f,7.48f,-4.25f),new Vector3(.16f,5.72f,.16f),root);
            MakeSolid("High mirror cantilever bracket",new Vector3(15.45f,10.32f,-4.25f),new Vector3(.75f,.14f,.60f),root);
            MirrorSocket = Socket(high,"L1-M1",FinalItemKind.Mirror,"高处转向镜座","L1-mirror");
            LiftSocket = Socket(Require("Layer1/LighterPlace"),"L1-S1",FinalItemKind.Lamp,"左升降台供光","L1-primary");
            Transform bottomMount=Require("Layer1/LighterPlace 2");
            bottomMount.position=new Vector3(-7.71105f,4.99284f,-4.25f);
            bottomMount.rotation=Quaternion.Euler(0,90,0);
            BridgeSocket=Socket(bottomMount,"L1-S2",FinalItemKind.Lamp,"E 底横 · 光会消除桥板残影","L1-bottom");
            DarkSocket=Socket(Require("Layer1/LighterPlace 2 (1)"),"L1-S3",FinalItemKind.Lamp,"暗道临时供光","L1-extra");
            FinalSocket=Socket(Require("Layer1/LighterPlace 2 (2)"),"L1-S4",FinalItemKind.Lamp,"最终上层供光","L1-extra");
            FinalSocket.transform.position=new Vector3(FinalSocket.transform.position.x,6.95f,FinalSocket.transform.position.z);
            PrimaryLamp=Item(Require("Layer1/Lighter"),"L1-primary",FinalItemKind.Lamp,"一层升降灯");
            MirrorItem=Item(Require("Layer1/Mirror"),"L1-mirror",FinalItemKind.Mirror,"一层转向镜");
            BridgeLamp=CloneItem(PrimaryLamp.transform,new Vector3(8.3f,5.05f,-13.5f),"L1-bottom","E 底横灯");
            BridgeLamp.SetAvailable(false);
            ExtraLamp=CloneItem(PrimaryLamp.transform,new Vector3(-5.8f,5.05f,-12.2f),"L1-extra","暗道／最终供光灯");
            mirrorTarget=Marker("L1 high mirror receiver",new Vector3(14.28895f,11.4f,-17.75f));
            AddIndicator(mirrorTarget,liftReceiver.position);
            EnsureDeck(LeftLift,new Vector3(2.6f,.28f,2.6f));
            EnsureDeck(RightLift,new Vector3(2.6f,.28f,2.6f));
            LeftMotion=LeftLift.gameObject.AddComponent<FinalFloorOneMotion>();
            LeftMotion.Configure(LeftLift.position, new Vector3(LeftLift.position.x,10.25f,LeftLift.position.z));
            LeftMotion.Cycle=true; LeftMotion.Speed=2.4f; LeftMotion.Dwell=6f;
            RightMotion=RightLift.gameObject.AddComponent<FinalFloorOneMotion>();
            RightMotion.Configure(RightLift.position,new Vector3(RightLift.position.x,11.18f,RightLift.position.z));
            SetupCrate();
            var ramp=MakeSolid("Box loading ramp",new Vector3(11.75f,4.61f,-17.75f),new Vector3(2.6f,.18f,1.8f),root);
            ramp.transform.rotation=Quaternion.Euler(0,0,8);
            Transform bridge=Require("Layer1/Button&Bridge/Bridge");
            // Keep the existing retractable bridge art and add its continuous walking collision.
            var bridgeDeck=new GameObject("Bridge walking surface");bridgeDeck.transform.SetParent(bridge,true);
            bridgeDeck.transform.position=new Vector3(-7.71105f,4.65f,-6.9f);bridgeDeck.transform.rotation=Quaternion.identity;
            var bridgeBox=bridgeDeck.AddComponent<BoxCollider>();bridgeBox.size=new Vector3(2.4f,.3f,5.5f);
            CrossingBridge=bridge.gameObject.AddComponent<FinalFloorOneBridge>();
            CrossingBridge.Configure(bridge,new Bounds(new Vector3(-7.71f,5.35f,-6.9f),new Vector3(3,2.2f,6)));
            ButtonBounds=new Bounds(BridgeButton.position+Vector3.up*.35f,new Vector3(1.5f,1.1f,1.5f));
            SetupDarkPassage();
            SetupRiverRail();
            liftBeam=Beam("L1 source to high receiver"); mirrorBeam=Beam("L1 mirror relay");
            bottomBeam=Beam("E bottom STRAIGHT"); darkBeam=Beam("L1 dark passage beam"); finalBeam=Beam("L1 final supply");
            Label(BridgeButton,"01 录制踩板 → 回放后过桥",1.5f);
            Label(crate,"02 先将箱子推上右升降台",1.4f);
            Label(LiftSocket.transform,"03 升降灯：左台循环往返",1.3f);
            Label(BridgeSocket.transform,"04 直线光路：封桥／启动右台",1.3f);
            Label(DarkSocket.transform,"05 暗道：漏推箱子可从此绕回",1.3f);
            Label(FinalSocket.transform,"06 回访：把暗道灯运到这里",1.3f);
            liftContact=FinalOpticalLink.Mount(root,"Lift motor",new Vector3(-21.495f,4.436f,-2),new Vector3(-20.175f,17.400f,-10));
            mirrorContact=FinalOpticalLink.Mount(root,"Mirror latch",new Vector3(-9.300f,18.251f,-12),new Vector3(-8.145f,8.740f,-19));
            returnContact=FinalOpticalLink.Mount(root,"Return supply",new Vector3(-6.432f,7.235f,-12),new Vector3(-.493f,26.647f,-48));
            ready=true;
        }
        public void SetFinalTarget(Transform target) { finalTarget=target; }
        void Update() { if(ready) TickMechanisms(Time.deltaTime); }
        public void TickMechanisms(float dt)
        {
            if(!ready) return;
            Vector3 liftStart=LiftSocket.transform.position+Vector3.up*.6f;
            Vector3 liftEnd=liftReceiver.position;
            FinalOpticalMounts.Lamp(LiftSocket,liftStart,liftEnd);
            FinalOpticalMounts.Receiver(liftReceiver,liftEnd+(liftStart-liftEnd).normalized*.85f,liftStart);
            bool leftPower=Lit(LiftSocket,liftStart,liftEnd,liftReceiver);
            FinalOpticalMounts.Feedback(liftReceiver,leftPower);
            liftBeam.SetPath(liftStart,liftEnd,leftPower,gold);
            leftPower=liftContact.Transmit(leftPower,gold);
            LeftMotion.WantRaised=leftPower;
            Vector3 reflectStart=liftEnd;
            FinalOpticalMounts.Mirror(MirrorSocket,reflectStart,liftStart,mirrorTarget.position);
            bool mirrorLit=leftPower && MirrorSocket.Installed && FinalOptics.TraceBeam(reflectStart,mirrorTarget.position,MirrorSocket.transform,mirrorTarget);
            mirrorBeam.SetPath(reflectStart,mirrorTarget.position,mirrorLit,gold);
            mirrorLit=mirrorContact.Transmit(mirrorLit,gold);
            if(mirrorLit&&!FirstMirrorSolved) {FirstMirrorSolved=true;BridgeLamp.SetAvailable(true);FinalPlayerRig.Instance.Notify("高处镜子接通：右岸出现了 E 底横灯。左台会返回，错过可等下一轮。");}
            // Both endpoints intentionally share exactly Y/Z. Never insert a turning mirror in this E stroke.
            Vector3 bstart=new Vector3(BridgeSocket.transform.position.x,5.45f,-4.25f);
            Vector3 bend=new Vector3(bottomReceiver.position.x,5.45f,-4.25f);
            FinalOpticalMounts.Lamp(BridgeSocket,bstart,bend);
            FinalOpticalMounts.Receiver(bottomReceiver,bend,bstart);
            EBottomLit=Lit(BridgeSocket,bstart,bend,bottomReceiver);
            FinalOpticalMounts.Feedback(bottomReceiver,EBottomLit);
            bottomBeam.SetPath(bstart,bend,EBottomLit,gold);
            // Burn happens before occupancy, so an illuminated replay cannot hold the bridge this frame.
            CrossingBridge.RequestedOpen=FinalPlayerEchoes.Occupies(ButtonBounds);
            CrossingBridge.Step(dt);
            if(bridgeBarrier) bridgeBarrier.SetActive(!CrossingBridge.Open);
            BoxBlockingRight=Mathf.Abs(crate.position.x-RightMotion.Bottom.x)<1.65f && Mathf.Abs(crate.position.z-RightMotion.Bottom.z)<1.65f && crate.position.y<RightMotion.Bottom.y+1.7f;
            RightMotion.WantRaised=EBottomLit&&!BoxBlockingRight;
            LeftMotion.Step(dt);RightMotion.Step(dt);
            Vector3 darkStart=DarkSocket.transform.position+Vector3.up*.65f;
            Vector3 darkEnd=darkReceiver.position+Vector3.up*.25f;
            FinalOpticalMounts.Lamp(DarkSocket,darkStart,darkEnd);
            FinalOpticalMounts.Receiver(darkReceiver,darkEnd,darkStart);
            bool darkPower=Lit(DarkSocket,darkStart,darkEnd,darkReceiver);
            FinalOpticalMounts.Feedback(darkReceiver,darkPower);
            darkBeam.SetPath(darkStart,darkEnd,darkPower,cyan);
            darkBridge.RequestedOpen=darkPower;darkBridge.Step(dt);
            Vector3 finalStart=FinalSocket.transform.position+Vector3.up*1.1f;
            Vector3 finalEnd=finalTarget ? finalTarget.position+Vector3.up*.25f : new Vector3(11.54f,23.74f,-61.49f);
            FinalOpticalMounts.Lamp(FinalSocket,finalStart,finalEnd);
            if(finalTarget)FinalOpticalMounts.Receiver(finalTarget,finalEnd,finalStart);
            FinalSupplyLit=finalTarget&&Lit(FinalSocket,finalStart,finalEnd,finalTarget);
            if(finalTarget)FinalOpticalMounts.Feedback(finalTarget,FinalSupplyLit);
            finalBeam.SetPath(finalStart,finalEnd,FinalSupplyLit,gold);
            FinalSupplyLit=returnContact.Transmit(FinalSupplyLit,gold);
            if(FinalPlayerRig.Instance && FinalPlayerRig.Instance.Feet.y<9 && Time.time>nextHint && EBottomLit && RightMotion.AtTop && FinalPlayerRig.Instance.Feet.z<-9)
            {nextHint=Time.time+20;FinalPlayerRig.Instance.Notify("右台已升走：在 05 装暗道灯绕回，取下 04 灯让右台下降，恢复桥后先推箱子。");}
        }
        bool Lit(FinalSocket socket,Vector3 start,Vector3 end,Transform target)
        { return socket.Installed && FinalOptics.TraceBeam(start,end,socket.transform,target,.6f); }
        void SetupCrate()
        {
            foreach(var c in crate.GetComponentsInChildren<Collider>()) c.enabled=false;
            var box=crate.gameObject.AddComponent<CapsuleCollider>();box.center=Vector3.zero;box.radius=.47f;box.height=.95f;
            var sides=crate.gameObject.AddComponent<BoxCollider>();sides.center=Vector3.up*.23f;sides.size=new Vector3(.94f,.48f,.94f);
            var friction=new PhysicMaterial("Crate sliding runners"){dynamicFriction=.08f,staticFriction=.1f,frictionCombine=PhysicMaterialCombine.Minimum,bounciness=0};box.sharedMaterial=friction;sides.sharedMaterial=friction;
            var rb=crate.GetComponent<Rigidbody>();if(!rb) rb=crate.gameObject.AddComponent<Rigidbody>();
            rb.mass=3;rb.drag=.5f;rb.angularDrag=10;rb.constraints=RigidbodyConstraints.FreezeRotation|RigidbodyConstraints.FreezePositionZ;
            rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.Continuous;
            var recovery=crate.gameObject.AddComponent<FinalFloorOneCrate>();recovery.RecoveryPosition=crate.position;
        }
        void SetupDarkPassage()
        {
            var passage=Require("Layer1/暗道");
            var model=passage.gameObject;
            var deck=GameObject.CreatePrimitive(PrimitiveType.Cube);deck.name="Retractable grating";deck.transform.SetParent(model.transform,false);deck.transform.position=new Vector3(-10.7f,4.57f,-7.05f);deck.transform.localScale=new Vector3(1.9f,.3f,6.7f);
            var mat=new Material(Shader.Find("Standard"));mat.color=new Color(.16f,.20f,.21f);deck.GetComponent<Renderer>().sharedMaterial=mat;
            MakeSolid("Dark passage near-bank connector",new Vector3(-9.6f,4.57f,-4.75f),new Vector3(3.6f,.3f,1.8f),model.transform);
            MakeSolid("Dark passage far-bank connector",new Vector3(-9.6f,4.57f,-9.6f),new Vector3(3.6f,.3f,1.8f),model.transform);
            darkBridge=model.AddComponent<FinalFloorOneBridge>();darkBridge.ReleaseGrace=1.5f;
            darkBridge.Configure(model.transform,new Bounds(new Vector3(-10.7f,5.57f,-7.05f),new Vector3(5,2.5f,7.2f)));
            Label(model.transform,"供光开启的维护暗道",1.4f);
        }
        void SetupRiverRail()
        {
            // The supplied river is only 1.25m wide: without a rail, a normal jump bypasses
            // the entire recording puzzle. The raised lift clears this visible barrier.
            MakeSolid("River safety rail east",new Vector3(4.7f,6.03f,-6.28f),new Vector3(22.2f,2.82f,.22f),root);
            MakeSolid("River safety rail west",new Vector3(-8.95f,6.03f,-6.28f),new Vector3(.3f,2.82f,.22f),root);
            bridgeBarrier=MakeSolid("Bridge interlock shutter",new Vector3(-7.71f,6.03f,-6.28f),new Vector3(2.25f,2.82f,.22f),root);
        }
        static GameObject MakeSolid(string name,Vector3 position,Vector3 size,Transform parent)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,true);go.transform.position=position;go.transform.localScale=size;
            var material=new Material(Shader.Find("Standard"));material.color=new Color(.19f,.23f,.24f);material.SetFloat("_Metallic",.6f);go.GetComponent<Renderer>().sharedMaterial=material;return go;
        }
        static void EnsureDeck(Transform t,Vector3 size)
        {
            var box=t.gameObject.AddComponent<BoxCollider>();box.center=Vector3.zero;box.size=InverseSize(t,size);
        }
        static Vector3 InverseSize(Transform t,Vector3 world)
        {Vector3 s=t.lossyScale;return new Vector3(world.x/Mathf.Max(.001f,Mathf.Abs(s.x)),world.y/Mathf.Max(.001f,Mathf.Abs(s.y)),world.z/Mathf.Max(.001f,Mathf.Abs(s.z)));}
        FinalItem CloneItem(Transform template,Vector3 pos,string id,string title)
        {
            var clone=Instantiate(template.gameObject,pos,Quaternion.identity,root);clone.name=id;
            var inherited=clone.GetComponent<FinalItem>();if(inherited) DestroyImmediate(inherited);
            return Item(clone.transform,id,FinalItemKind.Lamp,title);
        }
        FinalItem Item(Transform model,string id,FinalItemKind kind,string title)
        {var item=model.GetComponent<FinalItem>();if(!item)item=model.gameObject.AddComponent<FinalItem>();item.Configure(id,kind,title);return item;}
        FinalSocket Socket(Transform model,string id,FinalItemKind kind,string title,string itemId)
        {var socket=model.gameObject.AddComponent<FinalSocket>();socket.Configure(id,kind,title,itemId);return socket;}
        FinalBeam Beam(string title) {var go=new GameObject(title);go.transform.SetParent(transform,false);return go.AddComponent<FinalBeam>();}
        Transform Marker(string title,Vector3 pos) {var go=new GameObject(title);go.transform.SetParent(root,false);go.transform.position=pos;return go.transform;}
        static void AddIndicator(Transform parent,Vector3 incoming)
        {var dot=GameObject.CreatePrimitive(PrimitiveType.Cylinder);dot.name="Receiver lens";dot.transform.SetParent(parent,false);dot.transform.up=(incoming-parent.position).normalized;dot.transform.localScale=new Vector3(.25f,.025f,.25f);Destroy(dot.GetComponent<Collider>());var material=new Material(Shader.Find("Standard"));material.color=new Color(.3f,.38f,.35f);dot.GetComponent<Renderer>().sharedMaterial=material;}
        static void Label(Transform target,string text,float up)
        {var go=new GameObject("Hint "+text);go.transform.SetParent(target,false);go.transform.localPosition=Vector3.up*up;var mesh=go.AddComponent<TextMesh>();mesh.text=text;mesh.fontSize=48;mesh.characterSize=.025f;mesh.anchor=TextAnchor.MiddleCenter;mesh.color=new Color(.82f,.88f,.9f);go.AddComponent<FinalWorldHint>().Configure(1,target,11f);}
        static Transform Find(string path) {var go=GameObject.Find(path);return go?go.transform:null;}
        static Transform Require(string path) {var t=Find(path);if(!t)throw new InvalidOperationException("Final map binding missing: "+path);return t;}
    }
    public sealed class FinalFloorOneLabel : MonoBehaviour {}
}
