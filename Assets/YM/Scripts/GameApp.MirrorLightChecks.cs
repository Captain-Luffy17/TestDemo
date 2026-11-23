using System;
using System.Collections;
using UnityEngine;

namespace YesterdaysMe.Game
{
    public partial class GameApp
    {
        private IEnumerator RunMirrorLightChecks(Action<string, bool> check)
        {
            StartLevel(LevelCatalog.MirrorLabIndex);
            yield return WaitUnscaled(0.5f);
            MirrorLightPuzzle puzzle = Room.MirrorLight;
            check("镜光测试房可载入，接收器和门初始关闭",
                puzzle != null && !puzzle.ReceiverLit && !puzzle.Gate.IsOpen);
            if (puzzle == null)
                yield break;

            UseAt(puzzle.MirrorHome, 2.05f);
            UseAt(puzzle.Rack, 2.05f);
            yield return WaitUnscaled(0.12f);
            check("只插镜，接收器不亮、门不打开", puzzle.MirrorMounted && !puzzle.ReceiverLit && !puzzle.Gate.IsOpen);

            Recording.ReturnToPrepare();
            UseAt(puzzle.LampHome, -2.05f);
            UseAt(puzzle.Socket, -2.05f);
            yield return WaitUnscaled(0.12f);
            check("只扣灯，直射不能打开镜光门", puzzle.LampDocked && !puzzle.ReceiverLit && !puzzle.Gate.IsOpen);

            UseAt(puzzle.MirrorHome, 2.05f);
            UseAt(puzzle.Rack, 2.05f);
            yield return WaitUnscaled(0.12f);
            check("先扣灯再插镜，同样能让反射光开门", puzzle.ReceiverLit && puzzle.Gate.IsOpen);
            check("准备区手动接通光路仍不能结算", !NotifyExitReached());

            Recording.UseMirrorLight();
            yield return WaitUnscaled(0.12f);
            check("翻到反向档，光离开接收器、门关闭", !puzzle.ReceiverLit && !puzzle.Gate.IsOpen);
            Recording.UseMirrorLight();
            yield return WaitUnscaled(0.12f);

            GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = new Vector3(8f, 1.24f, -1.4f);
            blocker.transform.localScale = new Vector3(0.5f, 0.5f, 0.2f);
            Physics.SyncTransforms();
            yield return WaitUnscaled(0.12f);
            check("实体遮挡入射束时门关闭", !puzzle.ReceiverLit && !puzzle.Gate.IsOpen);
            Destroy(blocker);
            yield return WaitUnscaled(0.12f);
            check("移走遮挡后光路重新接通", puzzle.ReceiverLit && puzzle.Gate.IsOpen);

            Recording.BeginRecording();
            yield return WalkToward(new Vector3(-0.5f, 0f, 2.05f), 2f);
            yield return WalkToward(new Vector3(puzzle.MirrorHome.position.x, 0f, 2.05f), 3f);
            Recording.UseMirrorLight();
            yield return WalkToward(new Vector3(puzzle.Rack.position.x, 0f, 2.05f), 3f);
            Recording.UseMirrorLight();
            yield return WaitUnscaled(0.15f);
            float recordedDuration = Recording.Elapsed;
            check("走左道取镜和插镜后在地面保存", puzzle.MirrorMounted && Recording.TrySave());
            if (!Recording.HasTrack)
                yield break;

            Recording.BeginRecording();
            Player.Teleport(new Vector3(0f, -9f, 0f), 90f);
            yield return WaitUnscaled(0.15f);
            check("重录跌落后保留上一段已存录像", Recording.State == RecState.Prepare && Recording.HasTrack);

            Recording.BeginAttempt();
            check("F 复位唯一的镜子和灯，回放从零开始",
                !puzzle.MirrorMounted && !puzzle.LampDocked && !puzzle.Gate.IsOpen && Recording.Elapsed == 0f);

            ToggleOverview();
            Vector3 echoBefore = Ghost.transform.position;
            yield return WaitUnscaled(0.25f);
            check("Tab 总览冻结记录时钟和影子位置",
                Recording.Elapsed == 0f && Ghost.transform.position == echoBefore);
            ToggleOverview();

            yield return WalkToward(new Vector3(-0.5f, 0f, -2.05f), 2f);
            yield return WalkToward(new Vector3(puzzle.LampHome.position.x, 0f, -2.05f), 3f);
            Recording.UseMirrorLight();
            yield return WalkToward(new Vector3(puzzle.Socket.position.x, 0f, -2.05f), 3f);
            Recording.UseMirrorLight();
            yield return WaitUnscaled(recordedDuration + 0.2f);
            check("残影插镜、本人扣灯后，实测反射光打开门",
                puzzle.MountedByEcho && puzzle.LampDocked && puzzle.ReceiverLit && puzzle.Gate.IsOpen);

            Recording.RetryAttempt();
            check("T 重试即时复位镜子、灯和门，保留记录",
                !puzzle.MirrorMounted && !puzzle.LampDocked && !puzzle.Gate.IsOpen && Recording.HasTrack);
            UseAt(puzzle.MirrorHome, 2.05f);
            yield return WaitUnscaled(recordedDuration + 0.2f);
            check("抢先取走同一只镜子会中断回放并停在冲突时刻",
                Recording.ReplayBlocked && Time.timeScale == 0f && !puzzle.MirrorMounted);

            Recording.RetryAttempt();
            Resume();
            UseAt(puzzle.LampHome, -2.05f);
            UseAt(puzzle.Socket, -2.05f);
            yield return WaitUnscaled(recordedDuration + 0.5f);
            check("再次重试可用原录像重复开门", puzzle.MountedByEcho && puzzle.Gate.IsOpen);

            yield return WalkToward(new Vector3(15.2f, 0f, -2.05f), 5f);
            check("本人实际穿门到出口并结算", LevelCompleted && Player.transform.position.x > 13.6f);
        }

        private void UseAt(Transform station, float lane)
        {
            Player.Teleport(new Vector3(station.position.x, 0.05f, lane), 90f);
            Recording.UseMirrorLight();
        }
    }
}
