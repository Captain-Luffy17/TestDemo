using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    [DefaultExecutionOrder(-400)]
    public sealed class DialogueDirector : MonoBehaviour
    {
        [Serializable] public class Lines { public string en, zh; }
        [Serializable] public class Entry { public string id, speaker, trigger; public Lines lines; public bool freeze; }
        [Serializable] class Script { public Entry[] dialogue; }
        [Serializable] class Translation { public string key, text; }
        [Serializable] class Language { public Translation[] entries; }
        public CanvasGroup subtitles;
        public Text speaker, body, advance, languageLabel;
        public Button languageButton;
        public RectTransform recordHint, progress;
        public Text tutorialKey, tutorialCaption;
        public DialogueStrips[] strips;
        public static DialogueDirector Current { get; private set; }
        public static bool Frozen => Current && Current.active != null && Current.active.freeze;
        public static bool OwnsSpace => Current && (Current.active != null || Current.consumedFrame == Time.frameCount);
        public string ActiveId => active?.id;
        public bool English { get; private set; }
        Entry[] script;
        readonly Dictionary<string,string> words = new Dictionary<string,string>();
        readonly HashSet<string> used = new HashSet<string>();
        readonly Queue<Entry> queue = new Queue<Entry>();
        readonly List<GhostPlayback> watching = new List<GhostPlayback>();
        Camera[] cameras = new Camera[4];
        Entry active;
        string line;
        int visible, consumedFrame = -1;
        float elapsed, nextLetter, closing = -1, nextLook;
        int tutorialSlot = -1;
        bool tutorialComplete, showingTutorial;
        string displayedHint;
        float hintAge;
        bool inField, seen;
        void Awake()
        {
            Current = this;
            script = JsonUtility.FromJson<Script>(Resources.Load<TextAsset>("DialogueScript").text).dialogue;
            English = PlayerPrefs.GetString("MistUI.DialogueLanguage", "zh") == "en";
            LoadLanguage();
            languageButton.onClick.AddListener(ToggleLanguage);
            subtitles.gameObject.SetActive(false);
            recordHint.gameObject.SetActive(false);
            GhostPlayback.Started += Watch;
            GhostPlayback.Erased += OnGhostErased;
        }
        void OnDestroy()
        {
            GhostPlayback.Started -= Watch;
            GhostPlayback.Erased -= OnGhostErased;
            if (Current == this) { Current = null; UIInterference.Instance?.SetDamp(false); }
        }
        void Watch(GhostPlayback ghost)
        {
            UIAudio.Play(UICue.Playback);
            var recorder = PlaybackManager.Instance;
            if (recorder && recorder.ActiveSlot == tutorialSlot && recorder.SlotPlaying(tutorialSlot))
                tutorialComplete = true;
            if (!seen && !watching.Contains(ghost)) watching.Add(ghost);
        }
        void OnGhostErased(GhostPlayback ghost) => Trigger("onErased");

        void LoadLanguage()
        {
            string code = English ? "en" : "zh";
            displayedHint = null;
            words.Clear();
            foreach (var t in JsonUtility.FromJson<Language>(Resources.Load<TextAsset>("i18n/" + code).text).entries) words[t.key] = t.text;
            languageLabel.text = English ? "对白语言  /  English" : "对白语言  /  中文";
            if (active != null) {
                float fraction = line.Length == 0 ? 1 : visible / (float)line.Length;
                BindLine(); visible = Mathf.RoundToInt(fraction * line.Length); body.text = line.Substring(0, visible);
            }
        }
        public void ToggleLanguage()
        {
            UIAudio.Play(UICue.Adjust);
            English = !English;
            PlayerPrefs.SetString("MistUI.DialogueLanguage", English ? "en" : "zh"); PlayerPrefs.Save(); LoadLanguage();
        }
        public void Trigger(string kind, string id = null)
        {
            foreach (var row in script)
                if (row.trigger == kind && (id == null || id == row.id) && used.Add(row.id)) queue.Enqueue(row);
        }
        void BindLine() { string key = English ? active.lines.en : active.lines.zh; line = words.TryGetValue(key,out var value) ? value : key; }
        void Update()
        {
            var ui = MistInterface.Current;
            if (!ui) return;
            bool field = ui.page == MistPage.Field;
            if (field != inField) {
                inField = field;
                UIInterference.Instance?.SetDamp(field && active != null);
                if (field) Trigger("onSpawn");
            }
            if (!field) return;
            if (!seen && watching.Count > 0 && Time.unscaledTime >= nextLook) {
                nextLook = Time.unscaledTime + .12f;
                if (Camera.allCamerasCount > cameras.Length) cameras = new Camera[Camera.allCamerasCount];
                int count = Camera.GetAllCameras(cameras);
                for (int i = 0; i < count; i++) {
                    Camera cam = cameras[i];
                    if (!cam || cam.targetTexture || !CanSeeGhost(cam)) continue;
                    seen = true; watching.Clear(); Trigger("onFirstSeeShadow"); break;
                }
            }
            if (active == null && queue.Count > 0) {
                active = queue.Dequeue(); BindLine(); body.text = ""; speaker.text = active.speaker.ToUpperInvariant();
                visible = 0; elapsed = 0; nextLetter = 0; closing = -1;
                subtitles.gameObject.SetActive(true); SetTear(1); UIInterference.Instance?.SetDamp(true); ui.RefreshDialogueClock();
            }
            if (active != null) {
                float dt = Time.unscaledDeltaTime; elapsed += dt;
                if (closing < 0) {
                    SetTear(1 - Mathf.Clamp01(DissolveSignal.Tick(elapsed) / .25f));
                    int previous = visible;
                    while (visible < line.Length && elapsed >= nextLetter) {
                        char letter = line[visible++]; nextLetter += char.IsPunctuation(letter) ? .12f : .02f;
                    }
                    if (previous != visible) body.text = line.Substring(0, visible);
                    if (Input.GetKeyDown(KeyCode.Space)) Advance();
                } else {
                    closing += dt; SetTear(Mathf.Clamp01(DissolveSignal.Tick(closing)/.25f));
                    if (closing >= .25f) {
                        SetTear(0); active = null; subtitles.gameObject.SetActive(false); UIInterference.Instance?.SetDamp(false); ui.RefreshDialogueClock();
                    }
                }
                advance.canvasRenderer.SetAlpha(elapsed % 1.6f < .8f ? 1 : .4f);
            }
        }

        // Read after gameplay has processed input, including automatic stops and slot changes.
        void LateUpdate()
        {
            var ui = MistInterface.Current;
            bool show = ui && ui.page == MistPage.Field && ui.recorder && ui.recorder.GhostSlotCount > 0
                && !tutorialComplete;
            if (showingTutorial != show) {
                showingTutorial = show;
                UIInterference.Instance.Reveal((RectTransform)recordHint.transform, show, recordHint.gameObject.SetActive);
            }
            if (!show) return;

            var recorder = ui.recorder;
            string key = "R";
            string message = "tutorial.record";
            if (recorder.State == PlaybackState.Recording)
            {
                tutorialSlot = recorder.ActiveSlot;
                message = "tutorial.save";
            }
            else if (recorder.SlotHasRecording(tutorialSlot))
            {
                key = "F";
                message = recorder.ActiveSlot == tutorialSlot ? "tutorial.play" : "tutorial.select";
            }
            if (displayedHint != message || tutorialKey.text != key)
            {
                displayedHint = message;
                tutorialKey.text = key;
                tutorialCaption.text = message == "tutorial.select"
                    ? string.Format(words[message], tutorialSlot + 1) : words[message];
                hintAge = 0;
            }
            if (hintAge < 3f)
            {
                hintAge += Time.unscaledDeltaTime;
                progress.anchorMax = new Vector2(Mathf.Clamp01(hintAge / 3f), 1);
            }
        }
        public void Advance()
        {
            if (active == null || closing >= 0) return;
            UIAudio.Play(UICue.Advance);
            consumedFrame = Time.frameCount;
            if (visible < line.Length) { visible = line.Length; body.text = line; }
            else closing = 0;
        }
        void SetTear(float value) { UIInterference.Instance?.SetDialoguePhase((RectTransform)subtitles.transform, value); }
        bool CanSeeGhost(Camera camera)
        {
            foreach (var ghost in watching) {
                if (!ghost || !ghost.IsPlaybackActive || (camera.cullingMask & (1 << ghost.gameObject.layer)) == 0) continue;
                var collider = ghost.GetComponentInChildren<Collider>(); if (!collider) continue;
                Vector3 point = collider.bounds.center;
                Vector3 view = camera.WorldToViewportPoint(point);
                if (view.z <= camera.nearClipPlane || view.z >= camera.farClipPlane || view.x < 0 || view.x > 1 || view.y < 0 || view.y > 1) continue;
                var ray = camera.ViewportPointToRay(view);
                if (Physics.Raycast(ray, out var hit, Vector3.Distance(ray.origin,point)+.01f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<GhostPlayback>() == ghost) return true;
            }
            return false;
        }
    }
}
