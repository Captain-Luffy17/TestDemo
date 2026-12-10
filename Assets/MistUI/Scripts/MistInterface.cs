using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace YesterdaysMe
{
    public enum MistPage { Title, Field, Pause, Bag, Guide, Settings, Quit, Credits }

    [DefaultExecutionOrder(-500)]
    public class MistInterface : MonoBehaviour
    {
        [Serializable] public class Slot { public RectTransform root; public FieldGauge gauge; }
        public static MistInterface Current { get; private set; }
        public static bool Blocked => Current && (Current.reached || DialogueDirector.Frozen || Current.page != MistPage.Field || Current.blockFrame == Time.frameCount);
        [Header("按 MistPage 顺序排列的界面对象")]
        public GameObject[] pages;
        public MistPage page { get; private set; }
        [Header("开场动效")]
        public MistTitle title;
        public CanvasGroup titleGroup;
        public RectTransform nearMist, farMist;
        [Min(.1f)] public float enterSeconds = 1.8f;
        [Range(0,80)] public float drift = 24;
        [Header("关卡与提示")]
        public PlayerController player;
        public PlayerInteractor hand;
        public PlaybackManager recorder;
        public ExitGoal finalBeacon;
        public FieldTapePage fieldTape;
        public BagPage bagPage;
        public Text volumeText, motionText, signalStrengthText;
        public TMP_Text view, timer;
        public GameObject reticle, endHint;
        public Slot[] slots;
        [Header("动态文字，可在 Inspector 修改")]
        public string[] itemNames = {"便携灯", "反射镜", "接收器"};
        public string emptyHand = "空手", noInstall = "尚未安装道具", installedFormat = "{0}   /   {1}", fieldView = "第一人称", mapView = "全景观察", emptySlot = "空", savedSlot = "存", playingSlot = "播", recordingSlot = "录";
        public string idleFormat = "残影 {0:00}    /    {1:0.0} s", recordFormat = "正在录制    {0:0.0} / {1:0} s", playFormat = "正在回放    余 {0:0.0} s", volumeFormat = "音量    {0:0}%", motionOn = "界面动态    开", motionOff = "界面动态    关";
        private Vector2 nearBase, farBase;
        private bool transitioning, reached, started;
        private MistPage returnTo;
        private int blockFrame = -1;
        private float previousTime;
        private bool motion;
        private Coroutine pageMotion;
        private bool bagClosing, shown;

        void Awake()
        {
            Current = this;
            EnsureThemeStyles();
            previousTime = Time.timeScale;
            nearBase = nearMist.anchoredPosition;
            farBase = farMist.anchoredPosition;
            motion = PlayerPrefs.GetInt("MistUI.Motion", 1) != 0;
            AudioListener.volume = PlayerPrefs.GetFloat("MistUI.Volume", 1f);
            RefreshSettings();
            if (finalBeacon) finalBeacon.Reached += OnReached;
            Show(MistPage.Title);
        }
        public void EnsureThemeStyles()
        {
            foreach (Image image in GetComponentsInChildren<Image>(true))
            {
                switch (image.name)
                {
                    case "Panel · 纸面":
                    case "Glass · 暗面": image.color = UITheme.Ink; break;
                    case "Rule · 分隔线": image.color = UITheme.Line; break;
                }
            }
            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                if (button.transition != Selectable.Transition.None && button.targetGraphic is Image surface) surface.color = Color.white;
                button.colors = UITheme.ButtonColors(button.colors);
            }
        }
        void OnDestroy()
        {
            if (finalBeacon) finalBeacon.Reached -= OnReached;
            if (Current == this) { Current = null; Time.timeScale = previousTime; }
        }
        void OnReached()
        {
            if (reached) return;
            reached = true;
            var ending = GetComponent<TapeEndingSequence>();
            if (!ending) ending = gameObject.AddComponent<TapeEndingSequence>();
            ending.Begin(this, player, hand);
        }
        public void PrepareForEnding()
        {
            transitioning = true;
            if (pageMotion != null) { StopCoroutine(pageMotion); pageMotion = null; }
            UIInterference.Instance?.SetDamp(true);
            UIInterference.Instance?.CapturePageTail(.3f);
            foreach (var root in pages) if (root) root.SetActive(false);
        }

        public void HideAllForEnding()
        {
            foreach (var root in pages) if (root) root.SetActive(false);
            if (UIInterference.Instance) UIInterference.Instance.enabled = false;
            if (endHint) endHint.SetActive(false);
            if (reticle) reticle.SetActive(false);
        }

        public void Show(MistPage next)
        {
            if (shown && (page == next || (transitioning && next != MistPage.Field))) return;
            if (shown && !(page == MistPage.Title && transitioning) && !bagClosing)
                UIInterference.Instance?.CapturePageTail(page == MistPage.Pause ? DissolveSignal.PauseSeconds : DissolveSignal.PageSeconds);
            shown = true;
            if (pageMotion != null) { StopCoroutine(pageMotion); pageMotion = null; }
            bagClosing = false;
            UIInterference.Instance?.SetPagePhase(-1);
            page = next;
            for (int i=0; i<pages.Length; i++) pages[i].SetActive(i==(int)next);
            UIInterference.Instance?.PageShown(pages[(int)next].transform, next);
            bool field = next == MistPage.Field;
            Time.timeScale = field && !DialogueDirector.Frozen ? previousTime : 0;
            blockFrame = Time.frameCount;
            RefreshCursor();
            if (next == MistPage.Bag) bagPage.Open(hand);
            pageMotion = StartCoroutine(PageTransition(false));
            FocusPage(next);
        }
        void Start() { FocusPage(page); }
        void FocusPage(MistPage next)
        {
            if (!EventSystem.current) return;
            Button first = null;
            foreach (var button in pages[(int)next].GetComponentsInChildren<Button>())
                if (button.IsInteractable()) { first = button; break; }
            EventSystem.current.SetSelectedGameObject(first ? first.gameObject : null);
        }
        public void RefreshDialogueClock() { if (page == MistPage.Field) Time.timeScale = DialogueDirector.Frozen ? 0 : previousTime; }
        void RefreshCursor()
        {
            bool lockIt = page == MistPage.Field && player && player.IsFirstPersonActive;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }
        public void Enter() { if (!transitioning && page == MistPage.Title) { UIAudio.Play(UICue.Enter); StartCoroutine(EnterField()); } }
        IEnumerator EnterField()
        {
            transitioning = true;
            if (pageMotion != null) StopCoroutine(pageMotion);
            UIInterference.Instance.SetPagePhase(-1);
            titleGroup.interactable = false;
            var sequence = pages[(int)MistPage.Title].GetComponent<TapeTitlePage>();
            yield return sequence.PlayEntry();
            started = true;
            Show(MistPage.Field);
            transitioning = false;
        }
        public void Pause() { UIAudio.Play(UICue.Open); Show(MistPage.Pause); }
        public void Bag() { UIAudio.Play(UICue.Open); Show(MistPage.Bag); }
        public void Guide() { UIAudio.Play(UICue.Open); returnTo = page; Show(MistPage.Guide); }
        public void Settings() { UIAudio.Play(UICue.Open); returnTo = page; Show(MistPage.Settings); }
        public void QuitDialog() { UIAudio.Play(UICue.Open); returnTo = page; Show(MistPage.Quit); }
        public void Back()
        {
            if (transitioning || bagClosing) return;
            UIAudio.Play(UICue.Back);
            if (page == MistPage.Bag)
            {
                if (pageMotion != null) StopCoroutine(pageMotion);
                bagClosing = true;
                bagPage.StopDrag();
                pageMotion = StartCoroutine(PageTransition(true));
            }
            else if (page == MistPage.Pause) Show(MistPage.Field);
            else Show(returnTo);
        }
        public void ToggleMotion() { UIAudio.Play(UICue.Adjust); motion = !motion; PlayerPrefs.SetInt("MistUI.Motion", motion ? 1 : 0); PlayerPrefs.Save(); RefreshSettings(); }
        public void Volume() { UIAudio.Play(UICue.Adjust); float level = Mathf.Round(AudioListener.volume*4)+1; AudioListener.volume = (level>4?0:level)/4; PlayerPrefs.SetFloat("MistUI.Volume",AudioListener.volume); PlayerPrefs.Save(); RefreshSettings(); }
        public void CycleSignalStrength()
        {
            UIAudio.Play(UICue.Adjust);
            var signal = UIInterference.Instance;
            signal.SetStrength((signal.Strength + 1) % 3);
            RefreshSettings();
        }
        void RefreshSettings() { if (signalStrengthText) signalStrengthText.text="信号干扰强度    " + new[]{"关", "低", "正常"}[UIInterference.Instance.Strength]; volumeText.text=string.Format(volumeFormat,100*AudioListener.volume); motionText.text=motion?motionOn:motionOff; }
        public void Home() { if (!transitioning) StartCoroutine(Leave(true)); }
        IEnumerator Leave(bool home)
        {
            transitioning = true;
            UIAudio.Play(home ? UICue.Home : UICue.ConfirmExit);
            if (pageMotion != null) StopCoroutine(pageMotion);
            yield return DissolveSignal.Play(DissolveSignal.PageSeconds, UIInterference.Instance.SetPagePhase);
            if (home) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            else ExitApplication();
        }
        public void QuitGame() { if (!transitioning) StartCoroutine(Leave(false)); }
        void ExitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        void Update()
        {
            if (page == MistPage.Title && motion)
            {
                float t=Time.unscaledTime;
                nearMist.anchoredPosition=nearBase+Vector2.right*(Mathf.Sin(t*.13f)*drift);
                farMist.anchoredPosition=farBase-Vector2.right*(Mathf.Sin(t*.08f)*drift*.5f);
            }
            if (transitioning || reached) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (page==MistPage.Field) Pause();
                else if (page==MistPage.Title) QuitDialog();
                else if (page!=MistPage.Credits) Back();
                return;
            }
            if (page==MistPage.Field && Input.GetKeyDown(KeyCode.B)) Bag();
            else if (page==MistPage.Bag && Input.GetKeyDown(KeyCode.B)) Back();
            else if (page==MistPage.Field && reached && Input.GetKeyDown(KeyCode.Return)) { UIAudio.Play(UICue.Open); Show(MistPage.Credits); }
        }
        void LateUpdate()
        {
            if (reached || page!=MistPage.Field || !started) return;
            if (Input.GetKeyDown(KeyCode.Tab)) RefreshCursor();
            fieldTape.Display(this);
        }
        IEnumerator PageTransition(bool closing)
        {
            var group = bagPage.GetComponent<CanvasGroup>();
            bool bag = page == MistPage.Bag;
            if (bag) group.blocksRaycasts = false;
            yield return DissolveSignal.Play(DissolveSignal.PageSeconds,
                phase => UIInterference.Instance?.SetPagePhase(closing ? phase : 1 - phase));
            UIInterference.Instance?.SetPagePhase(-1);
            if (bag) group.blocksRaycasts = true;
            pageMotion = null;
            if (closing) Show(MistPage.Field);
        }
    }
}

