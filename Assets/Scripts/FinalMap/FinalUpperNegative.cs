#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
namespace YesterdaysMe.FinalMap
{
    public static class FinalUpperNegative
    {
        // Invoke on the return crossing's safe approach after installing the temporary lamp.
        // The same focus/distance check as E is used for both removal and reinstallation.
        public static IEnumerator EarlyLampRetry(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;
            r.Require(u.TemporaryLoweringLit&&u.BridgeLampSocket.Installed,"retry setup: temporary lamp installed");
            yield return r.Use(u.BridgeLampSocket);yield return r.Wait(7);
            r.Require(!u.TemporaryLoweringLit&&u.FinalLamp.InInventory,"early retrieval returns actual lamp to player");
            r.Require(u.MirrorCircuitLit,"early retrieval preserves required final mirror supply");
            yield return r.Use(u.BridgeLampSocket);yield return r.Wait(3.5f);
            r.Require(u.TemporaryLoweringLit&&u.LiftMotion.AtBottom,"early retrieval can be retried locally with same lamp");
            r.Mark("NEGATIVE PASS: early return-lamp removal is recoverable");
        }
        // Invoke at the final observation area, with the actual final lamp already mounted.
        public static IEnumerator WrongFreeze(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;
            r.Require(u.FinalLampSocket.Installed,"wrong-freeze setup: final lamp installed");
            var plate=u.FinalButton.position;
            Vector3 outside=plate+Vector3.forward*1.7f;
            yield return r.Walk(outside);
            // Wait until it is far from alignment and moving farther away, then walk onto plate.
            float deadline=Time.time+12;
            bool found=false;
            while(Time.time<deadline)
            {
                float old=u.MovingReceiver.position.z;yield return r.Wait(.05f);
                float current=u.MovingReceiver.position.z;
                if(Mathf.Abs(current+59.9573f)>1.6f && Mathf.Abs(current+59.9573f)>=Mathf.Abs(old+59.9573f)){found=true;break;}
            }
            r.Require(found,"observed an off-axis moving receiver");
            yield return r.Walk(plate+Vector3.up*.15f);yield return r.Wait(.2f);
            r.Require(u.ReceiverStopped&&!u.FinalGateLit&&!u.UpperDoors[2].RequestedOpen,"freezing wrong position never opens final gate");
            float stoppedZ=u.MovingReceiver.position.z;yield return r.Wait(.5f);
            r.Require(Mathf.Abs(u.MovingReceiver.position.z-stoppedZ)<.001f,"stop plate actually freezes receiver motion");
            yield return r.Walk(outside);yield return r.Wait(.5f);
            r.Require(!u.ReceiverStopped&&Mathf.Abs(u.MovingReceiver.position.z-stoppedZ)>.03f,"stepping off allows timing retry");
            r.Mark("NEGATIVE PASS: incorrect freeze rejected and recoverable");
        }
        // Invoke on first L3 arrival before obtaining the final lamp. No supply is injected.
        public static IEnumerator LockedDoorApproach(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;
            r.Require(!u.UpperDoors[0].RequestedOpen&&!u.UpperDoors[0].IsPassable,"locked final gate starts shut without lower supply");
            yield return r.Walk(new Vector3(3.25f,23.5f,-60.24f));
            r.Rig.LookAt(r.Rig.Feet+Vector3.right*3+Vector3.up*1.62f);r.Rig.MovementInput=Vector2.up;
            yield return r.Wait(.7f);r.Rig.MovementInput=Vector2.zero;
            r.Require(r.Rig.Feet.x<4.15f&&!u.UpperDoors[0].IsPassable,"approaching a locked leaf never auto-opens it");
            yield return r.Walk(new Vector3(2.8f,23.5f,-60.24f));
            yield return r.Walk(new Vector3(3.2f,23.5f,-63));
            r.Rig.LookAt(r.Rig.Feet+Vector3.right*3+Vector3.up*1.62f);r.Rig.MovementInput=Vector2.up;
            yield return r.Wait(.7f);r.Rig.MovementInput=Vector2.zero;
            r.Require(r.Rig.Feet.x<4.2f,"body cannot bypass gate through visible side wall");
            yield return r.Walk(new Vector3(2.6f,23.5f,-63));
            r.Mark("NEGATIVE PASS: locked leaf and wall reject body passage");
        }
        // Invoke after creating both recordings, before PlayAll, while still on the second plate.
        public static IEnumerator SingleEchoCannotCross(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;var echoes=FinalPlayerEchoes.Instance;
            r.Require(!echoes.Echoes[1].Active,"single-echo test starts without bridge replay");
            echoes.PlaySlot(0);
            yield return r.Wait(6.8f);
            yield return r.Walk(new Vector3(3.35f,11.35f,-31.7f));
            yield return r.Wait(.4f);
            r.Require(u.LowerDoors[1].RequestedOpen&&!u.BridgeMotion.Extended,"one echo opens gate but cannot retain bridge from shore");
            // Test the same controller jump, then retreat before testing any fall-recovery system.
            r.Rig.LookAt(r.Rig.Feet+Vector3.left*3+Vector3.up*1.62f);
            r.Rig.JumpInput=true;r.Rig.MovementInput=Vector2.up;
            yield return r.Wait(.25f);r.Rig.MovementInput=Vector2.zero;
            r.Require(r.Rig.Feet.x>2.3f,"unpowered bridge shutter prevents the live jump shortcut");
            yield return r.Walk(new Vector3(3.5f,11.35f,-31.7f));yield return r.Wait(1);
            yield return r.Walk(u.BridgeButton.position+Vector3.up*.15f);
            r.Mark("NEGATIVE PASS: second echo is needed for bridge crossing");
        }
        // Call before first solving the second door, from right bank safe ground.
        public static void ClosedWallCollision(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;
            var a=new Vector3(9.5f,12.15f,-35);
            bool found=false;
            foreach(var hit in Physics.RaycastAll(a,Vector3.left,3.5f,~0,QueryTriggerInteraction.Ignore))
                if(hit.transform.IsChildOf(u.LowerDoors[0].transform))found=true;
            r.Require(found,"visible side wall beside first gate blocks physical body ray");
        }
    }
}
#endif
