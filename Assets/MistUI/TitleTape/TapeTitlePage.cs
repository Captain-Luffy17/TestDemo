using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public sealed class TapeTitlePage : MonoBehaviour
    {
        public CanvasGroup foreground;
        public RectTransform menuArea;
        public CanvasGroup[] extraRows;
        public TMP_Text[] titles;
        public TitleAshGraphic ash;
        public TitleAshGraphic monogramAsh;
        Canvas sourceCanvas;
        bool entering;
        static readonly int Clock = Shader.PropertyToID("_TitleClock");
        public void PlaySnapBegin() => UIAudio.Play(UICue.SnapBegin);
        public void PlaySnapEnd() => UIAudio.Play(UICue.SnapEnd);

        public System.Collections.IEnumerator PlayEntry()
        {
            entering = true;
            UIInterference.Instance.BeginTitleSnap();
            ash.Prepare(sourceCanvas.worldCamera, titles, monogramAsh);
            foreach (var text in titles) text.enabled = false;
            bool snapped = false;
            yield return DissolveSignal.Play(DissolveSignal.TitleSeconds, phase => {
                float t = phase * DissolveSignal.TitleSeconds;
                if (!snapped && t >= .35f) { snapped = true; PlaySnapBegin(); }
                UIInterference.Instance.SampleTitleSnap(t);
                ash.SetTime(t, Mathf.RoundToInt(t * 12));
                monogramAsh.SetTime(t);
            });
            PlaySnapEnd();
        }
        void OnDisable()
        {
            if (!entering) return;
            foreach (var text in titles) if (text) text.enabled = true;
            if (ash) ash.SetTime(-1);
            if (monogramAsh) monogramAsh.SetTime(-1);
        }
        [Min(.001f)] public float frameSeconds = .083f;
        [Min(0)] public float revealDelay = .3f, hideDelay = 1.2f;

        double opened, crossed;
        bool inside, keyboardMenu;
        Vector2 lastPointer;
        int lastTick;

        void Awake()
        {
            sourceCanvas = GetComponentInParent<Canvas>().rootCanvas;
        }
        void OnEnable()
        {
            entering = false; if (ash) ash.SetTime(-1);
            if (monogramAsh) monogramAsh.SetTime(-1);
            opened = crossed = Time.unscaledTimeAsDouble;
            inside = keyboardMenu = false;
            lastPointer = Input.mousePosition;
            lastTick = -1;
            foreach (var row in extraRows) { row.alpha = 0; row.interactable = row.blocksRaycasts = false; }
            foreground.alpha = 0;
        }
        void Update()
        {
            double now = Time.unscaledTimeAsDouble;
            Shader.SetGlobalFloat(Clock, DissolveSignal.Tick((float)(now % (Mathf.PI * 2 * 1000 / 9))));
            if (entering) return;
            Vector2 pointer = Input.mousePosition;
            if ((pointer - lastPointer).sqrMagnitude > 1) keyboardMenu = false;
            lastPointer = pointer;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S)) keyboardMenu = true;
            if (keyboardMenu) SetCount(extraRows.Length);
            else SamplePointer(pointer, now);
            int tick = Mathf.FloorToInt((float)(now - opened) / frameSeconds);
            if (tick != lastTick && lastTick < 2) UpdateSignal(tick);
        }
        void SamplePointer(Vector2 position, double now)
        {
            var canvas = sourceCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            bool hovered = RectTransformUtility.RectangleContainsScreenPoint(menuArea, position, camera);
            UpdateMenu(hovered, now);
        }
        void UpdateMenu(bool hovered, double now)
        {
            if (hovered != inside) { inside = hovered; crossed = now; }
            double elapsed = now - crossed;
            if (!inside && elapsed >= hideDelay) {
                var events = UnityEngine.EventSystems.EventSystem.current;
                if (events && events.currentSelectedGameObject) {
                    foreach (var row in extraRows)
                        if (events.currentSelectedGameObject.transform.IsChildOf(row.transform)) {
                            var enter = menuArea.GetComponentInChildren<Button>();
                            if (enter) events.SetSelectedGameObject(enter.gameObject);
                            break;
                        }
                }
                SetCount(0);
            }
            if (inside && elapsed >= revealDelay)
            {
                int rows = 1 + Mathf.FloorToInt((float)(elapsed - revealDelay) / frameSeconds);
                // Re-entering before the close delay must keep already revealed rows.
                for (int i = 0; i < rows && i < extraRows.Length; ++i) SetRow(extraRows[i], true);
            }
        }
        void SetCount(int count)
        {
            for (int i = 0; i < extraRows.Length; ++i) SetRow(extraRows[i], i < count);
        }
        static void SetRow(CanvasGroup row, bool show)
        {
            if (row.interactable == show) return;
            row.interactable = row.blocksRaycasts = show;
            UIInterference.Instance.Reveal((RectTransform)row.transform, show, visible => row.alpha = visible ? 1 : 0);
        }
        void UpdateSignal(int tick)
        {
            lastTick = tick;
            foreground.alpha = tick == 0 ? 0 : tick == 1 ? .4f : 1;
            ((RectTransform)foreground.transform).anchoredPosition = Vector2.right * (Mathf.Min(tick, 2) - 2) * 2;
        }
    }
}
