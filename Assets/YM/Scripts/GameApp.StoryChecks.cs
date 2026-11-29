using System;
using System.Collections;
using UnityEngine;

namespace YesterdaysMe.Game
{
    public partial class GameApp
    {
        private IEnumerator RunStoryChecks(Action<string, bool> check)
        {
            yield return Load("L0");
            yield return Walk(4f, 0f);
            check("L0 踩板时桥伸出，前厅门仍关", MechanismById("BR").IsOpen && !Room.Goals.ExitReady);
            yield return Walk(7f, -0.7f);
            yield return WaitUnscaled(0.25f);
            check("L0 松开后桥收回，前厅门开启", !MechanismById("BR").IsOpen && Room.Goals.ExitReady);
            yield return Walk(11f, -0.7f);
            check("L0 本人穿门并可接到 L1", LevelCompleted && CurrentLevel.NextLevelId == "L1");

            yield return Load("L2");
            Recording.BeginRecording();
            yield return RecordMirror(15f);
            yield return WaitUnscaled(0.15f);
            check("L2 可录下取镜、插镜及末位占住 A", Recording.TrySave());
            Recording.BeginAttempt();
            yield return WaitUnscaled(5.6f);
            check("L2 仅有残影和 A 时门关闭", Room.FindPlate("A").Pressed && !Room.Goals.ExitReady);
            yield return DockLamp();
            check("L2 A 占位加真实反射光时出口放行", Room.Goals.ExitReady && Room.MirrorLight.MountedByEcho);
            yield return CaptureStoryRoom("L2-mirror-and-plate");
            yield return Walk(20.2f, -2.05f);
            check("L2 本人沿右路实际通关", LevelCompleted);

            yield return Load("L2");
            Recording.BeginRecording();
            yield return RecordMirror(null);
            yield return WaitUnscaled(0.18f);
            check("L2 可保存只插镜未压 A 的反例", Recording.TrySave());
            Recording.BeginAttempt();
            yield return DockLamp();
            yield return WaitUnscaled(4f);
            check("L2 接收器亮但 A 没人时门仍关", Room.MirrorLight.ReceiverLit &&
                !Room.Goals.ExitReady && !Room.Goals.ExitGate.IsOpen);

            yield return Load("L3");
            Recording.BeginRecording();
            yield return Walk(2.55f, -1.5f);
            yield return Walk(2.55f, -4.65f);
            yield return Walk(3.5f, -4.65f);
            yield return WaitUnscaled(0.25f);
            check("L3 从楼梯到下层压板，并能保存", Room.FindPlate("A").Pressed && Recording.TrySave());
            Recording.BeginAttempt();
            yield return Walk(21.6f, -0.05f, 7f);
            yield return Walk(21.6f, 7.95f);
            yield return Walk(5.45f, 7.95f, 7f);
            check("L3 本人沿固定横桥转到后廊，从正确侧进门", LevelCompleted);

            yield return Load("L5");
            CrateController crate = Room.Crates[0];
            Recording.BeginRecording();
            yield return Walk(1f, 3f);
            yield return Walk(5f, 3f);
            Recording.UseInteraction();
            yield return WaitUnscaled(0.70f);
            check("L5 箱子滑行中，秤保持空载", crate.transform.position.x > crate.StartPosition.x &&
                !Room.FindPlate("W").Pressed);
            check("L5 滑行中重复发起推箱不会生成第二只箱",
                !crate.BeginGuidedPush(Player.transform.position, out _) && Room.Crates.Count == 1);
            ToggleOverview();
            Vector3 stoppedBox = crate.transform.position;
            yield return WaitUnscaled(0.2f);
            check("L5 总览暂停时实体箱留在同一位置", crate.transform.position == stoppedBox);
            ToggleOverview();
            yield return Walk(5.25f, 1.6f);
            yield return Walk(16.5f, 1.6f);
            yield return Walk(16.5f, 3f);
            yield return WaitUnscaled(0.20f);
            check("L5 箱子到站可离开并保存", crate.Seated && Room.FindPlate("A").Pressed && Recording.TrySave());
            Recording.BeginAttempt();
            check("L5 重试起点是同一只未移动的箱", Room.Crates.Count == 1 &&
                crate.transform.position == crate.StartPosition && !Room.FindPlate("W").Pressed);
            Player.Teleport(new Vector3(5f, 0.05f, 3f), 90f);
            Recording.UseInteraction();
            yield return WaitUnscaled(3f);
            check("L5 抢先推唯一的箱会在残影动作时提示冲突", Recording.ReplayBlocked &&
                Time.timeScale == 0f && Room.Crates.Count == 1);
            Recording.RetryAttempt();
            Resume();
            yield return Walk(19f, -2.6f, 7f);
            yield return WaitUnscaled(2.6f);
            check("L5 残影离箱后，箱仍压秤且 A 有人", !Recording.ReplayBlocked && crate.Seated &&
                Room.FindPlate("W").Pressed && Room.FindPlate("A").Pressed && Room.Goals.ExitGate.IsOpen);
            yield return Walk(21.2f, -2.6f);
            check("L5 本人走围网外侧通关", LevelCompleted);

            yield return Load("L6");
            Recording.BeginRecording();
            yield return Walk(0.5f, 7.5f);
            yield return Walk(6f, 7.5f);
            yield return Until(8.5f);
            yield return Walk(7.6f, 7.5f);
            yield return WaitUnscaled(0.18f);
            check("L6 Ⅰ录下压 A 后离开", Room.FindPlate("A").Released && Recording.TrySave());
            Recording.BeginRecording();
            yield return Walk(0.5f, 2.58f);
            yield return Walk(8.4f, 2.58f);
            yield return Until(4.7f);
            yield return Walk(15.5f, 2.58f);
            yield return WaitUnscaled(0.22f);
            check("L6 Ⅱ录制时借用Ⅰ通过 GA 并留在 B", Ghost.Present && Room.FindPlate("B").Pressed && Recording.TrySave());
            Mechanism dependencyGate = MechanismById("GA");
            dependencyGate.PlateId = "测试断电";
            Recording.BeginAttempt();
            yield return WaitUnscaled(6.6f);
            check("L6 闸门断电时，Ⅱ停在实体门前且共同时钟暂停", Recording.ReplayBlocked &&
                Time.timeScale == 0f && Recording.Ghosts[1].transform.position.x < dependencyGate.transform.position.x);
            dependencyGate.PlateId = "A";
            Recording.RetryAttempt();
            Resume();
            yield return Walk(19.8f, -2.69f, 12f);
            yield return Walk(22.4f, -2.69f);
            check("L6 双影共同时钟，B 占住且 A 释放后通关", Recording.TrackCount == 2 &&
                Recording.Ghosts[1].Present && LevelCompleted);

            yield return Load("L7");
            Recording.BeginRecording();
            yield return Walk(0.5f, 7.5f);
            yield return Walk(4f, 7.5f);
            yield return Walk(10f, 7.5f);
            yield return Until(12.0f);
            yield return Walk(11.9f, 7.5f);
            yield return WaitUnscaled(0.15f);
            check("L7 Ⅰ录下 A 锁存、压 B 后松开", Room.FindPlate("A").WasPressed &&
                Room.FindPlate("B").Released && Recording.TrySave());
            Recording.BeginRecording();
            yield return Walk(0.6f, 2.55f);
            yield return Walk(20f, 2.55f, 6f);
            yield return Until(7.0f);
            check("L7 Ⅱ录下 C 持续占位", Room.FindPlate("C").Pressed && Recording.TrySave());
            Recording.BeginAttempt();
            yield return Until(9.0f);
            check("L7 已供电且 C 在呼车，但 B 压着时不发车", Room.FindPlate("A").WasPressed &&
                Room.FindPlate("C").Pressed && Room.FindPlate("B").Pressed && !Room.Ferry.Departed);
            yield return Until(13.4f);
            check("L7 三条件成立后空车也会发出并报错过", Room.Ferry.Departed && Room.Ferry.Missed);
            Recording.RetryAttempt();
            yield return Walk(17.75f, -2.63f, 7f);
            yield return Until(14f);
            ToggleOverview();
            Vector3 stopped = Room.Ferry.Carrier.position;
            Vector3 feet = Player.transform.position;
            yield return WaitUnscaled(0.3f);
            check("L7 Tab 同时冻结残影、渡车和乘客", Room.Ferry.Carrier.position == stopped &&
                Player.transform.position == feet && !Room.Ferry.Missed);
            ToggleOverview();
            yield return Until(19.7f);
            check("L7 乘客随车到岸", Room.Ferry.ArrivedWithPassenger && Room.Goals.ExitReady);
            yield return CaptureStoryRoom("L7-ferry-arrival");
            yield return Walk(31.65f, -2.63f);
            check("L7 实际下车通过出口", LevelCompleted);

            yield return Load("L8Solo");
            Recording.BeginRecording();
            yield return RecordMirror(14.5f);
            yield return WaitUnscaled(0.2f);
            check("L8 单影可录下不离 A 的反例", Recording.TrySave());
            Recording.BeginAttempt();
            yield return DockLamp();
            yield return Walk(17f, -2.05f);
            yield return WaitUnscaled(4f);
            check("L8 单影一直占 A 时，有反光仍锁住出口", Room.MirrorLight.ReceiverLit &&
                Room.FindPlate("A").Pressed && !Room.Goals.ExitReady);
            Recording.ReturnToPrepare();
            Recording.BeginRecording();
            yield return RecordMirror(14.5f);
            yield return Until(11.5f);
            yield return Walk(16.5f, 3f);
            yield return WaitUnscaled(0.2f);
            check("L8 单影成功重录，离开 A 后保存并覆盖原段", Recording.TrySave() && Recording.TrackCount == 1);
            Recording.BeginAttempt();
            yield return DockLamp();
            yield return Walk(18f, -2.05f, 6f);
            yield return Until(12.4f);
            check("L8 单影本人过检修闸后，光与释放允许开出口", Room.Goals.ExitReady && !Room.FindPlate("A").Pressed);
            yield return Walk(22.7f, -2.05f);
            check("L8 单影实际通关并留下一个窗后残影", LevelCompleted && _endingEchoes.Count == 1);
            yield return Load("Epilogue");
            check("尾声窗后呈现单影版实际留下的残影", _ghosts[0].Present && !_ghosts[1].Present && !_ghosts[2].Present);
            yield return Walk(13.4f, -1.4f);
            check("尾声本人走出最后一扇门", LevelCompleted);

            yield return Load("L8");
            Recording.BeginRecording();
            yield return RecordMirror(14.5f);
            yield return Until(12.0f);
            yield return Walk(16.6f, 3f);
            yield return WaitUnscaled(0.18f);
            check("L8 Ⅰ插镜、压 A 并释放", Room.FindPlate("A").Released && Recording.TrySave());
            Recording.BeginRecording();
            yield return Walk(0f, 7.5f);
            yield return Walk(6.4f, 7.5f);
            yield return Until(6.8f);
            yield return Walk(13.2f, 7.5f);
            yield return WaitUnscaled(0.2f);
            check("L8 Ⅱ借Ⅰ开 GA 后占住 B", Room.FindPlate("B").Pressed && Recording.TrySave());
            Recording.BeginRecording();
            yield return Walk(0f, 7.5f);
            yield return Walk(6.4f, 7.5f);
            yield return Until(6.8f);
            yield return Walk(15.4f, 7.5f);
            yield return Until(10.8f);
            yield return Walk(20.5f, 7.5f);
            yield return Until(14.4f);
            yield return Walk(22.6f, 7.5f);
            yield return WaitUnscaled(0.18f);
            check("L8 Ⅲ借前两段开 GA 和 GB 后留下呼车", Room.FindPlate("C").Pressed &&
                Recording.TrySave() && Recording.TrackCount == 3);
            Recording.BeginRecording();
            check("满槽拒绝覆盖，先撤回最新段", Recording.TrackCount == 3 && Recording.State == RecState.Prepare);
            Recording.BeginAttempt();
            yield return DockLamp();
            yield return Walk(12.0f, -3.45f);
            Recording.UseInteraction();
            yield return Walk(12f, -1.48f);
            yield return Walk(22.9f, -1.48f);
            yield return Walk(24.43f, -2.63f);
            yield return Until(16.3f);
            check("L8 完整版三影同播，箱到秤、B 占位、A 已释放、渡车带人发出",
                _ghosts[2].Present && Room.FindPlate("W").Pressed && Room.FindPlate("B").Pressed &&
                Room.FindPlate("A").Released && Room.Ferry.Departed && !Room.Ferry.Missed && Room.MirrorLight.ReceiverLit);
            yield return Until(21.6f);
            check("L8 完整版抵岸后四项条件同时有效，出口开", Room.Goals.ExitReady && Room.Goals.ExitGate.IsOpen);
            yield return CaptureStoryRoom("L8-three-echoes");
            yield return Walk(38.6f, -2.63f, 6f);
            check("L8 完整版本人实际通关并留下三个残影", LevelCompleted && _endingEchoes.Count == 3);
            yield return Load("Epilogue");
            check("尾声窗后三个残影均来自终关已存轨迹", Array.TrueForAll(_ghosts, ghost => ghost.Present));
            yield return Walk(13.4f, -1.4f);
            check("三影版尾声可以继续走到结束", LevelCompleted);
        }

