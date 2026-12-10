using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using YesterdaysMe;

[InitializeOnLoad]
public static class PauseProof
{
 const string Key="Mist.PauseProof.Enabled";
 const string Shot="F:/Codex/Temp/PauseTape-Dec09/frames/proof.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static PauseProof(){EditorApplication.update+=Tick;}
 public static void Run(){
 var win=EditorWindow.GetWindow(Game);win.Show();win.Focus();
 var asm=typeof(EditorWindow).Assembly;var sizes=asm.GetType("UnityEditor.GameViewSizes");
 var all=typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance",F).GetValue(null);
 var group=sizes.GetMethod("GetGroup",F).Invoke(all,new object[]{GameViewSizeGroupType.Standalone});
 var gt=group.GetType();int idx=-1;var labels=(string[])gt.GetMethod("GetDisplayTexts",F).Invoke(group,null);
 for(int i=0;i<labels.Length;i++){var size=gt.GetMethod("GetGameViewSize",F).Invoke(group,new object[]{i});var t=size.GetType();if((int)t.GetProperty("width",F).GetValue(size)==1920 && (int)t.GetProperty("height",F).GetValue(size)==1080){idx=i;break;}}
 if(idx<0){var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),F,null,new object[]{Enum.ToObject(asm.GetType("UnityEditor.GameViewSizeType"),1),1920,1080,"Mist 1080p"},null);gt.GetMethod("AddCustomSize",F).Invoke(group,new[]{size});idx=labels.Length;}
 Game.GetProperty("selectedSizeIndex",F).SetValue(win,idx); EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");Directory.CreateDirectory(Path.GetDirectoryName(Shot));SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
 }
 static void Need(bool ok,string m){if(!ok)throw new Exception(m);Debug.Log("MIST_PASS "+m);}
 static void Rendered(TMP_Text t){t.ForceMeshUpdate();Need(t.isActiveAndEnabled&&t.textInfo.characterInfo.Take(t.textInfo.characterCount).Any(c=>c.isVisible)&&t.fontWeight==FontWeight.Light&&Mathf.Approximately(t.characterSpacing,12),t.name+" "+t.text);}
 static void Click(MistInterface u,string n,MistPage page){var b=u.pages[2].GetComponentsInChildren<Button>().Single(x=>x.name==n);b.onClick.Invoke();Need(u.page==page,n+" -> "+page);}
 static Texture2D tex; static RenderTexture rt;static int n;static double start;static System.IO.StreamWriter trace;static int lastCard=-1;
 static void Capture(){if(!rt){var win=EditorWindow.GetWindow(Game);for(var type=Game;type!=null&&!rt;type=type.BaseType)foreach(var f in type.GetFields(F|BindingFlags.DeclaredOnly))if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){rt=f.GetValue(win) as RenderTexture;if(rt)break;}Need(rt&&rt.width==1920&&rt.height==1080,"Game View 1080p");tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);}var old=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply(false);File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Shot),n.ToString("D5")+".jpg"),tex.EncodeToJPG(93));RenderTexture.active=old;}
 static void Hit(Button button,Camera cam){var rect=(RectTransform)button.transform;var pt=RectTransformUtility.WorldToScreenPoint(cam,rect.TransformPoint(rect.rect.center));var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pt};var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);Need(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"raycast "+button.name+" at "+pt);}

static double open,close;static bool hovered,exited;
static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;
 var page=u.pages[2];var tape=page.GetComponent<TapePausePage>(); var cam=u.GetComponent<Canvas>().worldCamera;
 if(step==0){if(frame<8)return;u.Enter();step++;return;}
 if(step==1){if(u.page!=MistPage.Field)return; open=Time.realtimeSinceStartupAsDouble;trace=new StreamWriter(Path.Combine(Path.GetDirectoryName(Shot),"trace.csv"));trace.WriteLine("frame,time,page");step++;}
 double t=Time.realtimeSinceStartupAsDouble-open;
 if(t>.3 && step==2){u.Pause();Need(u.page==MistPage.Pause && Time.timeScale==0,"pause freezes scene");step++;}
 if(step==3 && t>.8 && !hovered){Need(page.GetComponentsInChildren<Button>().Length==4,"four buttons");foreach(var b in page.GetComponentsInChildren<Button>())Hit(b,cam);Need(tape.status.text.EndsWith("01"),"real slot " +tape.status.text);foreach(var label in page.GetComponentsInChildren<TMP_Text>()){label.ForceMeshUpdate();Need(label.textInfo.characterInfo.Take(label.textInfo.characterCount).All(c=>!c.isVisible || c.character!='\u25a1'),label.text);}var opt=page.GetComponentsInChildren<TapePauseOption>().First(b=>b.name=="Guide");opt.OnPointerEnter(null);Need(opt.cursor.activeSelf&&opt.label.color.a==1,"stationary hover cursor");hovered=true;}
 if(step==3&&t>2.0){page.GetComponentsInChildren<TapePauseOption>().First(b=>b.name=="Guide").OnPointerExit(null);var btn=page.GetComponentsInChildren<Button>().First(b=>b.name=="Resume");btn.onClick.Invoke();Need(u.page==MistPage.Field&&Time.timeScale>0,"resume immediate");close=t;step++;}
 if(step==4&&t>3.5){foreach(var item in new[]{new{n="Guide",p=MistPage.Guide},new{n="Settings",p=MistPage.Settings},new{n="Quit",p=MistPage.Quit}}){u.Pause();var opt=page.GetComponentsInChildren<Button>().First(b=>b.name==item.n);opt.onClick.Invoke();Need(u.page==item.p,item.n+" route");u.Back();Need(u.page==MistPage.Pause,"return to pause");u.Back();}step++;}
 Capture();trace.WriteLine(n+","+t.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+u.page);trace.Flush();n++;
 if(t>3.7){trace.Close();Debug.Log("PAUSE_CLOSE "+close);SessionState.SetBool(Key,false);EditorApplication.Exit(0);}
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
