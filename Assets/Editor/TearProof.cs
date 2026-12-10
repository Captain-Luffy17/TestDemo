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
public static class TearProof
{
 const string Key="Mist.TearProof.Enabled";
 const string Shot="F:/Codex/Temp/TitleTear-Dec09/frames/proof.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static TearProof(){EditorApplication.update+=Tick;}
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
 static double click;static bool reached;
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;var tap=u.pages[0].GetComponent<TapeTitlePage>();var cam=u.GetComponent<Canvas>().worldCamera;
 if(step==0){if(Time.frameCount<8)return;start=Time.realtimeSinceStartupAsDouble;trace=new StreamWriter(Path.Combine(Path.GetDirectoryName(Shot),"trace.csv"));trace.WriteLine("frame,time,page,count");step++;}
 double t=Time.realtimeSinceStartupAsDouble-start;
 if(t>=2.0 && click==0){var enter=tap.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Enter"));Hit(enter,cam);Need(!u.pages[0].GetComponent<UISignalPage>().staticReadout,"readout removed");Need(tap.titles.Length==3 && tap.titles[2].text=="ME","third title active");var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);UnityEngine.EventSystems.ExecuteEvents.Execute(enter.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);click=t;}
 if(!reached && u.page==MistPage.Field){reached=true;Need(t-click>2.12 && t-click<2.55,"field after "+(t-click)+" seconds");}
 if(t>2.9 && step==1){var atlas=tap.ash.mainTexture as Texture2D;if(atlas) File.WriteAllBytes("F:/Codex/Temp/TitleTear-Dec09/atlas.png",atlas.EncodeToPNG());var m=tap.ash.canvasRenderer.GetMesh(); Debug.Log("ASH_MESH "+m.vertexCount+" bounds "+m.bounds+" cull "+tap.ash.canvasRenderer.cull+" alpha "+tap.ash.canvasRenderer.GetInheritedAlpha()+" rect "+tap.ash.rectTransform.rect);step++;} if(n==0 || t>stamp+.013){Capture();trace.WriteLine(string.Join(",",n,t,u.page,tap.ash.Count));trace.Flush();stamp=(float)t;n++;}
 if(t>8.1){Debug.Log("TEAR_BANDS "+tap.ash.BandCount);trace.Close();Need(reached,"field reached");Need(tap.ash.Count>0 && tap.monogramAsh.Count>0,"right="+tap.ash.Count+" left="+tap.monogramAsh.Count);SessionState.SetBool(Key,false);EditorApplication.Exit(0);}
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
