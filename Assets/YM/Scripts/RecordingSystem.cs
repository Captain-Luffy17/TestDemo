using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.Game
{
    public enum RecState
    {
        Prepare,
        Recording,
        Attempt,
        Complete
    }

    public struct RecordedFrame
    {
        public float Time;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    public class RecordingSystem : MonoBehaviour
    {
        public const float MaxDuration = 20f;
        public const float SampleInterval = 0.02f;

        private struct TimedMirrorCommand
        {
            public float Time;
            public MirrorCommand Command;
        }

        private readonly List<RecordedFrame> _draftFrames = new List<RecordedFrame>();
        private readonly List<TimedMirrorCommand> _draftCommands = new List<TimedMirrorCommand>();
        private readonly List<RecordedFrame> _savedFrames = new List<RecordedFrame>();
        private readonly List<TimedMirrorCommand> _savedCommands = new List<TimedMirrorCommand>();
        private float _sampleClock;
        private int _nextCommand;

        public RoomRuntime Room { get; private set; }
        public PlayerActor Player { get; private set; }
        public GhostActor Ghost { get; private set; }
        public GameApp App { get; private set; }
        public RecState State { get; private set; } = RecState.Prepare;
        public float Elapsed { get; private set; }
        public bool HasTrack => _savedFrames.Count > 1;
        public bool ReplayBlocked { get; private set; }

        public void Setup(GameApp app, PlayerActor player, GhostActor ghost)
        {
            App = app;
            Player = player;
            Ghost = ghost;
        }

        public void BindRoom(RoomRuntime room)
        {
            Room = room;
            _savedFrames.Clear();
            _savedCommands.Clear();
            _draftFrames.Clear();
            _draftCommands.Clear();
            Ghost.SetPresent(false);
            ReplayBlocked = false;
            State = RecState.Prepare;
            Elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || ReplayBlocked)
                return;

            if (State == RecState.Recording)
            {
                Elapsed = Mathf.Min(Elapsed + deltaTime, MaxDuration);
                _sampleClock += deltaTime;
                if (_sampleClock >= SampleInterval)
                {
                    _sampleClock %= SampleInterval;
                    Sample();
                }

                if (Elapsed >= MaxDuration)
                {
                    if (CanSave())
                        SaveDraft("20 秒已到 · 自动保存");
                    else
                    {
                        ReturnToPrepare();
                        App.Toast("20 秒已到 · 结束位置不安全或记录过短，本段作废");
                    }
                }
            }
            else if (State == RecState.Attempt)
            {
                AdvanceReplay(Elapsed + deltaTime);
            }
        }

        public void UseMirrorLight()
        {
            if (Room.MirrorLight == null || ReplayBlocked || State == RecState.Complete)
                return;

            bool recording = State == RecState.Recording;
            Room.MirrorLight.Use(Player.transform, recording, out MirrorCommand? command, out string message);
            if (recording && command.HasValue)
            {
                Sample();
                _draftCommands.Add(new TimedMirrorCommand { Time = Elapsed, Command = command.Value });
            }
            App.Toast(message);
        }

        public void ToggleRecord()
        {
            switch (State)
            {
                case RecState.Recording:
                    TrySave();
                    break;
                case RecState.Prepare:
                    BeginRecording();
                    break;
                case RecState.Attempt:
                    App.Toast("正式尝试中不能录制 · 从暂停菜单返回准备");
                    break;
            }
        }

        public void BeginRecording()
        {
            if (State == RecState.Complete)
                return;

            ReturnToPrepare();
            State = RecState.Recording;
            _sampleClock = 0f;
            App.LockCursor(true);
            Sample();
            App.Toast("录制中 · 站到静止地面按 R 保存（最长 20 秒）");
        }

        public bool TrySave()
        {
            if (State != RecState.Recording)
                return false;

            if (!Player.StandingOnStaticGround())
            {
                App.Toast("需要站在静止地面才能保存 · 桥面和门都不算");
                return false;
            }

            Sample();
            if (_draftFrames.Count < 2)
            {
                App.Toast("这段太短，再走两步");
                return false;
            }

            SaveDraft("Ⅰ 已保存 · 按 F 开始尝试");
            return true;
        }

        private bool CanSave()
        {
            return _draftFrames.Count > 1 && Player.StandingOnStaticGround();
        }

        private void SaveDraft(string message)
        {
            Sample();
            _savedFrames.Clear();
            _savedFrames.AddRange(_draftFrames);
            _savedCommands.Clear();
            _savedCommands.AddRange(_draftCommands);
            ReturnToPrepare();
            App.Toast(message);
        }

        public void ReturnToPrepare()
        {
            ReplayBlocked = false;
            State = RecState.Prepare;
            Elapsed = 0f;
            _nextCommand = 0;
            _draftFrames.Clear();
            _draftCommands.Clear();
            Ghost.SetPresent(false);
            Room.ResetState();
            Player.Teleport(Room.Anchor, Room.AnchorYaw);
        }

        public void BeginAttempt()
        {
            if (State == RecState.Complete)
                return;
            if (State == RecState.Recording)
            {
                App.Toast("先按 R 保存本段录像");
                return;
            }
            if (!HasTrack)
            {
                App.Toast("还没有记录 · 先在准备区按 R 录一段");
                return;
            }

            ReturnToPrepare();
            Ghost.SetPresent(true);
            State = RecState.Attempt;
            ApplyGhostAt(0f);
            App.LockCursor(true);
            App.Toast("尝试开始 · 过去的你从 0 秒出发");
        }

        public void RetryAttempt()
        {
            if (State == RecState.Complete)
                return;
            if (!HasTrack)
            {
                App.Toast("还没有记录可以重放");
                return;
            }
            if (State == RecState.Recording)
                ReturnToPrepare();
            BeginAttempt();
            App.Toast("本轮已重试 · 录像保留");
        }

        public void ClearTrack()
        {
            if (State == RecState.Complete)
                return;

            _savedFrames.Clear();
            _savedCommands.Clear();
            ReturnToPrepare();
            App.Toast("本房记录已清空");
        }

        public void NotifyComplete()
        {
            State = RecState.Complete;
            Player.SetInputEnabled(false);
            Ghost.SetPresent(HasTrack);
            if (HasTrack)
                ApplyGhostAt(Elapsed);
        }

        public void NotifyFell()
        {
            if (State == RecState.Recording)
            {
                ReturnToPrepare();
                App.Toast("这段录像作废（中途跌落）");
            }
            else
            {
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
                App.Toast("你回到了起点 · 本轮录像保留");
            }
        }

        private void Sample()
        {
            var frame = new RecordedFrame
            {
                Time = Elapsed,
                Position = Player.transform.position,
                Rotation = Player.transform.rotation
            };
            if (_draftFrames.Count > 0 && _draftFrames[_draftFrames.Count - 1].Time == frame.Time)
                _draftFrames[_draftFrames.Count - 1] = frame;
            else
                _draftFrames.Add(frame);
        }

        private void AdvanceReplay(float nextTime)
        {
            while (_nextCommand < _savedCommands.Count && _savedCommands[_nextCommand].Time <= nextTime)
            {
                TimedMirrorCommand step = _savedCommands[_nextCommand++];
                ApplyGhostAt(step.Time);
                string reason = "本房缺少镜光机关";
                if (Room.MirrorLight != null &&
                    Room.MirrorLight.TryApply(step.Command, Ghost.transform, true, out reason))
                    continue;

                Elapsed = step.Time;
                ReplayBlocked = true;
                App.ShowReplayConflict($"影子 Ⅰ · {step.Command.ObjectId} → {step.Command.TargetId}\n{reason}");
                return;
            }

            Elapsed = nextTime;
            ApplyGhostAt(Elapsed);
        }

        private void ApplyGhostAt(float time)
        {
            RecordedFrame first = _savedFrames[0];
            RecordedFrame last = _savedFrames[_savedFrames.Count - 1];
            float t = Mathf.Clamp(time, first.Time, last.Time);
            int index = 1;
            while (index < _savedFrames.Count - 1 && _savedFrames[index].Time < t)
                index++;

            RecordedFrame a = _savedFrames[index - 1];
            RecordedFrame b = _savedFrames[index];
            float between = Mathf.InverseLerp(a.Time, b.Time, t);
            Ghost.Apply(Vector3.Lerp(a.Position, b.Position, between),
                Quaternion.Slerp(a.Rotation, b.Rotation, between));
        }
    }
}
