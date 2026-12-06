using System;
using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    /// <summary>Two visits to the same authored second floor, followed by the timed optical finale.</summary>
    public sealed class FinalUpperLevels : MonoBehaviour
    {
        public static FinalUpperLevels Instance { get; private set; }
        public Func<bool> FirstDoorSupply;
        public Func<bool> FinalBottomSupply;
        public FinalSocket GroundMirrorSocket, HighMirrorSocket, StairLampSocket, BridgeLampSocket, FinalLampSocket;
        public FinalItem GroundMirror, HighMirror, StairLamp, FinalLamp;
        public Transform DoorButton, BridgeButton, FinalButton, MovingReceiver, FirstDoorReceiver, Lift;
        public bool ThirdVisited { get; private set; }
        public bool MirrorCircuitLit { get; private set; }
        public bool GroundCircuitLit { get; private set; }
        public bool TemporaryLoweringLit { get; private set; }
        public bool FinalGateLit { get; private set; }
        public bool Completed { get; private set; }
        public bool ReceiverStopped { get; private set; }
        public bool StairPowered { get; private set; }
        public FinalUpperLift LiftMotion { get; private set; }
        public FinalUpperBridge BridgeMotion { get; private set; }
        public FinalUpperDoor[] UpperDoors { get; private set; }
        public FinalUpperDoor[] LowerDoors { get; private set; }
        Transform liftReceiver, mirrorReceiver, bridgeReceiver, stairReceiver, stairs, source;
        FinalBeam[] beams;
        public FinalBeam TimingBeam => beams[5];
        Vector3 bridgeButtonBottom, receiverCenter;
        float receiverPhase, raiseRequestedAt = -1f;
        FinalOpticalLink mirrorContact, stairContact, timingContact;
        bool initialized, mirrorRewardUnlocked;
        readonly Color gold = new Color(1f, .75f, .35f);
        readonly Color blue = new Color(.38f, .83f, 1f);
        Renderer[] stairVisuals;
        Collider[] stairColliders;

        public void Initialize()
        {
            if (initialized) return;
            Instance = this;
            FinalUpperGeometry.Fit();
            var layer = Find("Layer2");
            DoorButton = Find("Layer2/Button");
            DoorButton.position = new Vector3(10.3f, 11.49f, -30.2f);
            LowerDoors = new[] { Door(Find("Layer2/Door (2)")), Door(Find("Layer2/Door")) };
            Lift = Find("Layer2/UpPlate");
            LiftMotion = Lift.gameObject.AddComponent<FinalUpperLift>();
            LiftMotion.Configure(Lift.position, Lift.position + Vector3.up * 5.5f);
            // The bridge pedal travels on a mechanically linked carriage between the two gates.
            BridgeButton = Instantiate(DoorButton.gameObject, layer).transform;
            BridgeButton.name = "BridgeButton_02_LinkedLift";
            BridgeButton.position = new Vector3(4.3f, 11.49f, -36f);
            bridgeButtonBottom = BridgeButton.position;
            LiftMotion.Moved += d => BridgeButton.position += d;
            var bridge = Find("Layer2/BridgeCombine/Bridge");
            bridge.position = new Vector3(1.4f, bridge.position.y, -31.625f);
            BridgeMotion = bridge.gameObject.AddComponent<FinalUpperBridge>();
            BridgeMotion.Configure(bridge);
            GroundMirrorSocket = Socket(Find("Layer2/Receipter&Mirror/MirrorPlace"), "L2_GroundMirror", FinalItemKind.Mirror, "地面镜座 · 取下可降台", "L2_MirrorGround");
            HighMirrorSocket = Socket(Find("Layer2/Receipter&Mirror 2/MirrorPlace"), "L2_HighMirror", FinalItemKind.Mirror, "高处镜座 · 向第三层供光", "L2_MirrorHigh");
            HighMirrorSocket.transform.position = LiftMotion.Top + new Vector3(.5f, .4f, 0);
            liftReceiver = Find("Layer2/Receipter&Mirror 2/LigherReceiper");
            liftReceiver.position = HighMirrorSocket.transform.position + Vector3.up * .8f;
            mirrorReceiver = Find("Layer3/LigherReceiper");
            mirrorReceiver.position = new Vector3(11.54f, 24.8f, -47.5f);
            FirstDoorReceiver = Find("Layer3/LigherReceiper 2 (1)");
            FirstDoorReceiver.position = new Vector3(-8f,24.8f,-47.5f);
            BridgeLampSocket = Socket(Find("Layer2/BridgeCombine/LighterPlace (1)"), "L2_ReturnLamp", FinalItemKind.Lamp, "回访临时降台 · 过桥时取回", "L3_FinalLamp");
            BridgeLampSocket.transform.position = new Vector3(2.5f,11.49f,-31.15f);
            BridgeLampSocket.CanInstall = () => ThirdVisited;
            BridgeLampSocket.LockedHint = "先完成双镜光路、启动楼梯；第三层灯才能接通这段返回线路。";
            bridgeReceiver = Find("Layer2/BridgeCombine/LigherReceiper (1)");
            bridgeReceiver.position = new Vector3(2.5f,12.07f,-32.74f);
            StairLampSocket = Socket(Find("Layer2/LighterPlace"), "L2_StairLamp", FinalItemKind.Lamp, "楼梯供电 · 请保留此灯", "L2_StairLamp");
            stairReceiver = Find("Layer2/LigherReceiper 2");
            stairs = Find("Layer2/Stairs");
            stairVisuals = stairs.GetComponentsInChildren<Renderer>(true);
            var stairColliderList = new System.Collections.Generic.List<Collider>(stairs.GetComponentsInChildren<Collider>(true));
            stairColliderList.Add(GameObject.Find("Stair collision ramp").GetComponent<Collider>());
            stairColliders = stairColliderList.ToArray();
            GroundMirror = ItemClone(Find("Layer1/Mirror"), "L2_MirrorGround", FinalItemKind.Mirror, "地面光路镜", new Vector3(-5.5f, 12f, -29));
            HighMirror = ItemClone(Find("Layer1/Mirror"), "L2_MirrorHigh", FinalItemKind.Mirror, "高处反射镜", new Vector3(-6.8f, 12f, -29));
            StairLamp = ItemClone(Find("Layer1/Lighter"), "L2_StairLamp", FinalItemKind.Lamp, "楼梯灯", new Vector3(-7f, 12f, -34));
            StairLamp.SetAvailable(false);
            source = new GameObject("L2_FixedServiceLight").transform;
            source.SetParent(layer); source.position = new Vector3(11.54f, 13.2f, -27f);
            var light = source.gameObject.AddComponent<Light>(); light.type = LightType.Point; light.color = gold; light.range = 5; light.intensity = 1.2f;
            AddMarker(source, .15f, gold);
            FinalLamp = ItemClone(Find("Layer1/Lighter"), "L3_FinalLamp", FinalItemKind.Lamp, "第三层时序灯 · 回访务必携带", new Vector3(-5.8f, 24.1f, -59));
            FinalLampSocket = Socket(Find("Layer3/LighterPlace (1)"), "L3_FinalLamp", FinalItemKind.Lamp, "最终灯座 · 对齐移动接收器", "L3_FinalLamp");
            FinalButton = Instantiate(DoorButton.gameObject, Find("Layer3")).transform;
            FinalButton.name = "FinalStopButton";
            FinalButton.position = new Vector3(9.9f,23.55f,-57.2f);
            MovingReceiver = Instantiate(FirstDoorReceiver.gameObject, Find("Layer3")).transform;
            MovingReceiver.name = "MovingReceipter";
            receiverCenter = new Vector3(11.54f, 29f, -59.9573f);
            MovingReceiver.position = receiverCenter;
            UpperDoors = new[] { Door(Find("Layer3/Door")), Door(Find("Layer3/Door (1)")), Door(Find("Layer3/Door (2)")) };
            beams = new FinalBeam[7];
            for (int i = 0; i < beams.Length; ++i) { var go = new GameObject("UpperOpticalPath_" + i); go.transform.SetParent(transform); beams[i] = go.AddComponent<FinalBeam>(); }
            gameObject.AddComponent<FinalUpperPresentation>().Configure(this);
            mirrorContact=FinalOpticalLink.Mount(layer,"Upper mirror latch",new Vector3(-16.545f,22.466f,-32),new Vector3(-9.458f,18.743f,-43));
            stairContact=FinalOpticalLink.Mount(layer,"Stair motor",new Vector3(-3.298f,17.171f,-31),new Vector3(4.247f,17.898f,-33));
            timingContact=FinalOpticalLink.Mount(Find("Layer3"),"Exit release",new Vector3(-5.168f,24.729f,-69),new Vector3(-1.215f,29.534f,-61));
            initialized = true;
        }

        public void TickMechanisms(float dt)
        {
            if (!initialized || Completed) return;
            var player = FinalPlayerRig.Instance;
            if (!player) return;
            bool doorPressed = Pressed(DoorButton);
            LowerDoors[0].RequestedOpen = !doorPressed;
            LowerDoors[1].RequestedOpen = doorPressed;
            BridgeMotion.RequestedExtended = Pressed(BridgeButton);
            Vector3 groundEye = GroundMirrorSocket.transform.position + Vector3.up * 1.15f;
            Vector3 highEye = HighMirrorSocket.transform.position + Vector3.up * 1.15f;
            FinalOpticalMounts.Mirror(GroundMirrorSocket,groundEye,source.position,highEye);
            FinalOpticalMounts.Mirror(HighMirrorSocket,highEye,groundEye,mirrorReceiver.position+Vector3.up*.4f);
            FinalOpticalMounts.Receiver(liftReceiver,highEye+(groundEye-highEye).normalized*.85f,groundEye);
            FinalOpticalMounts.Receiver(mirrorReceiver,mirrorReceiver.position+Vector3.up*.4f,highEye);
            bool groundMounted = GroundMirrorSocket.Installed != null;
            bool sourceHit = Beam(0, source.position, groundEye, groundMounted, source, GroundMirrorSocket.transform, gold);
            GroundCircuitLit = Beam(1, groundEye, highEye, sourceHit, GroundMirrorSocket.transform, HighMirrorSocket.transform, gold);
            MirrorCircuitLit = Beam(2, highEye, mirrorReceiver.position + Vector3.up * .4f, GroundCircuitLit && HighMirrorSocket.Installed != null, HighMirrorSocket.transform, mirrorReceiver, gold);
            FinalOpticalMounts.Feedback(liftReceiver,GroundCircuitLit);
            FinalOpticalMounts.Feedback(mirrorReceiver,MirrorCircuitLit);
            MirrorCircuitLit = mirrorContact.Transmit(MirrorCircuitLit, gold);
            if (MirrorCircuitLit) mirrorRewardUnlocked = true;
            if (mirrorRewardUnlocked && !StairLamp.Available) StairLamp.SetAvailable(true);
            Vector3 bridgeStart = BridgeLampSocket.transform.position + Vector3.up * 1.15f;
            FinalOpticalMounts.Lamp(BridgeLampSocket,bridgeStart,bridgeReceiver.position+Vector3.up*.5f);
            FinalOpticalMounts.Receiver(bridgeReceiver,bridgeReceiver.position+Vector3.up*.5f,bridgeStart);
            TemporaryLoweringLit = Beam(3, bridgeStart, bridgeReceiver.position + Vector3.up * .5f, ThirdVisited && BridgeLampSocket.Installed != null, BridgeLampSocket.transform, bridgeReceiver, blue);
            FinalOpticalMounts.Feedback(bridgeReceiver,TemporaryLoweringLit);
            // Return power wins over the mirror's raise command; no competing coroutines or event ordering.
            bool raiseRequest = GroundCircuitLit && !TemporaryLoweringLit;
            if (!raiseRequest) raiseRequestedAt = -1f;
            else if (raiseRequestedAt < 0) { raiseRequestedAt = Time.time; player.Notify("升降台将在 4 秒后启动；请走上平台。桥踏板会一起升高。"); }
            LiftMotion.WantRaised = raiseRequest && Time.time - raiseRequestedAt >= 4f;
            FinalOpticalMounts.Lamp(StairLampSocket,StairLampSocket.transform.position+Vector3.up*1.15f,stairReceiver.position+Vector3.up*.5f);
            FinalOpticalMounts.Receiver(stairReceiver,stairReceiver.position+Vector3.up*.5f,StairLampSocket.transform.position+Vector3.up*1.15f);
            StairPowered = Beam(4, StairLampSocket.transform.position + Vector3.up * 1.15f, stairReceiver.position + Vector3.up * .5f, StairLampSocket.Installed != null, StairLampSocket.transform, stairReceiver, gold);
            FinalOpticalMounts.Feedback(stairReceiver,StairPowered);
            StairPowered = stairContact.Transmit(StairPowered, gold);
            bool onStairs = player.Feet.y > 11.5f && player.Feet.y < 23.8f && player.Feet.x < -6.8f && player.Feet.z < -34;
            foreach (var r in stairVisuals) r.enabled = StairPowered || onStairs;
            foreach (var c in stairColliders) c.enabled = StairPowered || onStairs;
            if (!ThirdVisited && player.Feet.y > 22.6f && player.Feet.z < -52)
            {
                ThirdVisited = true;
                player.SetCheckpoint(new Vector3(-7, 23.5f, -57));
                player.Notify("两道门还缺下层光路。带走第三层时序灯回访；楼梯灯请留在原座。返回二层时保留地面镜，临时降台后过桥取回灯。");
            }
            ReceiverStopped = Pressed(FinalButton);
            if (!ReceiverStopped) receiverPhase += dt * .7f;
            MovingReceiver.position = receiverCenter + Vector3.forward * (Mathf.Sin(receiverPhase) * 2.2f);
            // Lamp emits along one fixed X-axis. It does not automatically aim at the moving target.
            Vector3 finalStart = new Vector3(FinalLampSocket.transform.position.x, receiverCenter.y + .4f, receiverCenter.z);
            Vector3 finalEnd = new Vector3(receiverCenter.x + .8f, finalStart.y, finalStart.z);
            FinalOpticalMounts.Lamp(FinalLampSocket,new Vector3(finalStart.x,24.5f,finalStart.z),finalStart);
            FinalOpticalMounts.Receiver(MovingReceiver,MovingReceiver.position+Vector3.up*.4f,new Vector3(finalStart.x,finalStart.y,MovingReceiver.position.z));
            var finalFace=MovingReceiver.GetComponent<FinalReceiverFace>();finalFace.SetAperture(.34f);
            bool finalLampOn = FinalLampSocket.Installed != null;
            bool riserClear=Beam(6,FinalLampSocket.OpticalPoint,finalStart,finalLampOn,FinalLampSocket.transform,FinalLampSocket.transform,blue);
            bool clear = Beam(5, finalStart, finalEnd, riserClear, FinalLampSocket.transform, MovingReceiver, blue);
            bool aligned = finalFace.Intersects(finalStart,finalEnd,.32f);
            FinalGateLit = timingContact.Transmit(clear && aligned && ReceiverStopped, blue);
            finalFace.SetPowered(clear&&aligned);
            UpperDoors[0].RequestedOpen = FirstDoorSupply != null && FirstDoorSupply();
            // The staircase lamp powers traversal, not the final mirror-controlled gate.
            UpperDoors[1].RequestedOpen = MirrorCircuitLit;
            UpperDoors[2].RequestedOpen = FinalGateLit;
            if (!Completed && player.Feet.x > 14.2f && player.Feet.y > 22.8f && player.Feet.z < -55 && UpperDoors[0].RequestedOpen && UpperDoors[1].RequestedOpen && FinalGateLit && (FinalBottomSupply == null || FinalBottomSupply()))
            {
                Completed = true;
                player.Objective = "昨日的我 · 通关。谢谢每一个曾等待你的自己。";
                player.Notify("三层光路已联通 · ME");
            }
        }
        void Update() { TickMechanisms(Time.deltaTime); }
        bool Beam(int index, Vector3 a, Vector3 b, bool powered, Transform from, Transform to, Color color)
        {
            bool lit = powered && FinalOptics.TraceBeam(a, b, from, to);
            beams[index].SetPath(a, b, lit, color);
            return lit;
        }
        static bool Pressed(Transform t) => FinalPlayerEchoes.Occupies(new Bounds(t.position + Vector3.up * .3f, new Vector3(1.5f, 1.2f, 1.5f)));
        static FinalUpperDoor Door(Transform root) { var d = root.gameObject.AddComponent<FinalUpperDoor>(); d.Configure(root); return d; }
        static Transform Find(string path)
        {
            var go = GameObject.Find(path);
            if (!go) throw new InvalidOperationException("Final map missing authored object: " + path);
            return go.transform;
        }
        static FinalSocket Socket(Transform t, string id, FinalItemKind kind, string label, string required)
        {
            var s = t.gameObject.AddComponent<FinalSocket>(); s.Configure(id, kind, label, required); return s;
        }
        static FinalItem ItemClone(Transform template, string id, FinalItemKind kind, string label, Vector3 position)
        {
            var clone = Instantiate(template.gameObject);
            clone.name = id; clone.SetActive(true); clone.transform.position = position; clone.transform.rotation = Quaternion.identity;
            foreach (var old in clone.GetComponents<FinalItem>()) DestroyImmediate(old);
            var item = clone.AddComponent<FinalItem>(); item.Configure(id, kind, label); return item;
        }
        static void AddMarker(Transform parent, float scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "ServiceEmitterLens"; go.transform.SetParent(parent, false); go.transform.localScale = Vector3.one * scale;
            Destroy(go.GetComponent<Collider>());
            var material = new Material(Shader.Find("Standard")); material.color = color; material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 2); go.GetComponent<Renderer>().material = material;
        }
    }
}


