using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public sealed class FieldTapePage : MonoBehaviour
    {
        public FieldGauge leftHand, rightHand;
        public TMP_Text interaction;
        public Image hintCursor;
        [Range(0,1)] public float restingViewAlpha = .45f;
        [Min(.1f)] public float flashSeconds = 1.2f, blinkSeconds = 1.2f;
        public Vector2 quietSeconds = new Vector2(8,16);
        [SerializeField, Min(.1f)] float completionHold = .75f;
        int recordingSlot = -1, lastFullRecordingSlot = -1;
        float recordedFullAt = float.NegativeInfinity;
        bool? previousView;
        float flashEnd;
        int lastSlot = -1, lastTenth = -1;
        string previousHint;

        public void Display(MistInterface ui)
        {
            var recorder = ui.recorder;
            bool first = ui.player.IsFirstPersonActive;
            if (previousView != first)
            {
                if (previousView.HasValue) {
                    flashEnd = Time.unscaledTime + flashSeconds;
                    UIAudio.Play(UICue.View);
                }
                UIInterference.Instance.Reveal((RectTransform)ui.reticle.transform, first, ui.reticle.SetActive);
                previousView = first;
                ui.view.text = first ? ui.fieldView : ui.mapView;
            }
            ui.view.alpha = Time.unscaledTime < flashEnd ? 1 : restingViewAlpha;
            var hands = ui.hand.inventory.hands;
            leftHand.SetItem(hands.left ? (int)hands.left.ItemKind : -1);
            rightHand.SetItem(hands.right ? (int)hands.right.ItemKind : -1);
            int active = recorder.ActiveSlot;
            bool recording = recorder.State == PlaybackState.Recording;
            if (lastSlot >= 0 && lastSlot != active) UIAudio.Play(UICue.Slot);
            if (recording && recordingSlot < 0) UIAudio.Play(UICue.Record);
            if (!recording && recordingSlot >= 0) UIAudio.Play(UICue.SaveRecording);
            if (recording && active == lastFullRecordingSlot) lastFullRecordingSlot = -1;
            if (!recording && recordingSlot >= 0 && recorder.SlotDuration(recordingSlot) >= recorder.MaxRecordingDuration)
            {
                lastFullRecordingSlot = recordingSlot;
                recordedFullAt = Time.time;
            }
            recordingSlot = recording ? active : -1;
            for (int i = 0; i < ui.slots.Length; i++)
            {
                var slot = ui.slots[i];
                bool available = i < recorder.GhostSlotCount;
                if (slot.root.gameObject.activeSelf != available) slot.root.gameObject.SetActive(available);
                if (!available) continue;
                float duration = recorder.SlotDuration(i);
                bool playing = recorder.SlotPlaying(i);
                if (playing && lastFullRecordingSlot == i) lastFullRecordingSlot = -1;
                bool completed = Time.time - recorder.SlotFinishedAt(i) < completionHold ||
                    (i == lastFullRecordingSlot && Time.time - recordedFullAt < completionHold);
                float progress = completed ? 1f : 0f;
                if (i == recordingSlot) progress = recorder.Elapsed / recorder.MaxRecordingDuration;
                else if (playing && duration > 0) progress = 1f - recorder.SlotRemaining(i) / duration;
                slot.gauge.SetSlot(i == active, duration > 0, progress, completed);
            }
            float seconds = recording ? recorder.Elapsed : recorder.SlotPlaying(active) ? recorder.SlotRemaining(active) : recorder.SlotDuration(active);
            int tenth = Mathf.RoundToInt(seconds * 10);
            if (lastSlot != active || lastTenth != tenth)
            {
                ui.timer.text = $"{active + 1:00} / {tenth / 10}.{tenth % 10}s";
                lastSlot = active; lastTenth = tenth;
            }
            string hint = recorder.Hint;
            if (string.IsNullOrEmpty(hint)) hint = first ? ui.hand.InteractionHint : string.Empty;
            if (hint != previousHint)
            {
                string label = FormatHint(hint);
                bool show = label.Length != 0;
                if (show) interaction.text = label;
                var region = (RectTransform)interaction.rectTransform.parent;
                UIInterference.Instance.Reveal(region, show, visible => {
                    hintCursor.gameObject.SetActive(visible);
                    if (!visible) interaction.text = string.Empty;
                });
                if (label.Length != 0)
                {
                    // Centre the cursor and actual text as one line at 62% of screen height.
                    float width = interaction.GetPreferredValues(label).x;
                    interaction.rectTransform.parent.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width+12);
                }
                previousHint = hint;
            }
            if (hintCursor.gameObject.activeSelf)
            {
                Color c = hintCursor.color;
                c.a = Mathf.Repeat(Time.unscaledTime, blinkSeconds) < blinkSeconds*.5f ? 1 : .35f;
                hintCursor.color = c;
            }
        }
        static string FormatHint(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            if (!(raw.StartsWith("E：") || raw.StartsWith("E:"))) return raw;
            string action = raw.Substring(2).Trim();
            if (action.StartsWith("拿起") || action.StartsWith("拾取"))
            {
                string name = action.Substring(2).Trim();
                if (name == "手电筒") name = "便携灯";
                if (name == "镜子") name = "反射镜";
                return "[ E ] 拾取 · " + name;
            }
            return "[ E ] " + action;
        }
    }
}
