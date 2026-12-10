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
public static class TitleSignalProof
{
 const string Key="Mist.TitleSignalProof.Enabled";
 const string Shot="F:/Codex/Temp/TitleSignal-Dec09/frames/proof.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static TitleSignalProof(){EditorApplication.update+=Tick;}
 public static void Run(){
 var win=EditorWindow.GetWindow(Game);win.Show();win.Focus();
 var asm=typeof(EditorWindow).Assembly;var sizes=asm.GetType("UnityEditor.GameViewSizes");
 var all=typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance",F).GetValue(null);
 var group=sizes.GetMethod("GetGroup",F).Invoke(all,new object[]{GameViewSizeGroupType.Standalone});
 var gt=group.GetType();int idx=-1;var labels=(string[])gt.GetMethod("GetDisplayTexts",F).Invoke(group,null);
 for(int i=0;i<labels.Length;i++){var size=gt.GetMethod("GetGameViewSize",F).Invoke(group,new object[]{i});var t=size.GetType();if((int)t.GetProperty("width",F).GetValue(size)==1280 && (int)t.GetProperty("height",F).GetValue(size)==720){idx=i;break;}}
 if(idx<0){var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),F,null,new object[]{Enum.ToObject(asm.GetType("UnityEditor.GameViewSizeType"),1),1280,720,"Mist 720p"},null);gt.GetMethod("AddCustomSize",F).Invoke(group,new[]{size});idx=labels.Length;}
 Game.GetProperty("selectedSizeIndex",F).SetValue(win,idx); EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");Directory.CreateDirectory(Path.GetDirectoryName(Shot));SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
 }
 static void Need(bool ok,string m){if(!ok)throw new Exception(m);Debug.Log("MIST_PASS "+m);}
 static void Rendered(TMP_Text t){t.ForceMeshUpdate();Need(t.isActiveAndEnabled&&t.textInfo.characterInfo.Take(t.textInfo.characterCount).Any(c=>c.isVisible)&&t.fontWeight==FontWeight.Light&&Mathf.Approximately(t.characterSpacing,12),t.name+" "+t.text);}
 static void Click(MistInterface u,string n,MistPage page){var b=u.pages[2].GetComponentsInChildren<Button>().Single(x=>x.name==n);b.onClick.Invoke();Need(u.page==page,n+" -> "+page);}
 static Texture2D tex; static RenderTexture rt;static int n;static double start;static System.IO.StreamWriter trace;static int lastCard=-1;
 static void Capture(){if(!rt){var win=EditorWindow.GetWindow(Game);for(var type=Game;type!=null&&!rt;type=type.BaseType)foreach(var f in type.GetFields(F|BindingFlags.DeclaredOnly))if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){rt=f.GetValue(win) as RenderTexture;if(rt)break;}Need(rt&&rt.width==1280&&rt.height==720,"Game View 720p");tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);}var old=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply(false);File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Shot),n.ToString("D5")+".jpg"),tex.EncodeToJPG(93));RenderTexture.active=old;}
 static void Hit(Button button,Camera cam){var rect=(RectTransform)button.transform;var pt=RectTransformUtility.WorldToScreenPoint(cam,rect.TransformPoint(rect.rect.center));var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=pt};var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);Need(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"raycast "+button.name+" at "+pt);}
 static bool previous; static int count; static int action; static RectTransform link; static Vector2 origin;
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;var fx=UIInterference.Instance; if(!fx)return;
 var film=(Material)typeof(UIInterference).GetField("film",F).GetValue(fx);var cam=u.GetComponent<Canvas>().worldCamera;
 if(step==0){Need(u.page==MistPage.Title,"cold title");start=Time.realtimeSinceStartupAsDouble;typeof(UIInterference).GetField("random",F).SetValue(fx,new System.Random(245));trace=new StreamWriter(Path.Combine(Path.GetDirectoryName(Shot),"trace.csv"));trace.WriteLine("frame,time,page,amplitude,k");step=1;}
 double t=Time.realtimeSinceStartupAsDouble-start;
 if(t>7.4 && action==0){Need(count>=2,"cold title and natural title bursts");u.Guide();action++;}
 if(t>9.2 && action==1){u.Back();action++;}
 if(t>11.1 && action==2){u.Settings();Need((bool)typeof(UIInterference).GetField("settingsDamp",F).GetValue(fx),"settings damp");action++;}
 if(t>13 && action==3){u.Back();u.Guide();u.Back();u.QuitDialog();var w0=film.GetVector("_Wave");Need(w0==Vector4.zero,"fast switching resets material");action++;}
 var w=film.GetVector("_Wave");bool on=w.y>0;
 if(on&&!previous){count++;if(u.page==MistPage.Title && count==1){Need(w.x>0&&u.GetComponentInChildren<TapeTitlePage>().foreground.alpha==1,"cold title wave after typography visible");}if(u.page==MistPage.Guide||u.page==MistPage.Settings||u.page==MistPage.Quit){Need(w.x>0&&Time.timeScale==0,"menu wave on paused clock "+u.page);}}
 previous=on;
 if(n==0||t>=stamp+.023){Capture();trace.WriteLine(string.Join(",",n,t,u.page,w.x,w.y));trace.Flush();n++;stamp=(float)t;}
 if(t>15.4){trace.Close();Need(count>=6,"title natural and four page opens, observed="+count);u.Show(MistPage.Field);Need(film.GetVector("_Wave")==Vector4.zero,"return to HUD resets wave");Debug.Log("TITLE_SIGNAL_OK");SessionState.SetBool(Key,false);EditorApplication.Exit(0);}
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
