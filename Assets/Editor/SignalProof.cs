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
public static class SignalProof
{
 const string Key="Mist.SignalProof.Enabled";
 const string Shot="F:/Codex/Temp/MistSignalCapture2/proof.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static SignalProof(){EditorApplication.update+=Tick;}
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
 static int invalidations; static bool checking; static RectTransform link; static Vector2 linkAnchor; static void Dirty(){if(checking)invalidations++;} static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{if(deadline==0)deadline=EditorApplication.timeSinceStartup+105;if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;var fx=UIInterference.Instance;var film=(Material)typeof(UIInterference).GetField("film",F).GetValue(fx);var cam=u.GetComponent<Canvas>().worldCamera;
 switch(step){case 0:if(frame<15)return;Need(u.page==MistPage.Title&&cam&&cam.targetTexture,"camera canvas and RT");Hit(u.pages[0].GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Enter")),cam);step++;break;
 case 1:if(lastCard<7){lastCard++;u.Show((MistPage)lastCard);var subscribers=(System.Collections.Generic.HashSet<Transform>)typeof(UIInterference).GetField("activePages",F).GetValue(fx);Need(subscribers.Count==1&&subscribers.Contains(u.pages[lastCard].transform),"active subscriber "+lastCard);break;}u.Show(MistPage.Title);step++;break;
 case 2:fx.enabled=false;typeof(UIInterference).GetField("random",F).SetValue(fx,new System.Random(263));fx.enabled=true;start=Time.realtimeSinceStartupAsDouble;trace=new StreamWriter(Path.Combine(Path.GetDirectoryName(Shot),"trace.csv"));trace.WriteLine("frame,time,levelK,amplitude,split,alpha,bar,bands,page");step++;break;
 case 3:double elapsed=Time.realtimeSinceStartupAsDouble-start;if(n>0&&elapsed<stamp+.022)return;if(elapsed>3&&u.page==MistPage.Title)u.Guide();if(elapsed>4 && !checking){foreach(var graphic in u.pages[4].GetComponentsInChildren<Graphic>())graphic.RegisterDirtyLayoutCallback(Dirty);link=(RectTransform)u.pages[4].GetComponentsInChildren<Button>().Single().transform;linkAnchor=link.anchoredPosition;checking=true;}var w=film.GetVector("_Wave");var v=film.GetVector("_Signal");if(w.y>0&&anim==false){Hit(u.pages[4].GetComponentsInChildren<Button>().Single(),cam);anim=true;}if(w.y==0)anim=false;Capture();trace.WriteLine(string.Join(",",n,elapsed,w.y,w.x,v.x,v.y,v.z,film.GetInt("_BandCount"),u.page));trace.Flush();stamp=(float)elapsed;n++;if(elapsed<24)break;trace.Close();checking=false;Need(invalidations==0&&link.anchoredPosition==linkAnchor,"zero guide layout invalidations and stable button during capture");step++;break;
 case 4:u.Show(MistPage.Settings);Need((bool)typeof(UIInterference).GetField("settingsDamp",F).GetValue(fx),"settings damp on");fx.SetDamp(true);u.Show(MistPage.Title);Need(!(bool)typeof(UIInterference).GetField("settingsDamp",F).GetValue(fx)&&(bool)typeof(UIInterference).GetField("externalDamp",F).GetValue(fx),"independent dialogue damp");fx.SetDamp(false);u.Enter();step++;break;
 case 5:if(u.page==MistPage.Title)return;Need(u.page==MistPage.Field,"field entered");u.player.SendMessage("SetView",false);u.Pause();step++;break;
 case 6:Hit(u.pages[2].GetComponentsInChildren<Button>().First(),cam);u.Back();Need(u.page==MistPage.Field,"overview pause and resume");Debug.Log("SIGNAL_PROOF_OK");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
 }}catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
