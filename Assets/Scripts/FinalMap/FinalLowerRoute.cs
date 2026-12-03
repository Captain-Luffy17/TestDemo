#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
namespace YesterdaysMe.FinalMap
{
    /// <summary>Builder's repeatable physical route. Walk uses the real CharacterController;
    /// Use uses the same aiming, range, occlusion and inventory path as the player's E key.</summary>
    public static class FinalLowerRoute
    {
        static Vector3 P(float x,float z,float y=4.75f)=>new Vector3(x,y,z);
        static IEnumerator RecordBridge(FinalRoute r)
        {
            var f=FinalFloorOne.Instance;
            yield return r.Walk(P(-1.21f,-3.5f));
            yield return r.Walk(P(-1.21f,-4.25f));
            var echoes=FinalPlayerEchoes.Instance;echoes.SelectSlot(0);echoes.StartRecording();yield return r.Wait(28);echoes.StopRecording();echoes.PlaySlot(0);
            r.Require(echoes.Echoes[0].Active,"L1 finite bridge replay active");
        }
        static IEnumerator Cross(FinalRoute r,bool toRight)
        {
            yield return r.Walk(P(-7.71f,toRight?-4.8f:-9.4f));
            yield return r.Walk(P(-7.71f,toRight?-9.4f:-4.8f));
        }
        static IEnumerator PushBoxOn(FinalRoute r)
        {
            float approachX=GameObject.Find("Layer1/Box").transform.position.x-1.7f;
            yield return r.Walk(P(approachX,-16.1f));yield return r.Walk(P(approachX,-17.72f));
            // Player walks into the dynamic crate from its west side; force application belongs to the real controller.
            yield return r.Walk(P(12.65f,-17.72f));yield return r.Wait(.5f);
            r.Mark("crate-on="+GameObject.Find("Layer1/Box").transform.position);r.Require(FinalFloorOne.Instance.BoxBlockingRight,"L1 crate blocks right lift before power");
        }
        static IEnumerator JumpToRight(FinalRoute r,bool fitMirror)
        {
            var f=FinalFloorOne.Instance;
            yield return r.Walk(P(11.8f,-3.6f));
            float end=Time.time+18;while(!f.LeftMotion.AtBottom&&Time.time<end)yield return null;
            r.Require(f.LeftMotion.AtBottom,"L1 cyclic left lift returns for boarding");
            yield return r.Walk(P(14.29f,-4.25f));
            end=Time.time+16;while(!f.LeftMotion.AtTop&&Time.time<end)yield return null;
            r.Require(r.Rig.Feet.y>9.5f,"L1 player physically rides left lift");
            if(fitMirror){yield return r.Use(f.MirrorSocket);yield return r.Wait(.2f);r.Require(f.FirstMirrorSolved,"L1 high mirror unlocks second lamp");}
            yield return r.Walk(P(14.29f,-9.5f),true);
        }
        static IEnumerator AscendRight(FinalRoute r)
        {
            var f=FinalFloorOne.Instance;
            // Get east of the crate, then push it west while staying on the deck.
            yield return r.Walk(P(15.1f,-16f));yield return r.Walk(P(15.1f,-17.72f));
            float until=Time.time+6;
            r.Rig.LookAt(r.Rig.Feet+Vector3.left+Vector3.up*1.62f);
            while(f.BoxBlockingRight&&Time.time<until){r.Rig.MovementInput=Vector2.up;yield return null;}
            r.Rig.MovementInput=Vector2.zero;
            r.Mark("crate="+GameObject.Find("Layer1/Box").transform.position);r.Require(!f.BoxBlockingRight,"L1 crate pushed off lift");
            // Already standing on the deck after pushing west; stay still while it moves.
            until=Time.time+12;while(!f.RightMotion.AtTop&&Time.time<until)yield return null;
            r.Require(f.RightMotion.AtTop&&r.Rig.Feet.y>10.5f,"L1 right lift carries body to Layer2 landing");
            yield return r.Walk(new Vector3(14.29f,11.4f,-17.72f));
        }
        public static IEnumerator First(FinalRoute r)
        {
            var f=FinalFloorOne.Instance;
            yield return RecordBridge(r);yield return Cross(r,true);
            yield return r.Walk(P(3.66f,-16.5f));yield return r.Use(f.PrimaryLamp);
            yield return r.Walk(P(5.29f,-16.5f));yield return r.Use(f.MirrorItem);
            if(!r.MissBox)yield return PushBoxOn(r);
            FinalPlayerEchoes.Instance.PlaySlot(0);yield return Cross(r,false);
            yield return r.Walk(P(14.29f,2.6f));yield return r.Use(f.LiftSocket);
            yield return JumpToRight(r,true);
            yield return r.Walk(P(8.3f,-12));yield return r.Use(f.BridgeLamp);
            FinalPlayerEchoes.Instance.PlaySlot(0);yield return Cross(r,false);
            yield return r.Walk(P(-6.9f,-3.6f));yield return r.Use(f.BridgeSocket);yield return r.Wait(.2f);
            r.Require(f.EBottomLit,"L1 E bottom is supplied by installed lamp");
            r.Require(!FinalPlayerEchoes.Instance.Echoes[0].Active,"L1 E beam dissolves bridge replay");
            yield return JumpToRight(r,false);
            if(r.MissBox)
            {
                r.Require(f.RightMotion.AtTop,"L1 missed-box condition reproduced");
                yield return r.Walk(P(-5.8f,-11.5f));yield return r.Use(f.ExtraLamp);
                yield return r.Walk(P(-6.2f,-10.2f));yield return r.Use(f.DarkSocket);yield return r.Wait(.2f);
                r.Require(f.DarkPassageOpen,"L1 rescue lamp opens dark passage");
                yield return DarkCross(r,false);
                yield return r.Walk(P(-6.9f,-3.6f));yield return r.Use(f.BridgeSocket);
                yield return RecordBridge(r);yield return Cross(r,true);yield return PushBoxOn(r);
                yield return r.Walk(P(-6.2f,-10.2f));yield return r.Use(f.DarkSocket);
                FinalPlayerEchoes.Instance.PlaySlot(0);yield return Cross(r,false);
                yield return r.Walk(P(-6.9f,-3.6f));yield return r.Use(f.BridgeSocket);yield return JumpToRight(r,false);
            }
            if(r.CarryExtra&&!f.ExtraLamp.InInventory){yield return r.Walk(P(-5.8f,-11.5f));yield return r.Use(f.ExtraLamp);}
            if(r.MissBox && !r.CarryExtra)
            {
                yield return r.Walk(P(-6.2f,-10.2f));
                yield return r.Use(f.DarkSocket);
            }
            r.Require(f.ExtraLamp.InInventory == r.CarryExtra, r.CarryExtra ? "L1 taking extra lamp upstairs" : "L1 leaving extra lamp downstairs");
            yield return AscendRight(r);
        }
        static IEnumerator DarkCross(FinalRoute r,bool toRight)
        {
            yield return r.Walk(P(-8.5f,toRight?-4.75f:-9.6f));
            yield return r.Walk(P(-10.7f,toRight?-4.75f:-9.6f));
            yield return r.Walk(P(-10.7f,toRight?-9.6f:-4.75f));
            yield return r.Walk(P(-8.5f,toRight?-9.6f:-4.75f));
        }
        public static IEnumerator Revisit(FinalRoute r)
        {
            var f=FinalFloorOne.Instance;
            // Upper route ends at the right platform landing. Drop to the same safe right-bank surface.
            yield return r.Walk(P(12.4f,-16.1f));
            if(!f.ExtraLamp.InInventory && f.ExtraLamp.Socket==null){yield return r.Walk(P(-5.8f,-11.5f));yield return r.Use(f.ExtraLamp);}
            yield return r.Walk(P(-6.2f,-10.2f));if(!f.DarkSocket.Installed)yield return r.Use(f.DarkSocket);
            yield return r.Wait(.2f);r.Require(f.DarkPassageOpen,"L1 revisit dark passage powered");
            yield return DarkCross(r,false);yield return r.Walk(P(-6.9f,-3.6f));yield return r.Use(f.BridgeSocket);
            yield return RecordBridge(r);yield return Cross(r,true);yield return PushBoxOn(r);
            yield return r.Walk(P(-6.2f,-10.2f));yield return r.Use(f.DarkSocket);
            FinalPlayerEchoes.Instance.PlaySlot(0);yield return Cross(r,false);
            yield return r.Walk(P(-6.9f,-3.6f));yield return r.Use(f.BridgeSocket);
            yield return r.Walk(P(1.46f,-2.8f));yield return r.Use(f.FinalSocket);yield return r.Wait(.2f);
            r.Require(f.EBottomLit&&f.FinalSupplyLit,"L1 two lamps restored after physical resource transport");
            yield return JumpToRight(r,false);yield return AscendRight(r);
        }
    }
}
#endif
