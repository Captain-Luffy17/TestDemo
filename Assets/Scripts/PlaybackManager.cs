using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public enum PlaybackState
    {
        Idle,
        Recording,
        Saved,
        Playing
    }

    [Serializable]
    public struct RecordedFrame
    {
        public float time;
        public Vector3 position;
        public Quaternion rotation;
        public TianMotionFrame motion;

        public RecordedFrame(float timestamp, Transform source)
        {
            time = timestamp;
            position = source.position;
            rotation = source.rotation;
            motion = TianMotionFrame.Idle;
        }
    }

    public class PlaybackManager : MonoBehaviour
    {
        private const float MaximumRecordingDuration = 20f;
        private const int MaximumGhostSlots = 9;

        public static PlaybackManager Instance { get; private set; }

        [Header("Recording")]
        [SerializeField, Range(0.1f, MaximumRecordingDuration)] private float maxRecordingDuration = MaximumRecordingDuration;
        [SerializeField, Range(0, MaximumGhostSlots)] private int ghostSlotCount = MaximumGhostSlots;
        [SerializeField] private int playerLayer = 8;
        [SerializeField] private int ghostLayer = 9;
        [SerializeField] private int mechanismLayer = 10;

        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private GhostPlayback[] ghostSlots;
        [SerializeField] private Text statusText;

        private readonly List<List<RecordedFrame>> tracks = new List<List<RecordedFrame>>();
        private readonly List<RecordedFrame> recordingFrames = new List<RecordedFrame>();
        private float recordingElapsed;
        private TianCharacterMotion characterMotion;
        private PlaybackState state;
        private int activeSlot;
        [SerializeField] private string interruptedHint = "升降平台正在移动，录制已停止";
        [SerializeField] private string unavailableHint = "升降平台正在移动，无法录制残影";
        private string hint = string.Empty;
        private MovingPlatform ridingPlatform;
        private float ridingPlatformY;
        private bool ridingMotion;
        private float ridingMotionUntil;

        public float Elapsed => recordingElapsed;
        public float MaxRecordingDuration => maxRecordingDuration;
        public PlaybackState State => state;
        public bool HasRecording
        {
            get
            {
                for (int i = 0; i < Mathf.Min(ghostSlotCount, tracks.Count); i++)
                {
                    if (tracks[i].Count > 0)
                        return true;
                }

                return false;
            }
        }
        public bool IsPlaying => AnyGhostPlaying();
        public int GhostSlotCount => ghostSlotCount;
        public int ActiveSlot => activeSlot;
        public string Hint => hint;
        public float SlotDuration(int i) => i >= 0 && i < tracks.Count && tracks[i].Count > 0 ? tracks[i][tracks[i].Count - 1].time : 0f;
        public bool SlotHasRecording(int i) => i >= 0 && i < ghostSlotCount && i < tracks.Count && tracks[i].Count > 0;
        public bool SlotPlaying(int i) => ghostSlots != null && i >= 0 && i < ghostSlotCount && i < ghostSlots.Length && ghostSlots[i] && ghostSlots[i].IsPlaybackActive;
        public float SlotFinishedAt(int i) => ghostSlots != null && i >= 0 && i < ghostSlotCount && i < ghostSlots.Length && ghostSlots[i]
            ? ghostSlots[i].LastFinishedAt : float.NegativeInfinity;
        public float SlotRemaining(int i) => SlotPlaying(i) ? Mathf.Max(0f, SlotDuration(i) - ghostSlots[i].Elapsed) : 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            maxRecordingDuration = Mathf.Clamp(maxRecordingDuration, 0.1f, MaximumRecordingDuration);
            Physics.IgnoreLayerCollision(ghostLayer, 0, true);
            Physics.IgnoreLayerCollision(ghostLayer, playerLayer, true);
            Physics.IgnoreLayerCollision(ghostLayer, ghostLayer, true);
            Physics.IgnoreLayerCollision(ghostLayer, mechanismLayer, false);
        }

        private void Start()
        {
            if (player == null)
                player = FindObjectOfType<PlayerController>();
            if (ghostSlots == null || ghostSlots.Length == 0)
                ghostSlots = FindObjectsOfType<GhostPlayback>();

            characterMotion = player != null ? player.GetComponent<TianCharacterMotion>() : null;
            EnsureGhostSlots();
            EnsureTrackCapacity(ghostSlotCount);
            activeSlot = ghostSlotCount > 0 ? Mathf.Clamp(activeSlot, 0, ghostSlotCount - 1) : 0;
            SetState(PlaybackState.Idle);
            UpdateUi();
        }

        private void Update()
        {
            if (MistInterface.Blocked) return;
            SampleRidingPlatform();

            if (state == PlaybackState.Recording && ridingMotion)
            {
                StopRecording();
                hint = interruptedHint;
                UpdateUi();
            }
            else if (state != PlaybackState.Recording && hint.Length > 0 && !ridingMotion)
            {
                hint = string.Empty;
                UpdateUi();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                if (state == PlaybackState.Recording)
                    StopRecording();
                else
                    StartRecording();
            }

            if (Input.GetKeyDown(KeyCode.F) && state != PlaybackState.Recording)
            {
                if (IsActiveSlotPlaying())
                    StopActiveSlotPlayback();
                else
                    StartPlayback();
            }

            if (state != PlaybackState.Recording)
            {
                if (TrySelectNumberedSlot())
                    UpdateUi();
            }

            if (state == PlaybackState.Recording)
            {
                recordingElapsed = Mathf.Min(maxRecordingDuration, recordingElapsed + Time.deltaTime);
                if (recordingElapsed >= maxRecordingDuration)
                    StopRecording();
                UpdateUi();
            }
            else if (state == PlaybackState.Playing && !AnyGhostPlaying())
            {
                SetState(PlaybackState.Saved);
                UpdateUi();
            }
        }

        public void StartRecording()
        {
            if (ridingMotion)
            {
                hint = unavailableHint;
                UpdateUi();
                return;
            }

            hint = string.Empty;
            EnsureTrackCapacity(ghostSlotCount);
            if (player == null || ghostSlots == null || activeSlot >= ghostSlotCount ||
                activeSlot >= ghostSlots.Length || ghostSlots[activeSlot] == null)
                return;

            recordingFrames.Clear();
            tracks[activeSlot].Clear();
            recordingElapsed = 0f;
            ghostSlots[activeSlot].StopPlayback();
            SetState(PlaybackState.Recording);
            RecordCurrentFrame();
            UpdateUi();
            FinalSceneAudio.PlayControl(this, "RecordStart");
        }

        public void StopRecording()
        {
            if (state != PlaybackState.Recording)
                return;

            RecordCurrentFrame(true);
            tracks[activeSlot].Clear();
            tracks[activeSlot].AddRange(recordingFrames);
            recordingElapsed = 0f;
            SetState(AnyGhostPlaying()
                ? PlaybackState.Playing
                : HasRecording ? PlaybackState.Saved : PlaybackState.Idle);
            UpdateUi();
            if (tracks[activeSlot].Count > 1 && tracks[activeSlot][tracks[activeSlot].Count - 1].time > 0f)
                FinalSceneAudio.PlayControl(this, "RecordSaved");
        }

        public void StartPlayback()
        {
            if (state == PlaybackState.Recording || ghostSlots == null ||
                activeSlot >= ghostSlotCount || activeSlot >= ghostSlots.Length ||
                ghostSlots[activeSlot] == null)
                return;

            EnsureTrackCapacity(ghostSlotCount);

            if (tracks[activeSlot].Count == 0)
                return;

            ghostSlots[activeSlot].BeginPlayback(tracks[activeSlot], player != null ? player.MoveSpeed : 4.6f);
            SetState(PlaybackState.Playing);
            UpdateUi();
            if (ghostSlots[activeSlot].IsPlaybackActive && tracks[activeSlot][tracks[activeSlot].Count - 1].time > 0f)
                FinalSceneAudio.PlayControl(this, "PlaybackStart");
        }

        public void RecordCurrentFrame()
        {
            RecordCurrentFrame(false);
        }

        private void RecordCurrentFrame(bool force)
        {
            if (state != PlaybackState.Recording || player == null)
                return;

            if (recordingFrames.Count == 0 ||
                recordingElapsed - recordingFrames[recordingFrames.Count - 1].time >= 0.01f ||
                (force && recordingElapsed > recordingFrames[recordingFrames.Count - 1].time))
            {
                if (characterMotion == null && TianCharacterMotion.IsFinalScene(player.gameObject))
                    characterMotion = player.GetComponent<TianCharacterMotion>();
                var frame = new RecordedFrame(recordingElapsed, player.transform);
                if (characterMotion != null && characterMotion.IsReady)
                    frame.motion = characterMotion.Motion;
                recordingFrames.Add(frame);
            }
        }

        // A ghost replays fixed positions, so recording on a lifting platform would store unreachable frames.
        private void SampleRidingPlatform()
        {
            ridingMotion = false;
            if (player == null)
            {
                ridingPlatform = null;
                return;
            }

            Vector3 origin = player.transform.position + Vector3.up * 0.1f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ridingPlatform = null;
                return;
            }

            MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
            if (platform == null)
            {
                ridingPlatform = null;
                return;
            }

            float platformY = platform.transform.position.y;
            if (platform == ridingPlatform && Mathf.Abs(platformY - ridingPlatformY) > 0.0005f)
                ridingMotionUntil = Time.time + 0.15f;

            // The window keeps the state stable across frames without a physics step.
            ridingMotion = Time.time < ridingMotionUntil;
            ridingPlatform = platform;
            ridingPlatformY = platformY;
        }

        private void StopActiveSlotPlayback()
        {
            if (!IsActiveSlotPlaying())
                return;

            ghostSlots[activeSlot].StopPlayback();
            SetState(AnyGhostPlaying()
                ? PlaybackState.Playing
                : HasRecording ? PlaybackState.Saved : PlaybackState.Idle);
            UpdateUi();
        }

        private string DescribePlayingSlots()
        {
            string slots = string.Empty;
            for (int i = 0; i < Mathf.Min(ghostSlotCount, ghostSlots.Length); i++)
            {
                if (ghostSlots[i] == null || !ghostSlots[i].IsPlaybackActive)
                    continue;
                if (slots.Length > 0)
                    slots += "、";
                slots += (i + 1).ToString();
            }

            return slots.Length > 0 ? slots : "无";
        }

        private bool AnyGhostPlaying()
        {
            if (ghostSlots == null)
                return false;

            for (int i = 0; i < Mathf.Min(ghostSlotCount, ghostSlots.Length); i++)
            {
                if (ghostSlots[i] != null && ghostSlots[i].IsPlaybackActive)
                    return true;
            }

            return false;
        }

        private bool IsActiveSlotPlaying()
        {
            return ghostSlots != null &&
                activeSlot < ghostSlotCount &&
                activeSlot < ghostSlots.Length &&
                ghostSlots[activeSlot] != null &&
                ghostSlots[activeSlot].IsPlaybackActive;
        }

        private void EnsureTrackCapacity(int count)
        {
            while (tracks.Count < count)
                tracks.Add(new List<RecordedFrame>());
        }

        private void EnsureGhostSlots()
        {
            int requestedCount = Mathf.Clamp(ghostSlotCount, 0, MaximumGhostSlots);
            if (ghostSlots == null || ghostSlots.Length == 0)
            {
                ghostSlotCount = 0;
                return;
            }

            GhostPlayback template = null;
            foreach (GhostPlayback slot in ghostSlots)
            {
                if (slot != null)
                {
                    template = slot;
                    break;
                }
            }

            if (template == null)
            {
                ghostSlotCount = 0;
                return;
            }

            if (ghostSlots.Length < requestedCount)
            {
                GhostPlayback[] expandedSlots = new GhostPlayback[requestedCount];
                Array.Copy(ghostSlots, expandedSlots, ghostSlots.Length);
                ghostSlots = expandedSlots;
            }

            for (int i = 0; i < requestedCount; i++)
            {
                if (ghostSlots[i] == null)
                {
                    ghostSlots[i] = Instantiate(
                        template,
                        template.transform.position,
                        template.transform.rotation,
                        template.transform.parent);
                }
            }

            ghostSlotCount = requestedCount;
        }

        private bool TrySelectNumberedSlot()
        {
            for (int i = 0; i < MaximumGhostSlots; i++)
            {
                KeyCode numberKey = (KeyCode)((int)KeyCode.Alpha1 + i);
                KeyCode keypadKey = (KeyCode)((int)KeyCode.Keypad1 + i);
                if ((Input.GetKeyDown(numberKey) || Input.GetKeyDown(keypadKey)) && i < ghostSlotCount)
                {
                    activeSlot = i;
                    return true;
                }
            }

            return false;
        }