        private IEnumerator CaptureStoryRoom(string name)
        {
            if (string.IsNullOrEmpty(_shotsDir))
                yield break;

            ToggleOverview();
            yield return WaitUnscaled(0.2f);
            yield return Shot(name);
            ToggleOverview();
        }

        private IEnumerator Load(string id)
        {
            StartLevel(id);
            yield return WaitUnscaled(0.55f);
        }

        private IEnumerator Walk(float x, float z, float timeout = 4f)
        {
            yield return WalkToward(new Vector3(x, 0f, z), timeout);
        }

        private IEnumerator Until(float time)
        {
            float deadline = Time.unscaledTime + Mathf.Max(1f, time - Recording.Elapsed + 0.6f);
            while (Recording.Elapsed < time && Time.unscaledTime < deadline &&
                !LevelCompleted && !Recording.ReplayBlocked && Recording.State != RecState.Prepare)
                yield return null;
        }

        private IEnumerator RecordMirror(float? plate)
        {
            yield return Walk(0f, 2.05f);
            yield return Walk(3.9f, 2.05f);
            Recording.UseInteraction();
            yield return Walk(8f, 2.05f);
            Recording.UseInteraction();
            if (plate.HasValue)
            {
                yield return Walk(plate.Value, 2.05f);
                yield return Walk(plate.Value, 3f);
            }
        }

        private IEnumerator DockLamp()
        {
            yield return Walk(0f, -2.05f);
            yield return Walk(3.9f, -2.05f);
            Recording.UseInteraction();
            yield return Walk(8f, -2.05f);
            Recording.UseInteraction();
            yield return WaitUnscaled(0.65f);
        }
    }
}
