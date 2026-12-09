using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace YesterdaysMe
{
    public enum MistPage { Title, Field, Pause, Bag, Guide, Settings, Quit, Credits }

    [DefaultExecutionOrder(-500)]
    public class MistInterface : MonoBehaviour
    {
        [Serializable] public class Slot { public RectTransform root; public Image marker; public Image meter; public Text state; }
        public static MistInterface Current { get; private set; }
        public static bool Blocked => Current && (Current.page != MistPage.Field || Current.blockFrame == Time.frameCount);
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
        public Text held, prompt, view, timer, carried, installed, volumeText, motionText;
        public GameObject reticle, endHint;
        public Slot[] slots;
        public Color selected = new Color(.93f,.78f,.53f), inactive = new Color(.42f,.52f,.52f), live = new Color(.59f,.85f,.81f), recording = new Color(.95f,.59f,.49f);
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
        private PuzzlePlace[] places;

        void Awake()
        {
            Current = this;
            previousTime = Time.timeScale;
            nearBase = nearMist.anchoredPosition;
            farBase = farMist.anchoredPosition;
            places = FindObjectsOfType<PuzzlePlace>(true);
            motion = PlayerPrefs.GetInt("MistUI.Motion", 1) != 0;
            AudioListener.volume = PlayerPrefs.GetFloat("MistUI.Volume", 1f);
            RefreshSettings();
            if (finalBeacon) finalBeacon.Reached += OnReached;
            Show(MistPage.Title);
        }
        void OnDestroy()
        {
            if (finalBeacon) finalBeacon.Reached -= OnReached;
            if (Current == this) { Current = null; Time.timeScale = previousTime; }
        }
        void OnReached() { reached = true; endHint.SetActive(true); }
        public void Show(MistPage next)
        {
            page = next;
            for (int i=0; i<pages.Length; i++) pages[i].SetActive(i==(int)next);
            bool field = next == MistPage.Field;
            Time.timeScale = field ? previousTime : 0;
            blockFrame = Time.frameCount;
            RefreshCursor();
            if (next == MistPage.Bag) RefreshBag();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }
        void RefreshCursor()
        {
            bool lockIt = page == MistPage.Field && player && player.IsFirstPersonActive;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }
        public void Enter() { if (!transitioning && page == MistPage.Title) StartCoroutine(EnterField()); }
        IEnumerator EnterField()
        {
            transitioning = true;
            titleGroup.interactable = false;
            float duration = motion ? Mathf.Max(.1f, enterSeconds) : .12f;
            for (float time=0; time<duration; time+=Time.unscaledDeltaTime)
            {
                float t=time/duration;
                title.SetProgress(t);
                titleGroup.alpha = 1-Mathf.SmoothStep(0,1, Mathf.InverseLerp(.48f,1,t));
                yield return null;
            }
            started = true;
            transitioning = false;
            Show(MistPage.Field);
        }
        public void Pause() => Show(MistPage.Pause);
        public void Bag() => Show(MistPage.Bag);
        public void Guide() { returnTo = page; Show(MistPage.Guide); }
        public void Settings() { returnTo = page; Show(MistPage.Settings); }
        public void QuitDialog() { returnTo = page; Show(MistPage.Quit); }
        public void Back()
        {
            if (page == MistPage.Pause || page == MistPage.Bag) Show(MistPage.Field);
            else Show(returnTo);
        }
        public void ToggleMotion() { motion = !motion; PlayerPrefs.SetInt("MistUI.Motion", motion ? 1 : 0); PlayerPrefs.Save(); RefreshSettings(); }
        public void Volume() { float level = Mathf.Round(AudioListener.volume*4)+1; AudioListener.volume = (level>4?0:level)/4; PlayerPrefs.SetFloat("MistUI.Volume",AudioListener.volume); PlayerPrefs.Save(); RefreshSettings(); }
        void RefreshSettings() { volumeText.text=string.Format(volumeFormat,100*AudioListener.volume); motionText.text=motion?motionOn:motionOff; }
        public void Home() { SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
        public void QuitGame()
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
            if (transitioning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (page==MistPage.Field) Pause();
                else if (page==MistPage.Title) QuitDialog();
                else if (page!=MistPage.Credits) Back();
                return;
            }
            if (page==MistPage.Field && Input.GetKeyDown(KeyCode.I)) Bag();
            else if (page==MistPage.Bag && Input.GetKeyDown(KeyCode.I)) Back();
            else if (page==MistPage.Field && reached && Input.GetKeyDown(KeyCode.Return)) Show(MistPage.Credits);
        }
        void LateUpdate()
        {
            if (page!=MistPage.Field || !started) return;
            bool first = player.IsFirstPersonActive;
            if (Input.GetKeyDown(KeyCode.Tab)) RefreshCursor();
            view.text = first ? fieldView : mapView;
            reticle.SetActive(first);
            held.text = ItemName(hand.HeldItem);
            prompt.text = first ? hand.InteractionHint : "";
            int active=recorder.ActiveSlot;
            bool rec=recorder.State==PlaybackState.Recording;
            for (int i=0;i<slots.Length;i++)
            {
                Slot slot=slots[i]; bool available=i<recorder.GhostSlotCount;
                slot.root.gameObject.SetActive(available); if (!available) continue;
                float length=recorder.SlotDuration(i);
                bool playing=recorder.SlotPlaying(i), writing=rec && i==active;
                slot.marker.color=i==active ? selected : inactive;
                slot.state.text=writing?recordingSlot:playing?playingSlot:length>0?savedSlot:emptySlot;
                slot.meter.color=writing?recording:playing?live:inactive;
                slot.meter.fillAmount=writing?recorder.Elapsed/recorder.MaxRecordingDuration:playing?recorder.SlotRemaining(i)/Mathf.Max(.01f,length):length/recorder.MaxRecordingDuration;
            }
            timer.text=rec?string.Format(recordFormat,recorder.Elapsed,recorder.MaxRecordingDuration):recorder.SlotPlaying(active)?string.Format(playFormat,recorder.SlotRemaining(active)):string.Format(idleFormat,active+1,recorder.SlotDuration(active));
            if (!string.IsNullOrEmpty(recorder.Hint)) prompt.text=recorder.Hint;
        }
        string ItemName(CarryablePuzzleItem item) => item ? itemNames[(int)item.ItemKind] : emptyHand;
        void RefreshBag()
        {
            carried.text = ItemName(hand.HeldItem);
            var lines=new StringBuilder();
            foreach (var place in places) if (place && place.PlacedItem) lines.AppendLine(string.Format(installedFormat,ItemName(place.PlacedItem),place.name));
            installed.text=lines.Length==0?noInstall:lines.ToString().TrimEnd();
        }
    }
}