#if UNITY_EDITOR
        public void PreviewSelectSlot(int index)
        {
            if (state != PlaybackState.Recording && index >= 0 && index < ghostSlotCount)
            {
                activeSlot = index;
                UpdateUi();
            }
        }

        public void PreviewStopPlayback() => StopActiveSlotPlayback();
#endif

        private void SetState(PlaybackState value)
        {
            state = value;
        }

        private void UpdateUi()
        {
            if (statusText == null)
                return;

            if (ghostSlotCount == 0 || activeSlot >= tracks.Count)
            {
                statusText.text = "没有可用的录制槽";
                return;
            }

            string status;
            switch (state)
            {
                case PlaybackState.Recording:
                    status = string.Format("录制槽 {0}：录制中 {1:0.0} 秒", activeSlot + 1, recordingElapsed);
                    break;
                case PlaybackState.Saved:
                    status = string.Format("录制槽 {0}：{1}", activeSlot + 1,
                        tracks[activeSlot].Count > 0 ? "已保存" : "未录制");
                    break;
                case PlaybackState.Playing:
                    status = string.Format("录制槽 {0}：{1}\n残影回放中：槽 {2}", activeSlot + 1,
                        IsActiveSlotPlaying() ? "回放中" : tracks[activeSlot].Count > 0 ? "已保存" : "未录制",
                        DescribePlayingSlots());
                    break;
                default:
                    status = string.Format("录制槽 {0}：{1}", activeSlot + 1,
                        tracks[activeSlot].Count > 0 ? "已保存" : "未录制");
                    break;
            }

            statusText.text = string.Format(
                "{0}\nWASD 移动  Space 跳跃  E 交互  Q 丢下道具\n1-9 选择录制槽  R 录制/停止（最多20秒）  F 播放/停止当前槽残影（多槽可同时播放）",
                hint.Length > 0 ? hint + "\n" + status : status);
        }

        private void OnValidate()
        {
            maxRecordingDuration = Mathf.Clamp(maxRecordingDuration, 0.1f, MaximumRecordingDuration);
            ghostSlotCount = Mathf.Clamp(ghostSlotCount, 0, MaximumGhostSlots);
        }
    }
}

