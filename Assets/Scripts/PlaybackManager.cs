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

        public RecordedFrame(float timestamp, Transform source)
        {
            time = timestamp;
            position = source.position;
            rotation = source.rotation;
        }
    }

    public class PlaybackManager : MonoBehaviour
    {
        public static PlaybackManager Instance { get; private set; }

        [Header("Recording")]
        [SerializeField] private float maxRecordingDuration = 20f;
        [SerializeField] private int ghostSlotCount = 2;
        [SerializeField] private int playerLayer = 8;
        [SerializeField] private int ghostLayer = 9;
        [SerializeField] private int mechanismLayer = 10;

        [Header("References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private GhostPlayback[] ghostSlots;
        [SerializeField] private Text statusText;

        private readonly List<RecordedFrame> frames = new List<RecordedFrame>();
        private float elapsed;
        private PlaybackState state;

        public float Elapsed => elapsed;
        public float MaxRecordingDuration => maxRecordingDuration;
        public PlaybackState State => state;
        public bool HasRecording => frames.Count > 0;
        public bool IsPlaying => state == PlaybackState.Playing;
        public int GhostSlotCount => ghostSlotCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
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

            SetState(PlaybackState.Idle);
            UpdateUi();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (state == PlaybackState.Recording)
                    StopRecording();
                else
                    StartRecording();
            }

            if (Input.GetKeyDown(KeyCode.F))
                StartPlayback();

            if (state == PlaybackState.Recording)
            {
                elapsed = Mathf.Min(maxRecordingDuration, elapsed + Time.deltaTime);
                if (elapsed >= maxRecordingDuration)
                    StopRecording();
                UpdateUi();
            }
            else if (state == PlaybackState.Playing)
            {
                elapsed += Time.deltaTime;
                UpdateUi();
            }
        }

        private void LateUpdate()
        {
            if (state == PlaybackState.Recording)
                RecordCurrentFrame();
        }

        public void StartRecording()
        {
            frames.Clear();
            elapsed = 0f;
            StopGhosts();
            SetState(PlaybackState.Recording);
            RecordCurrentFrame();
            UpdateUi();
        }

        public void StopRecording()
        {
            RecordCurrentFrame();
            elapsed = 0f;
            SetState(HasRecording ? PlaybackState.Saved : PlaybackState.Idle);
            StopGhosts();
            UpdateUi();
        }

        public void StartPlayback()
        {
            if (!HasRecording)
                return;

            elapsed = 0f;
            SetState(PlaybackState.Playing);
            foreach (GhostPlayback ghost in ghostSlots)
            {
                if (ghost != null)
                    ghost.BeginPlayback(frames);
            }
            UpdateUi();
        }

        public bool TryGetFrame(float time, out RecordedFrame frame)
        {
            frame = default;
            if (frames.Count == 0)
                return false;
            if (time <= frames[0].time)
            {
                frame = frames[0];
                return true;
            }
            if (time >= frames[frames.Count - 1].time)
            {
                frame = frames[frames.Count - 1];
                return true;
            }

            for (int i = 1; i < frames.Count; i++)
            {
                RecordedFrame next = frames[i];
                if (next.time < time)
                    continue;

                RecordedFrame previous = frames[i - 1];
                float t = Mathf.InverseLerp(previous.time, next.time, time);
                frame = new RecordedFrame
                {
                    time = time,
                    position = Vector3.Lerp(previous.position, next.position, t),
                    rotation = Quaternion.Slerp(previous.rotation, next.rotation, t)
                };
                return true;
            }
            return false;
        }

        public void RecordCurrentFrame()
        {
            if (player == null)
                return;
            if (frames.Count == 0 || elapsed - frames[frames.Count - 1].time >= 0.01f)
                frames.Add(new RecordedFrame(elapsed, player.transform));
        }

        private void StopGhosts()
        {
            foreach (GhostPlayback ghost in ghostSlots)
            {
                if (ghost != null)
                    ghost.StopPlayback();
            }
        }

        private void SetState(PlaybackState value)
        {
            state = value;
            if (player != null)
                player.SetInputEnabled(true);
        }

        private void UpdateUi()
        {
            if (statusText == null)
                return;

            string status;
            switch (state)
            {
                case PlaybackState.Recording:
                    status = string.Format("录制中 {0:0.0} 秒", elapsed);
                    break;
                case PlaybackState.Saved:
                    status = "已保存";
                    break;
                case PlaybackState.Playing:
                    status = string.Format("回放中 {0:0.0} 秒", elapsed);
                    break;
                default:
                    status = "未录制";
                    break;
            }

            statusText.text = string.Format(
                "{0}\n残影：{1}\nWASD 移动  Space 跳跃\nR 录制/停止  F 播放/重播",
                status, HasRecording ? "已保存" : "无");
        }
    }
}
