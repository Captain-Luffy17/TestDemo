// 录制与回放：这是整部游戏的心跳。
// 规则（按提案简化到单槽）：
// 1. 准备区按 R：回到起点、清空旧录像、开始录一段（最长 20 秒）。
// 2. 录制中按 R：只有站在静止地面才保存；否则继续录或作废。
// 3. 按 F：整间房复位，本人从起点走另一条路；已保存的过去从 0 秒同时重演。
// 4. 轨迹播完，影子留在最后一帧，仍然可以压住回声板。
// 5. T 重试本轮；Backspace 清空本房记录。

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

        public RoomRuntime Room { get; private set; }
        public PlayerActor Player { get; private set; }
        public GhostActor Ghost { get; private set; }
        public GameApp App { get; private set; }

        public RecState State { get; private set; } = RecState.Prepare;
        public float Elapsed { get; private set; }
        public bool HasTrack => _track != null && _track.Count > 1;

        private readonly List<RecordedFrame> _track = new List<RecordedFrame>();
        private float _sampleClock;

        public void Setup(GameApp app, PlayerActor player, GhostActor ghost)
        {
            App = app;
            Player = player;
            Ghost = ghost;
        }

        public void BindRoom(RoomRuntime room)
        {
            Room = room;
            State = RecState.Prepare;
            Elapsed = 0f;
            _track.Clear();
            Ghost.SetPresent(false);
        }

        private void Update()
        {
            if (State == RecState.Recording)
            {
                Elapsed += Time.deltaTime;
                _sampleClock += Time.deltaTime;
                if (_sampleClock >= SampleInterval)
                {
                    _sampleClock = 0f;
                    Sample();
                }
                if (Elapsed >= MaxDuration)
                    FinishSegmentAtLimit();
            }
            else if (State == RecState.Attempt)
            {
                Elapsed += Time.deltaTime;
                ApplyGhostAt(Elapsed, true);
            }
        }

        // ───────────────────────── 玩家操作 ─────────────────────────

        public void ToggleRecord()
        {
            if (State == RecState.Complete) return;

            if (State == RecState.Recording)
            {
                TrySave();
                return;
            }

            if (State == RecState.Attempt)
            {
                App.Toast("正式尝试中不能录制；按 T 重试本轮");
                return;
            }

            BeginRecording();
        }

        public void BeginRecording()
        {
            if (State == RecState.Complete) return;
            _track.Clear();
            _sampleClock = 0f;
            Elapsed = 0f;
            State = RecState.Recording;
            Ghost.SetPresent(false);
            Room.ResetState();
            Player.Teleport(Room.Anchor, Room.AnchorYaw);
            App.LockCursor(true);
            Sample();
            App.Toast("录制中 · 站到静止地面按 R 保存（最长 20 秒）");
        }

        public bool TrySave()
        {
            if (State != RecState.Recording)
                return false;

            Sample();
            if (!Player.StandingOnStaticGround())
            {
                App.Toast("需要站在静止地面才能保存 · 桥面和门都不算");
                return false;
            }

            if (_track.Count < 2)
            {
                App.Toast("这段太短，再走两步");
                return false;
            }

            State = RecState.Prepare;
            Elapsed = 0f;
            Ghost.SetPresent(false);
            App.Toast("Ⅰ 已保存 · 按 F 开始尝试：你走另一条路，过去从 0 秒重演");
            return true;
        }

        public void BeginAttempt()
        {
            if (State == RecState.Complete) return;
            if (!HasTrack)
            {
                App.Toast("还没有记录 · 先在准备区按 R 录一段");
                return;
            }

            Room.ResetState();
            Player.Teleport(Room.Anchor, Room.AnchorYaw);
            Ghost.SetPresent(true);
            State = RecState.Attempt;
            Elapsed = 0f;
            ApplyGhostAt(0f, false);
            App.LockCursor(true);
            App.Toast("尝试开始 · 过去的你从 0 秒出发");
        }

        public void RetryAttempt()
        {
            if (State == RecState.Complete) return;
            if (!HasTrack)
            {
                App.Toast("还没有记录可以重放");
                return;
            }
            BeginAttempt();
            App.Toast("本轮已重试 · 录像保留");
        }

        public void ClearTrack()
        {
            if (State == RecState.Complete) return;
            _track.Clear();
            State = RecState.Prepare;
            Elapsed = 0f;
            Ghost.SetPresent(false);
            if (Room != null)
            {
                Room.ResetState();
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
            }
            App.Toast("本房记录已清空");
        }

        public void NotifyComplete()
        {
            State = RecState.Complete;
            Player.SetInputEnabled(false);
            Ghost.SetPresent(HasTrack);
            if (HasTrack)
                ApplyGhostAt(Mathf.Min(Elapsed, _track[_track.Count - 1].Time), false);
        }

        /// <summary>录制中跌落：这段作废，不让一次“瞬移”混进录像。</summary>
        public void NotifyFell()
        {
            if (State == RecState.Recording)
            {
                _track.Clear();
                State = RecState.Prepare;
                Elapsed = 0f;
                Room.ResetState();
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
                App.Toast("这段录像作废（中途跌落）");
            }
            else
            {
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
                App.Toast("你回到了起点 · 本轮录像保留");
            }
        }

        // ───────────────────────── 采样与回放 ─────────────────────────

        private void Sample()
        {
            _track.Add(new RecordedFrame
            {
                Time = Elapsed,
                Position = Player.transform.position,
                Rotation = Player.transform.rotation
            });
        }

        private void FinishSegmentAtLimit()
        {
            if (Player.StandingOnStaticGround() && _track.Count > 1)
            {
                State = RecState.Prepare;
                Elapsed = 0f;
                App.Toast("20 秒已到 · 自动保存（结束位置在静止地面）");
            }
            else
            {
                _track.Clear();
                State = RecState.Prepare;
                Elapsed = 0f;
                Room.ResetState();
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
                App.Toast("20 秒已到 · 结束位置不安全，本段作废");
            }
        }

        /// <summary>按共同时间取两帧之间插值；超过末帧就停在末帧，不再消失。</summary>
        private void ApplyGhostAt(float time, bool clampToEnd)
        {
            if (_track.Count == 0)
            {
                Ghost.SetPresent(false);
                return;
            }

            float t = Mathf.Clamp(time, _track[0].Time, _track[_track.Count - 1].Time);
            int index = 1;
            while (index < _track.Count && _track[index].Time < t)
                index++;

            RecordedFrame a = _track[index - 1];
            RecordedFrame b = _track[Mathf.Min(index, _track.Count - 1)];
            float between = b.Time > a.Time ? (t - a.Time) / (b.Time - a.Time) : 0f;
            Ghost.Apply(Vector3.Lerp(a.Position, b.Position, between),
                Quaternion.Slerp(a.Rotation, b.Rotation, between));

            if (time >= _track[_track.Count - 1].Time && clampToEnd)
            {
                RecordedFrame last = _track[_track.Count - 1];
                Ghost.Apply(last.Position, last.Rotation);
            }
        }
    }
}
