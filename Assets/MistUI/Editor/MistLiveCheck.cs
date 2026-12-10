using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YesterdaysMe;
using System.Linq;
using System;
using System.IO;

[InitializeOnLoad]
public static class MistLiveCheck
{
    const string Key="YM.LiveCheck";
    static string Result => Path.GetFullPath("Library/MistUI-check.txt");
    static int step;
    static float stamp;
    static double since;
    static MistLiveCheck() { EditorApplication.update += Tick; }

    [MenuItem("Yesterday UI/运行界面检查", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Yesterday UI/运行界面检查")]
    public static void Start()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");
        MistInterfaceInspector.OpenInterface();
        File.WriteAllText(Result,"Edit mode opened\n");
        SessionState.SetInt(Key,1);
        SessionState.SetString("YM.CheckStart", DateTime.UtcNow.Ticks.ToString());
        EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
        File.AppendAllText(Result,"PASS "+message+"\n");
    }
    static void Tick()
    {
        int mode=SessionState.GetInt(Key,0);
        if(mode==0)return;
        if(mode==2)
        {
            if(!EditorApplication.isPlayingOrWillChangePlaymode)
            { SessionState.SetInt(Key,0);MistInterfaceInspector.OpenInterface();File.AppendAllText(Result,"Edit mode ready\n"); }
            return;
        }
        if(!EditorApplication.isPlaying || EditorApplication.isPaused)return;
        var u=MistInterface.Current;
        if(!u)return;
        try
        {
            if (long.TryParse(SessionState.GetString("YM.CheckStart",""),out var ticks) && (DateTime.UtcNow - new DateTime(ticks)).TotalSeconds > 45) throw new TimeoutException("UI check timed out");
            switch(step)
            {
                case 0:
                    Check(u.page==MistPage.Title && u.pages.Count(p=>p.activeSelf)==1 && u.pages.Length==8,"eight editable pages with title active");
                    Check(u.slots.Length==9 && u.recorder.GhostSlotCount==9 && u.player && u.hand && u.finalBeacon,"nine slots and gameplay bindings");
                    var buttons=u.GetComponentsInChildren<Button>(true);
                    Check(buttons.Contains(u.signalStrengthText.GetComponentInParent<Button>()) && buttons.All(b=>b==DialogueDirector.Current.languageButton || (b.onClick.GetPersistentEventCount()>0 && b.onClick.GetPersistentTarget(0)==u)),"all menu buttons bound to scene instance");
                    buttons.Single(b=>b.name.StartsWith("Guide ·")).onClick.Invoke();Check(u.page==MistPage.Guide,"title guide button");
                    u.Back();u.Settings();Check(u.page==MistPage.Settings,"settings");u.Back();u.QuitDialog();u.Back();Check(u.page==MistPage.Title,"cancel quit to title");
                    buttons.Single(b=>b.name.StartsWith("Enter ·")).onClick.Invoke();since=EditorApplication.timeSinceStartup;step++;break;
                case 1:
                    if(u.page==MistPage.Title && EditorApplication.timeSinceStartup-since<12)return;
                    Check(u.page==MistPage.Field && Time.timeScale>0,"title transition to live level");u.recorder.StartRecording();step++;break;
                case 2:
                    if(u.recorder.Elapsed<.65f)return;
                    u.Pause();stamp=u.recorder.Elapsed;since=EditorApplication.timeSinceStartup;step++;break;
                case 3:
                    if(EditorApplication.timeSinceStartup-since<.35)return;
                    Check(MistInterface.Blocked && u.recorder.Elapsed==stamp && Time.timeScale==0,"pause freezes active recording");
                    u.Back();u.recorder.StopRecording();u.recorder.StartPlayback();Check(u.recorder.SlotPlaying(0),"saved recording replays");
                    u.Bag();Check(u.page==MistPage.Bag && u.bagPage.cells[30].graphic.item==null,"inventory reads actual empty hand");u.Show(MistPage.Field);
                    var item=UnityEngine.Object.FindObjectsOfType<CarryablePuzzleItem>().First(a=>a.IsAvailable && !a.CurrentPlace && !a.IsCarried && a.ItemKind==PuzzleItemKind.Flashlight);
                    item.Interact(u.hand);u.Bag();Check(u.hand.HeldItem==item && u.bagPage.cells[30].graphic.item==item,"picked-up flashlight appears in inventory");u.Show(MistPage.Field);
                    var socket=UnityEngine.Object.FindObjectsOfType<PuzzlePlace>().First(a=>a.Accepts(item));
                    socket.Interact(u.hand);u.Bag();Check(socket.PlacedItem==item && !u.hand.HeldItem && u.bagPage.installed.text.Contains(socket.name),"installed flashlight moves to socket list");u.Show(MistPage.Field);
                    u.player.SendMessage("SetView",false);step++;break;
                case 4:
                    if(u.recorder.SlotPlaying(0))return;
                    Check(!u.reticle.activeSelf && u.view.text==u.mapView,"observer HUD hides first-person reticle"); Check(u.recorder.SlotDuration(0)>0,"recording retained after playback");
                    u.finalBeacon.SendMessage("OnTriggerEnter",u.player.GetComponent<Collider>());
                    Check(u.endHint.activeSelf && u.page==MistPage.Field,"player beacon event leaves level visible");u.Show(MistPage.Credits);Check(u.pages[7].activeSelf,"credits");u.Home();step++;break;
                case 5:
                    if (u.page==MistPage.Credits) return;
                    Check(u.page==MistPage.Title && u.titleGroup.interactable,"fresh title after scene reload");
                    SessionState.SetInt(Key,2); EditorApplication.isPlaying=false;break;
            }
        }
        catch(Exception e){Debug.LogError(e); File.AppendAllText(Result,"FAIL "+e+"\n");SessionState.SetInt(Key,2);EditorApplication.isPlaying=false;}
    }
}





