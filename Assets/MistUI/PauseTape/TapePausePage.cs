using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public sealed class TapePausePage : MonoBehaviour
    {
        public RectTransform stack, statusLine;
        public TMP_Text timecode, status;
        public Graphic recordDot;
        [Range(0, .85f)] public float dim = .5f;
        public Vector2 quietSeconds = new Vector2(7, 15);
        public string statusFormat = "REC {0:00}:{1:00} · SLOT {2:00}";
        public string startTimecode = "00:12:47:03";
        Vector2 stackOrigin, statusOrigin;
        void Awake() { stackOrigin = stack.anchoredPosition; statusOrigin = statusLine.anchoredPosition; }
        void OnEnable()
        {
            var recorder = GetComponentInParent<MistInterface>().recorder;
            if (recorder)
            {
                int slot = recorder.ActiveSlot;
                int seconds = Mathf.FloorToInt(recorder.State == PlaybackState.Recording ? recorder.Elapsed : recorder.SlotDuration(slot));
                status.text = string.Format(statusFormat, seconds / 60, seconds % 60, slot + 1);
            }
            timecode.text = startTimecode;
            StartCoroutine(Entry());
            StartCoroutine(Blink());
        }
        IEnumerator Entry()
        {
            var wait = new WaitForSecondsRealtime(1f / 12);
            for (int frame = 0; frame < 3; frame++)
            {
                Vector2 offset = Vector2.down * (8 - 4 * frame);
                stack.anchoredPosition = stackOrigin + offset;
                statusLine.anchoredPosition = statusOrigin + offset;
                // A one-beat phosphor flash, confined to the lettering.
                GetComponent<CanvasGroup>().alpha = frame == 0 ? 1 : frame == 1 ? .78f : 1;
                if (frame < 2) yield return wait;
            }
        }
        IEnumerator Blink()
        {
            var wait = new WaitForSecondsRealtime(.6f);
            while (true) { recordDot.enabled = true; yield return wait; recordDot.enabled = false; yield return wait; }
        }
        void OnDisable() { StopAllCoroutines(); }
    }
}
