#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
namespace YesterdaysMe.FinalMap
{
    // Walks the shipped CharacterController and uses exactly the focused-E interaction path.
    // It never teleports, supplies items, toggles receivers, or edits recorded frames.
    public static class FinalUpperRoute
    {
        static Vector3 P(float x,float z,float y=11.35f)=>new Vector3(x,y,z);
        static IEnumerator ClearPlayback(FinalRoute r)
        {
            var echoes=FinalPlayerEchoes.Instance;
            foreach(var echo in echoes.Echoes) if(echo.Active) { yield return r.Wait(31); break; }
        }
        static IEnumerator RecordControls(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;var e=FinalPlayerEchoes.Instance;
            yield return ClearPlayback(r);
            yield return r.Walk(P(10.3f,-28.5f));
            e.SelectSlot(0);e.StartRecording();yield return r.Wait(5);
            yield return r.Walk(u.DoorButton.position+Vector3.up*.15f);yield return r.Wait(23);
            e.StopRecording();r.Require(e.Recordings[0].Count>2,"L2 gate recording captured real movement and delay");
            yield return r.Walk(P(10.3f,-32.21f));yield return r.Wait(.8f);
            yield return r.Walk(P(5.8f,-32.21f));
            yield return r.Walk(u.BridgeButton.position+Vector3.up*.15f);
            e.SelectSlot(1);e.StartRecording();yield return r.Wait(29);e.StopRecording();
            r.Require(e.Recordings[1].Count>2,"L2 bridge recording captured real plate hold");
            r.Require(u.BridgeMotion.Extended,"L2 bridge extends while player holds second plate");
        }
        static IEnumerator ToLeft(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;var e=FinalPlayerEchoes.Instance;
            e.PlayAll();yield return r.Wait(6.8f);
            r.Require(u.LowerDoors[1].RequestedOpen,"L2 remote echo opens second door");
            r.Require(u.BridgeMotion.Extended,"L2 independent echo holds bridge");
            yield return r.Walk(P(3,-31.7f));yield return r.Walk(P(-1,-31.7f));
            yield return r.Walk(P(-4,-31.7f));
        }
        static IEnumerator ToRight(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;var e=FinalPlayerEchoes.Instance;
            yield return r.Walk(P(-1,-31.7f));e.PlayAll();yield return r.Wait(6.8f);
            yield return r.Walk(P(3,-31.7f));yield return r.Walk(P(5.7f,-32.21f));
            // The first gate reopens when the finite gate recording finishes.
            yield return r.Wait(24);r.Require(u.LowerDoors[0].RequestedOpen,"L2 first gate reopens after echo expires");
            yield return r.Wait(.8f);yield return r.Walk(P(9.1f,-32.21f));
            r.Require(!e.Echoes[0].Active,"L2 gate echo does not remain indefinitely");
        }
        static IEnumerator Stairs(FinalRoute r,bool up)
        {
            if(up)
            {
                yield return r.Walk(P(-8.72f,-34.8f));
                for(float z=-36;z>=-48;z-=1)yield return r.Walk(P(-8.72f,z,11.35f+(-z-35.2f)));
                yield return r.Walk(P(-8.72f,-50,23.5f));yield return r.Walk(P(-7,-56.5f,23.5f));
            }
            else
            {
                yield return r.Walk(P(-8.72f,-50,23.5f));
                for(float z=-48;z<=-36;z+=1)yield return r.Walk(P(-8.72f,z,11.35f+(-z-35.2f)));
                yield return r.Walk(P(-8.72f,-34.5f));
            }
        }
        public static IEnumerator First(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance; r.Mark("L2 FIRST: enter via original right lift landing");
            yield return r.Walk(P(14.3f,-22));yield return r.Walk(P(12.8f,-28.5f));
            r.Require(!u.ThirdVisited && !u.GroundMirror.InInventory && !u.HighMirror.InInventory,"L2 begins without puzzle rewards");
            FinalUpperNegative.ClosedWallCollision(r);
            yield return RecordControls(r);yield return FinalUpperNegative.SingleEchoCannotCross(r);yield return ToLeft(r);
            yield return r.Walk(P(-5.5f,-30.2f));yield return r.Use(u.GroundMirror);
            yield return r.Walk(P(-6.8f,-30.2f));yield return r.Use(u.HighMirror);
            r.Require(u.GroundMirror.InInventory&&u.HighMirror.InInventory,"L2 collected both mirrors by physical interaction");
            yield return ToRight(r);yield return r.Walk(P(11.54f,-30.2f));yield return r.Use(u.GroundMirrorSocket);
            yield return r.Wait(.2f);r.Require(u.GroundCircuitLit,"L2 ground mirror establishes unobstructed beam");
            yield return r.Walk(P(13,-40.7f));yield return r.Walk(u.LiftMotion.Bottom+Vector3.up*.2f,true);
            yield return r.Wait(7);r.Require(u.LiftMotion.AtTop,"L2 player rides original lift upward");
            r.Require(r.Rig.Feet.y>15.5f,"L2 player physically carried to high mirror");
            yield return r.Use(u.HighMirrorSocket);yield return r.Wait(.5f);
            r.Require(u.MirrorCircuitLit&&u.StairLamp.Available,"L2 two mirrors unlock stair lamp");
            yield return r.Walk(P(14,-40.7f),true);yield return r.Wait(2);
            yield return r.Walk(P(11.54f,-32.8f));yield return r.Use(u.GroundMirrorSocket);
            yield return r.Wait(3);r.Require(!u.GroundCircuitLit&&u.LiftMotion.AtBottom,"L2 removing ground mirror restores low plate");
            FinalUpperNegative.ClosedWallCollision(r);
            yield return RecordControls(r);yield return FinalUpperNegative.SingleEchoCannotCross(r);yield return ToLeft(r);
            yield return r.Walk(P(-7,-33));yield return r.Use(u.StairLamp);
            yield return r.Walk(P(-2.8f,-31.7f));yield return r.Use(u.StairLampSocket);yield return r.Wait(.5f);
            r.Require(u.StairPowered,"L2 lamp powers physical staircase");
            yield return Stairs(r,true);r.Require(u.ThirdVisited,"L3 first arrival registered from physical position");
            yield return FinalUpperNegative.LockedDoorApproach(r);
            yield return r.Walk(P(-5.8f,-57.7f,23.5f));yield return r.Use(u.FinalLamp);
            r.Require(u.FinalLamp.InInventory&&u.GroundMirror.InInventory,"Return carries distinct third-floor lamp and removed mirror");
            r.Require(!u.UpperDoors[0].RequestedOpen&&!u.UpperDoors[1].RequestedOpen,"Final gates remain unsolved on first arrival");
            yield return Stairs(r,false);yield return ToRight(r);
            yield return r.Walk(P(14.3f,-22));yield return r.Walk(P(14.3f,-17.75f));
            r.Mark("L2 FIRST COMPLETE: at lower lift upper landing for lower revisit");
        }
        public static IEnumerator Revisit(FinalRoute r)
        {
            var u=FinalUpperLevels.Instance;var e=FinalPlayerEchoes.Instance;r.Mark("L2 REVISIT");
            yield return r.Walk(P(14.3f,-22));yield return r.Walk(P(11.54f,-30.2f));yield return r.Use(u.GroundMirrorSocket);
            yield return r.Wait(.3f);r.Require(u.MirrorCircuitLit,"L2 restored mirror maintains final second-door supply");
            // Enter first gate while it is open, reach the return mount without a raised-plate shortcut.
            yield return ClearPlayback(r);yield return r.Walk(P(9,-32.21f));yield return r.Walk(P(5.8f,-32.21f));
            yield return r.Walk(P(3.3f,-30.8f));yield return r.Use(u.BridgeLampSocket);yield return r.Wait(3);
            r.Require(u.TemporaryLoweringLit&&u.LiftMotion.AtBottom&&u.MirrorCircuitLit,"L2 temporary descent wins without dismantling mirror circuit");
            yield return FinalUpperNegative.EarlyLampRetry(r);
            yield return r.Walk(P(5.8f,-32.21f));yield return r.Walk(P(9,-32.21f));
            yield return RecordControls(r);
            e.PlayAll();yield return r.Wait(6.8f);yield return r.Walk(P(2.4f,-31.7f));yield return r.Use(u.BridgeLampSocket);
            r.Require(u.FinalLamp.InInventory&&!u.BridgeLampSocket.Installed,"L2 crossing retrieves actual third-floor lamp");
            yield return r.Walk(P(3,-31.7f));yield return r.Walk(P(-1,-31.7f));yield return r.Walk(P(-4,-31.7f));
            r.Require(u.MirrorCircuitLit,"L2 return keeps ground and upper mirror installed");yield return Stairs(r,true);
            yield return r.Walk(P(.1f,-59.96f,23.5f));yield return r.Use(u.FinalLampSocket);
            yield return FinalUpperNegative.WrongFreeze(r);
            yield return r.Walk(P(1.5f,-55.9f,23.5f));
            e.SelectSlot(1);e.StartRecording();yield return r.Walk(u.FinalButton.position+Vector3.up*.15f);yield return r.Wait(22);e.StopRecording();
            yield return r.Walk(P(1.5f,-55.9f,23.5f));
            float started=Time.time;bool aligned=false;
            while(Time.time-started<16)
            {
                // Start replay when the receiver is approaching the beam; physical recording travel is retained.
                float expected= -59.9573f;
                float travel=Vector3.Distance(e.Recordings[1][0].Feet,u.FinalButton.position)/r.Rig.MoveSpeed;
                Vector3 previous=u.MovingReceiver.position;yield return r.Wait(.05f);
                float velocity=(u.MovingReceiver.position.z-previous.z)/.05f;
                if(Mathf.Abs(u.MovingReceiver.position.z+velocity*travel-expected)<.10f)
                {
                    e.PlaySlot(1);yield return r.Wait(travel+.4f);
                    if(u.FinalGateLit){aligned=true;break;}
                    yield return r.Wait(23);
                    // Retry only within the original bounded time budget.
                }
            }
            r.Require(aligned&&u.ReceiverStopped,"L3 recorded action freezes physically aligned receiver");
            // A physical obstacle inside the output leg must close the gate even when the input is aligned.
            var exitLink=u.MovingReceiver.parent.GetComponentInChildren<FinalOpticalLink>();
            var shutter=new GameObject("Test opaque shutter");
            shutter.transform.position=(exitLink.Emitter.position+exitLink.Receiver.position)*.5f;
            shutter.AddComponent<BoxCollider>(); Physics.SyncTransforms(); yield return r.Wait(.15f);
            r.Require(u.ReceiverStopped && u.TimingBeam.Lit && !exitLink.Beam.Lit && !u.FinalGateLit && !u.UpperDoors[2].RequestedOpen,"obstructed last diagonal cuts power to third door");
            shutter.SetActive(false); Object.Destroy(shutter); Physics.SyncTransforms(); yield return r.Wait(.15f);
            r.Require(exitLink.Beam.Lit && u.FinalGateLit,"clearing last diagonal restores door without repeating the puzzle");
            r.Require(e.Echoes[1].Active,"L3 necessary beam does not dissolve final plate echo");
            yield return r.Walk(P(2.7f,-60.24f,23.5f));yield return r.Walk(P(6.2f,-60.24f,23.5f));
            yield return r.Walk(P(10.4f,-60.24f,23.5f));
            // The ending takes control on entry. Walk until that trigger, not past it.
            r.Rig.LookAt(r.Rig.Feet+Vector3.up*1.62f+Vector3.right);
            r.Rig.MovementInput=Vector2.up;
            float deadline=Time.time+3;
            while(!u.Completed && Time.time<deadline)yield return null;
            r.Rig.MovementInput=Vector2.zero;
            yield return r.Wait(.3f);r.Require(u.Completed,"L3 actual body crosses all gates to ME exit");
        }
    }
}
#endif
