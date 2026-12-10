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
public static class TapeProof
{
 const string Key="Mist.TapeProof.Enabled";
 const string Shot="F:/Codex/Workspace/MistTitle-Dec09/Title.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static TapeProof(){EditorApplication.update+=Tick;}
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
 static void Capture(string file){var win=EditorWindow.GetWindow(Game);win.Repaint(); RenderTexture rt=null;for(var type=Game;type!=null && !rt;type=type.BaseType){foreach(var f in type.GetFields(F|BindingFlags.DeclaredOnly)){if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){rt=f.GetValue(win) as RenderTexture;if(rt)break;}}}Need(rt&&rt.width==1280&&rt.height==720,"Game View target 1280x720");var last=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);if(SystemInfo.graphicsUVStartsAtTop){var pixels=tex.GetPixels32();var row=new Color32[rt.width];for(int y=0;y<rt.height/2;y++){int a=y*rt.width,b=(rt.height-1-y)*rt.width;Array.Copy(pixels,a,row,0,row.Length);Array.Copy(pixels,b,pixels,a,row.Length);Array.Copy(row,0,pixels,b,row.Length);}tex.SetPixels32(pixels);}tex.Apply();File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Shot),file),tex.EncodeToPNG());RenderTexture.active=last;UnityEngine.Object.DestroyImmediate(tex);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{if(deadline==0)deadline=EditorApplication.timeSinceStartup+80;if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("step "+step);var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;
 var tape=u.pages[0].GetComponent<TapeTitlePage>();var tap=tape.GetType();var pointer=tap.GetMethod("SamplePointer",F);var sig=tap.GetMethod("UpdateSignal",F);Vector2 over=new Vector2(1150,81);Vector2 away=new Vector2(640,360);Action<Vector2,double> sample=(v,t)=>pointer.Invoke(tape,new object[]{v,t});Action<int> count=n=>Need(tape.extraRows.Count(x=>x.interactable&&x.blocksRaycasts&&x.alpha==1)==n && tape.extraRows.Count(x=>!x.interactable&&!x.blocksRaycasts&&x.alpha==0)==3-n,"visible and clickable extras="+n);
 switch(step){case 0:if(Time.frameCount<15)return;tape.enabled=false;sample(away,20);sample(away,22);count(0);sig.Invoke(tape,new object[]{0});Need(tape.foreground.alpha==0,"boot 0");sig.Invoke(tape,new object[]{1});Need(Mathf.Approximately(tape.foreground.alpha,.4f),"boot .4");sig.Invoke(tape,new object[]{2});Need(tape.foreground.alpha==1,"boot 1");stamp=Time.realtimeSinceStartup;step++;break;
 case 1:if(Time.realtimeSinceStartup-stamp<.5f)return;Capture("Title.png");sig.Invoke(tape,new object[]{3});stamp=Time.realtimeSinceStartup;step++;break;
 case 2:if(Time.realtimeSinceStartup-stamp<.25f)return;Capture("Title-next.png");sample(over,30);sample(over,30.299);count(0);sample(over,30.301);count(1);sample(over,30.384);count(2);sample(over,30.468);count(3);stamp=Time.realtimeSinceStartup;step++;break;
 case 3:if(Time.realtimeSinceStartup-stamp<.35f)return;Capture("Title-hover.png");sample(away,32);sample(away,33.199);count(3);sample(away,33.201);count(0);foreach(var b in u.pages[0].GetComponentsInChildren<Button>())Need(b.onClick.GetPersistentEventCount()==1,"callback "+b.name);var enter=u.pages[0].GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Enter"));var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();var evt=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=over,button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};UnityEngine.EventSystems.EventSystem.current.RaycastAll(evt,hits);Need(hits.Count>0&&hits[0].gameObject==enter.gameObject,"enter hit through overlay");UnityEngine.EventSystems.ExecuteEvents.Execute(enter.gameObject,evt,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);step++;break;
 case 4:if(u.page==MistPage.Title)return;Need(u.page==MistPage.Field,"enter reaches field");Debug.Log("TAPE_PROOF_OK");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
 }}catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}
