using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.Game
{
    public enum RecState { Prepare, Recording, Attempt, Complete }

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
        private static readonly string[] Numbers = { "Ⅰ", "Ⅱ", "Ⅲ" };

        private struct RecordedAction
        {
            public float Time;
            public MirrorCommand? Mirror;
            public CrateController Crate;
        }

        private sealed class Track
        {
            public readonly List<RecordedFrame> Frames = new List<RecordedFrame>();
            public readonly List<RecordedAction> Actions = new List<RecordedAction>();
            public int NextAction;

            public RecordedFrame At(float time)
            {
                int low = 0;
                int high = Frames.Count - 1;
                while (high - low > 1)
                {
                    int middle = (low + high) / 2;
                    if (Frames[middle].Time < time)
                        low = middle;
                    else
                        high = middle;
                }
                RecordedFrame a = Frames[low];
                RecordedFrame b = Frames[high];
                float t = Mathf.InverseLerp(a.Time, b.Time, time);
                return new RecordedFrame
                {
                    Position = Vector3.Lerp(a.Position, b.Position, t),
                    Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, t)
                };
            }
        }

        private Track _draft = new Track();
        private readonly List<Track> _saved = new List<Track>();
        private GhostActor[] _ghosts;
        private float _sampleClock;

        public RoomRuntime Room { get; private set; }
        public PlayerActor Player { get; private set; }
        public GhostActor Ghost => _ghosts[0];
        public IReadOnlyList<GhostActor> Ghosts => _ghosts;
        public GameApp App { get; private set; }
        public RecState State { get; private set; } = RecState.Prepare;
        public float Elapsed { get; private set; }
        public int TrackCount => _saved.Count;
        public int Capacity => Mathf.Clamp(Room != null ? Room.TrackCapacity : 1, 1, Numbers.Length);
        public bool HasTrack => TrackCount > 0;
        public bool ReplayBlocked { get; private set; }

        public void Setup(GameApp app, PlayerActor player, GhostActor[] ghosts)
        {
            App = app;
            Player = player;
            _ghosts = ghosts;
        }

        public void BindRoom(RoomRuntime room)
        {
            Room = room;
            _saved.Clear();
            ReturnToPrepare();
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || ReplayBlocked || (State != RecState.Recording && State != RecState.Attempt))
                return;

            bool recording = State == RecState.Recording;
            AdvanceReplay(recording ? Mathf.Min(Elapsed + deltaTime, MaxDuration) : Elapsed + deltaTime);
            if (!recording || ReplayBlocked)
                return;

            _sampleClock += deltaTime;
            if (_sampleClock >= SampleInterval)
            {
                _sampleClock %= SampleInterval;
                Sample();
            }

            if (Elapsed < MaxDuration)
                return;

            if (_draft.Frames.Count > 1 && Player.StandingOnStaticGround())
                SaveDraft();
            else
            {
                ReturnToPrepare();
                App.Toast("20 秒已到 · 本段结束位置不安全，已保留之前的记录");
            }
        }

        public void UseInteraction()
        {
            if (ReplayBlocked || State == RecState.Complete)
                return;

            if (Room.MirrorLight != null && Room.MirrorLight.IsNearStation(Player.transform.position))
            {
                UseMirrorLight();
                return;
            }

            foreach (CrateController crate in Room.Crates)
            {
                if (!crate.GuidedPush || !crate.NearHandle(Player.transform.position))
                    continue;
                bool started = crate.BeginGuidedPush(Player.transform.position, out string reason);
                if (started && State == RecState.Recording)
                {
                    Sample();
                    _draft.Actions.Add(new RecordedAction { Time = Elapsed, Crate = crate });
                }
                App.Toast(reason);
                return;
            }

            if (Room.MirrorLight != null)
                UseMirrorLight();
            else if (Room.Crates.Exists(crate => crate.GuidedPush))
                App.Toast("从 07 号箱的把手一侧靠近，按 E 推到秤位");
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
                _draft.Actions.Add(new RecordedAction { Time = Elapsed, Mirror = command.Value });
            }
            App.Toast(message);
        }

        public void ToggleRecord()
        {
            if (State == RecState.Recording)
                TrySave();
            else if (State == RecState.Prepare)
                BeginRecording();
            else if (State == RecState.Attempt)
                App.Toast("正式尝试中不能录制 · 从暂停菜单返回准备");
        }

        public void BeginRecording()
        {
            if (State == RecState.Complete)
                return;
            if (Capacity > 1 && TrackCount == Capacity)
            {
                App.Toast("记录已满 · 返回准备后按 Backspace 撤回最后一段");
                return;
            }

            ReturnToPrepare();
            State = RecState.Recording;
            _sampleClock = 0f;
            StartGhosts();
            App.LockCursor(true);
            Sample();
            App.Toast($"录制 {Numbers[ReplayCount]} · 站在静止地面按 R 保存（最长 20 秒）");
        }

        public bool TrySave()
        {
            if (State != RecState.Recording || ReplayBlocked)
                return false;
            if (!Player.StandingOnStaticGround())
            {
                App.Toast("需要站在静止地面才能保存");
                return false;
            }

            Sample();
            if (_draft.Frames.Count < 2)
            {
                App.Toast("这段太短，再走两步");
                return false;
            }

            SaveDraft();
            return true;
        }

        private void SaveDraft()
        {
            Sample();
            if (Capacity == 1)
                _saved.Clear();
            _saved.Add(_draft);
            int count = TrackCount;
            ReturnToPrepare();
            App.Toast(count < Capacity ? $"{Numbers[count - 1]} 已保存 · R 录下一段，F 试玩"
                : $"{Numbers[count - 1]} 已保存 · 按 F 开始尝试");
        }

        public void ReturnToPrepare()
        {
            ReplayBlocked = false;
            State = RecState.Prepare;
            Elapsed = 0f;
            _draft = new Track();
            foreach (Track track in _saved)
                track.NextAction = 0;
            foreach (GhostActor ghost in _ghosts)
                ghost.SetPresent(false);
            Room.ResetState();
            Player.Teleport(Room.Anchor, Room.AnchorYaw);
            Physics.SyncTransforms();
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
            State = RecState.Attempt;
            StartGhosts();
            App.LockCursor(true);
            App.Toast("尝试开始 · 所有残影从同一时刻出发");
        }

        public void RetryAttempt()
        {
            if (State == RecState.Complete)
                return;
            if (State == RecState.Recording || !HasTrack)
                ReturnToPrepare();
            if (HasTrack)
                BeginAttempt();
            App.Toast("本轮已重试 · 已保存录像保留");
        }

        public void UndoLastTrack()
        {
            if (State != RecState.Prepare || !HasTrack)
            {
                App.Toast("返回准备后才能撤回最后一段");
                return;
            }

            _saved.RemoveAt(TrackCount - 1);
            ReturnToPrepare();
            App.Toast($"已撤回 {Numbers[TrackCount]}");
        }

        public void ClearTrack()
        {
            if (State == RecState.Complete)
                return;
            _saved.Clear();
            ReturnToPrepare();
            App.Toast("本房记录已清空");
        }

        public void NotifyComplete()
        {
            State = RecState.Complete;
            Player.SetInputEnabled(false);
        }

        public void NotifyFell()
        {
            if (State == RecState.Recording)
            {
                ReturnToPrepare();
                App.Toast("这段录像作废（中途跌落）");
            }
            else if (Room.Ferry != null && State == RecState.Attempt)
            {
                RetryAttempt();
            }
            else
            {
                Player.Teleport(Room.Anchor, Room.AnchorYaw);
                App.Toast("你回到了起点 · 本轮录像保留");
            }
        }

        private int ReplayCount => State == RecState.Recording && Capacity == 1 ? 0 : TrackCount;

        private void StartGhosts()
        {
            for (int i = 0; i < ReplayCount; i++)
            {
                RecordedFrame start = _saved[i].At(0f);
                _ghosts[i].Apply(start.Position, start.Rotation);
                _ghosts[i].SetPresent(true);
            }
            Physics.SyncTransforms();
        }

        private void Sample()
        {
            var frame = new RecordedFrame
            {
                Time = Elapsed,
                Position = Player.transform.position,
                Rotation = Player.transform.rotation
            };
            List<RecordedFrame> frames = _draft.Frames;
            if (frames.Count > 0 && frames[frames.Count - 1].Time == frame.Time)
                frames[frames.Count - 1] = frame;
            else
                frames.Add(frame);
        }

        private void AdvanceReplay(float nextTime)
        {
            while (FindNextAction(nextTime, out int index))
            {
                Track track = _saved[index];
                RecordedAction action = track.Actions[track.NextAction];
                if (!MoveGhosts(action.Time))
                    return;
                track.NextAction++;
                Elapsed = action.Time;
                Transform actor = _ghosts[index].transform;
                string reason = "本房缺少镜光机关";
                bool applied = action.Mirror.HasValue
                    ? Room.MirrorLight != null && Room.MirrorLight.TryApply(action.Mirror.Value, actor, true, out reason)
                    : action.Crate.BeginGuidedPush(actor.position, out reason);
                if (!applied)
                {
                    Block(index, action.Mirror.HasValue ? action.Mirror.Value.ObjectId : "箱 07", reason);
                    return;
                }
            }

            if (MoveGhosts(nextTime))
                Elapsed = nextTime;
        }

        private bool FindNextAction(float limit, out int index)
        {
            index = -1;
            float next = float.PositiveInfinity;
            for (int i = 0; i < ReplayCount; i++)
            {
                Track track = _saved[i];
                if (track.NextAction == track.Actions.Count)
                    continue;
                float time = track.Actions[track.NextAction].Time;
                if (time <= limit && time < next)
                {
                    next = time;
                    index = i;
                }
            }
            return index >= 0;
        }

        private bool MoveGhosts(float time)
        {
            for (int i = 0; i < ReplayCount; i++)
            {
                RecordedFrame target = _saved[i].At(time);
                Mechanism barrier = Room.BlockingGate(_ghosts[i].transform.position, target.Position);
                if (barrier != null)
                {
                    Block(i, barrier.Id, "门叶挡住了当时的路线 · 检查 " + barrier.PlateId);
                    return false;
                }
            }
            for (int i = 0; i < ReplayCount; i++)
            {
                RecordedFrame target = _saved[i].At(time);
                _ghosts[i].Apply(target.Position, target.Rotation);
            }
            return true;
        }

        private void Block(int index, string item, string reason)
        {
            ReplayBlocked = true;
            App.ShowReplayConflict($"影子 {Numbers[index]} · {item}\n{reason}");
        }
    }
}
