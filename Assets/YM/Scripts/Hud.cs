// HUD 与所有界面：标题、关卡目标、模式/计时、机关状态、提示气泡、暂停与结算面板。
// 全部用 uGUI 运行时生成，不依赖预制件；中文字体从系统加载，换机器时也能显示。

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YesterdaysMe.Game
{
    public class Hud : MonoBehaviour
    {
        public Text LevelTitle;
        public Text Objective;
        public Text ModeText;
        public Text TimerText;
        public Text StatusText;
        public Text ToastText;
        public Text HintText;
        public Image ToastBackdrop;
        public Image Crosshair;
        public GameObject GameplayRoot;
        public GameObject OverviewRoot;
        public Text OverviewTitle;
        public Text OverviewHint;
        public GameObject OverlayRoot;
        public Text OverlayTitle;
        public Text OverlayBody;
        public Transform ButtonRow;
        public Text OverlayFoot;

        private readonly List<Text> _tags = new List<Text>();
        private float _toastUntil;

        private static readonly Color Cyan = new Color(0.45f, 0.95f, 0.90f);
        private static readonly Color Amber = new Color(1f, 0.78f, 0.38f);
        private static readonly Color Paper = new Color(0.86f, 0.91f, 0.94f);

        public static Hud Create()
        {
            YmFonts.Init();
            GameObject root = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Hud));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Hud hud = root.GetComponent<Hud>();
            hud.Build(root.transform);
            return hud;
        }

        private void Build(Transform canvas)
        {
            // —— 游戏内 HUD ——
            GameObject gameplay = new GameObject("Gameplay HUD", typeof(RectTransform));
            gameplay.transform.SetParent(canvas, false);
            Stretch(gameplay.GetComponent<RectTransform>());
            GameplayRoot = gameplay;

            // 左上：关卡名与目标
            RectTransform left = Panel(gameplay.transform, "Level Panel", new Vector2(0f, 1f), new Vector2(28f, -28f),
                new Vector2(640f, 196f), new Color(0.035f, 0.06f, 0.08f, 0.78f));
            LevelTitle = Label(left, "Level Title", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -16f), new Vector2(592f, 40f), 30, Paper, TextAnchor.UpperLeft);
            LevelTitle.fontStyle = FontStyle.Bold;
            Objective = Label(left, "Objective", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -62f), new Vector2(592f, 125f), 20, new Color(0.72f, 0.82f, 0.88f),
                TextAnchor.UpperLeft);
            Objective.lineSpacing = 1.2f;

            // 右上：模式、计时、机关状态
            RectTransform right = Panel(gameplay.transform, "Status Panel", new Vector2(1f, 1f), new Vector2(-28f, -28f),
                new Vector2(430f, 258f), new Color(0.035f, 0.06f, 0.08f, 0.78f));
            ModeText = Label(right, "Mode", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -16f), new Vector2(210f, 34f), 24, Cyan, TextAnchor.UpperLeft);
            ModeText.fontStyle = FontStyle.Bold;
            TimerText = Label(right, "Timer", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -16f), new Vector2(190f, 34f), 23, Paper, TextAnchor.UpperRight);
            StatusText = Label(right, "Machines", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -58f), new Vector2(386f, 192f), 19, new Color(0.72f, 0.82f, 0.88f),
                TextAnchor.UpperLeft);
            StatusText.lineSpacing = 1.14f;

            // 底部：操作提示
            RectTransform hintBar = Panel(gameplay.transform, "Hint Bar", new Vector2(0.5f, 0f), new Vector2(0f, 18f),
                new Vector2(1720f, 44f), new Color(0.035f, 0.06f, 0.08f, 0.72f));
            HintText = Label(hintBar, "Hint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1680f, 44f), 18, new Color(0.62f, 0.74f, 0.80f), TextAnchor.MiddleCenter);

            // 中心准星
            GameObject cross = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            cross.transform.SetParent(gameplay.transform, false);
            RectTransform crossRect = cross.GetComponent<RectTransform>();
            crossRect.anchorMin = crossRect.anchorMax = crossRect.pivot = new Vector2(0.5f, 0.5f);
            crossRect.sizeDelta = new Vector2(5f, 5f);
            Crosshair = cross.GetComponent<Image>();
            Crosshair.color = new Color(1f, 1f, 1f, 0.55f);
            Crosshair.raycastTarget = false;

            // 提示气泡
            GameObject toast = new GameObject("Toast", typeof(RectTransform), typeof(Image));
            toast.transform.SetParent(gameplay.transform, false);
            RectTransform toastRect = toast.GetComponent<RectTransform>();
            toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0f);
            toastRect.pivot = new Vector2(0.5f, 0f);
            toastRect.anchoredPosition = new Vector2(0f, 92f);
            toastRect.sizeDelta = new Vector2(1420f, 52f);
            ToastBackdrop = toast.GetComponent<Image>();
            ToastBackdrop.color = new Color(0.05f, 0.10f, 0.14f, 0.92f);
            ToastText = Label(toast.transform, "Toast Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1380f, 52f), 20, Paper, TextAnchor.MiddleCenter);
            SetToastVisible(false);

            // —— 总览 HUD ——
            GameObject overviewRoot = new GameObject("Overview HUD", typeof(RectTransform));
            overviewRoot.transform.SetParent(canvas, false);
            Stretch(overviewRoot.GetComponent<RectTransform>());
            OverviewRoot = overviewRoot;

            RectTransform overviewBar = Panel(overviewRoot.transform, "Overview Bar", new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(780f, 54f), new Color(0.03f, 0.055f, 0.075f, 0.86f));
            OverviewTitle = Label(overviewBar, "Overview Title", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760f, 54f), 24, Cyan, TextAnchor.MiddleCenter);
            OverviewTitle.text = "固定斜侧 2.5D · 共同时间已暂停";

            RectTransform overviewHintBar = Panel(overviewRoot.transform, "Overview Hint", new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(980f, 44f), new Color(0.03f, 0.055f, 0.075f, 0.80f));
            OverviewHint = Label(overviewHintBar, "Overview Hint Text", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 44f), 19,
                new Color(0.62f, 0.74f, 0.80f), TextAnchor.MiddleCenter);
            OverviewHint.text = "白色是我 · 青色是昨天的Ⅰ · 琥珀色是门与桥 · 按 Tab 返回";
            overviewRoot.SetActive(false);

            // —— 全屏遮罩（标题 / 暂停 / 结算） ——
            GameObject overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas, false);
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.05f, 0.82f);
            OverlayRoot = overlay;

            RectTransform card = Panel(overlay.transform, "Overlay Card", new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(920f, 520f), new Color(0.04f, 0.07f, 0.095f, 0.98f));

            OverlayTitle = Label(card, "Overlay Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(860f, 70f), 42, Amber, TextAnchor.MiddleCenter);
            OverlayTitle.fontStyle = FontStyle.Bold;
            OverlayBody = Label(card, "Overlay Body", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -124f), new Vector2(800f, 210f), 23, Paper, TextAnchor.UpperCenter);
            OverlayBody.lineSpacing = 1.35f;
            OverlayFoot = Label(card, "Overlay Foot", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 120f), new Vector2(820f, 34f), 18, new Color(0.52f, 0.64f, 0.70f),
                TextAnchor.MiddleCenter);

            GameObject row = new GameObject("Buttons", typeof(RectTransform));
            row.transform.SetParent(card, false);
            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0f);
            rowRect.anchorMax = new Vector2(0.5f, 0f);
            rowRect.pivot = new Vector2(0.5f, 0f);
            rowRect.anchoredPosition = new Vector2(0f, 44f);
            rowRect.sizeDelta = new Vector2(860f, 64f);
            ButtonRow = row.transform;

            OverlayRoot.SetActive(false);
            GameplayRoot.SetActive(false);
        }

        // ───────────────────────── 对外接口 ─────────────────────────

        public void SetLevel(LevelDef def)
        {
            LevelTitle.text = def.Title;
            Objective.text = def.Objective;
            SetGameplayVisible(true);
        }

        public void SetGameplayVisible(bool visible)
        {
            GameplayRoot.SetActive(visible);
            if (visible)
                OverviewRoot.SetActive(false);
        }

        public void SetOverviewVisible(bool visible)
        {
            OverviewRoot.SetActive(visible);
            if (visible)
            {
                GameplayRoot.SetActive(false);
                OverlayRoot.SetActive(false);
            }
        }

        public void SetCrosshairVisible(bool visible)
        {
            if (Crosshair != null)
                Crosshair.enabled = visible;
        }

        public void SetState(RecState state, float elapsed, int trackCount, RoomRuntime room)
        {
            string mode;
            Color modeColor;
            switch (state)
            {
                case RecState.Recording:
                    mode = "录制中";
                    modeColor = new Color(1f, 0.48f, 0.40f);
                    break;
                case RecState.Attempt:
                    mode = "正式尝试";
                    modeColor = Cyan;
                    break;
                case RecState.Complete:
                    mode = "完成";
                    modeColor = new Color(0.45f, 1f, 0.6f);
                    break;
                default:
                    mode = trackCount > 0 ? "已保存 · 准备" : "准备";
                    modeColor = Amber;
                    break;
            }
            ModeText.text = mode;
            ModeText.color = modeColor;

            if (state == RecState.Recording)
                TimerText.text = string.Format("{0:0.0} / {1:0}s", elapsed, RecordingSystem.MaxDuration);
            else if (state == RecState.Attempt)
                TimerText.text = string.Format("{0:0.0}s", elapsed);
            else
                TimerText.text = trackCount > 0 ? $"已存 {trackCount}/{room.TrackCapacity} 段" : "无记录";
            TimerText.color = state == RecState.Recording && elapsed > RecordingSystem.MaxDuration - 3f
                ? new Color(1f, 0.45f, 0.38f)
                : Paper;

            if (room == null)
            {
                StatusText.text = "";
                return;
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < room.Plates.Count; i++)
            {
                EchoPlate plate = room.Plates[i];
                string stateText = plate.CrateOnly
                    ? (plate.Pressed ? "有箱" : "无箱")
                    : (plate.Pressed ? "有人" : plate.Released ? "已松开" : "无人");
                builder.AppendFormat("{0} {1}：{2}\n", plate.Id, plate.Label, stateText);
            }
            for (int i = 0; i < room.Mechanisms.Count; i++)
            {
                Mechanism mechanism = room.Mechanisms[i];
                builder.AppendFormat("{0} {1}：{2}\n", mechanism.Id, mechanism.Label,
                    mechanism.IsOpen ? "开" : "关");
            }
            if (room.Ferry != null && room.Ferry.Scheduled)
                builder.AppendLine(room.Ferry.Status());
            if (room.Goals != null)
                builder.AppendLine(room.Goals.Status());
            StatusText.text = builder.ToString().TrimEnd();
        }

        public void SetHint(string hint)
        {
            HintText.text = hint;
        }

        public void Toast(string message)
        {
            ToastText.text = message;
            _toastUntil = Time.unscaledTime + 3.4f;
            SetToastVisible(true);
            Color text = ToastText.color;
            text.a = 1f;
            ToastText.color = text;
            Color bg = ToastBackdrop.color;
            bg.a = 0.92f;
            ToastBackdrop.color = bg;
        }

        private void SetToastVisible(bool visible)
        {
            ToastText.gameObject.SetActive(visible);
            if (ToastBackdrop != null)
                ToastBackdrop.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (ToastText != null && ToastText.gameObject.activeSelf)
            {
                float fadeStart = _toastUntil - 0.5f;
                if (Time.unscaledTime > _toastUntil)
                {
                    SetToastVisible(false);
                }
                else if (Time.unscaledTime > fadeStart)
                {
                    float alpha = Mathf.InverseLerp(_toastUntil, fadeStart, Time.unscaledTime);
                    Color text = ToastText.color;
                    text.a = alpha;
                    ToastText.color = text;
                    Color bg = ToastBackdrop.color;
                    bg.a = 0.92f * alpha;
                    ToastBackdrop.color = bg;
                }
            }
        }

        // ───────────────────────── 标题 / 暂停 / 结算 ─────────────────────────

        public void ShowOverlay(string title, string body, string foot, params (string Label, Action Click)[] buttons)
        {
            OverlayTitle.text = title;
            OverlayBody.text = body;
            OverlayFoot.text = foot ?? "";
            OverlayRoot.SetActive(true);
            SetGameplayVisible(false);
            ClearButtons();
            for (int i = 0; i < buttons.Length; i++)
                AddButton(buttons[i].Label, buttons[i].Click, i == 0);
            LayoutButtons();
        }

        private void LayoutButtons()
        {
            int count = ButtonRow.childCount;
            const float gap = 16f;
            float width = Mathf.Min(196f, (860f - Mathf.Max(0, count - 1) * gap) / Mathf.Max(1, count));
            float total = count * width + Mathf.Max(0, count - 1) * gap;
            for (int i = 0; i < count; i++)
            {
                RectTransform rect = (RectTransform)ButtonRow.GetChild(i);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                rect.anchoredPosition = new Vector2(-total * 0.5f + width * 0.5f + i * (width + gap), 0f);
            }
        }

        public void HideOverlay()
        {
            OverlayRoot.SetActive(false);
            SetGameplayVisible(true);
        }

        public bool OverlayVisible => OverlayRoot.activeSelf;

        private void ClearButtons()
        {
            for (int i = ButtonRow.childCount - 1; i >= 0; i--)
            {
                Transform button = ButtonRow.GetChild(i);
                button.SetParent(null, false);
                Destroy(button.gameObject);
            }
        }

        private void AddButton(string label, Action click, bool primary)
        {
            GameObject obj = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(ButtonRow, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(196f, 56f);
            Image image = obj.GetComponent<Image>();
            image.color = primary ? new Color(0.16f, 0.42f, 0.52f, 0.95f) : new Color(0.11f, 0.17f, 0.21f, 0.95f);
            Button button = obj.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = primary ? new Color(0.22f, 0.55f, 0.66f) : new Color(0.18f, 0.26f, 0.31f);
            colors.pressedColor = new Color(0.10f, 0.30f, 0.38f);
            button.colors = colors;
            button.onClick.AddListener(() => click());
            Text text = Label(obj.transform, "Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(180f, 56f), 21, Paper, TextAnchor.MiddleCenter);
            text.text = label;
            text.raycastTarget = false;
        }

        // ───────────────────────── 总览世界标签 ─────────────────────────

        public void EnsureTags(int count)
        {
            while (_tags.Count < count)
            {
                Text tag = Label(transform, "World Tag", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(260f, 40f), 20, Paper, TextAnchor.MiddleCenter);
                tag.gameObject.SetActive(false);
                _tags.Add(tag);
            }
        }

        public void SetTag(int index, Vector3 screenPosition, string text, Color color, bool visible)
        {
            if (index < 0 || index >= _tags.Count)
                return;
            Text tag = _tags[index];
            tag.gameObject.SetActive(visible);
            if (!visible)
                return;
            tag.text = text;
            tag.color = color;
            RectTransform canvasRect = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null, out Vector2 local))
            {
                tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tag.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                tag.rectTransform.anchoredPosition = local;
            }
        }

        // ───────────────────────── 构建设施 ─────────────────────────

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position,
            Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            obj.GetComponent<Image>().color = color;
            return rect;
        }

        private static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = obj.GetComponent<Text>();
            text.font = YmFonts.Ui;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }
    }
}
