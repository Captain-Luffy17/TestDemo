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
public static class MistPlayProof
{
 const string Key="Mist.Proof.Enabled";
 const string Shot="F:/Codex/Workspace/MistTypography-Dec09/Pause-1280x720.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static MistPlayProof(){EditorApplication.update+=Tick;}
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
 static void Capture(){var win=EditorWindow.GetWindow(Game);win.Repaint(); RenderTexture rt=null;for(var type=Game;type!=null && !rt;type=type.BaseType){foreach(var f in type.GetFields(F|BindingFlags.DeclaredOnly)){if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){rt=f.GetValue(win) as RenderTexture;if(rt)break;}}}Need(rt&&rt.width==1280&&rt.height==720,"Game View target 1280x720");var last=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);if(SystemInfo.graphicsUVStartsAtTop){var pixels=tex.GetPixels32();var row=new Color32[rt.width];for(int y=0;y<rt.height/2;y++){int a=y*rt.width,b=(rt.height-1-y)*rt.width;Array.Copy(pixels,a,row,0,row.Length);Array.Copy(pixels,b,pixels,a,row.Length);Array.Copy(row,0,pixels,b,row.Length);}tex.SetPixels32(pixels);}tex.Apply();File.WriteAllBytes(Shot,tex.EncodeToPNG());RenderTexture.active=last;UnityEngine.Object.DestroyImmediate(tex);}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{if(deadline==0)deadline=EditorApplication.timeSinceStartup+90;if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("step "+step);var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;
 switch(step){
 case 0:Need(u.page==MistPage.Title,"title entry");Need(u.GetComponentsInChildren<Text>(true).Length==53&&u.GetComponentsInChildren<TMP_Text>(true).Length==10,"53 legacy + 10 TMP");foreach(var t in u.pages[0].GetComponentsInChildren<TMP_Text>())Rendered(t);
 var en=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/BarlowCondensed-Light SDF.asset");var cn=en.fallbackFontAssetTable.Single();Need(File.ReadAllText("charset.txt").Where(c=>!char.IsControl(c)).All(c=>cn.HasCharacter(c)&&en.HasCharacter(c,true,false)) && cn.atlasTextures.Where(x=>x).All(x=>x.width==1024&&x.height==1024)&&cn.faceInfo.pointSize==64,"serialized glyph coverage and Barlow fallback");
 anim=false;
 u.Enter();
 step++;
 break;
 case 1:
 if(u.page==MistPage.Title){
     var transition=u.pages[(int)MistPage.Title].GetComponent<TapeTitlePage>();
     anim |= transition.ash.isActiveAndEnabled && transition.ash.BandCount>0 && transition.titles.All(text=>!text.enabled);
     break;
 }
 Need(anim,"title scan-band dissolve");
 Need(u.page==MistPage.Field,"field entered");u.player.SendMessage("SetView",true);step++;break;
 case 2:foreach(var t in u.pages[1].GetComponentsInChildren<TMP_Text>())Rendered(t);Need(u.view.text==u.fieldView&&u.timer.text.Contains("残影"),"first person and idle");u.player.SendMessage("SetView",false);u.recorder.StartRecording();step++;break;
 case 3:if(u.recorder.Elapsed<.7f)return;Need(u.view.text==u.mapView && u.timer.text.Contains("录制"),"overview + live recorder "+u.timer.text);u.player.SendMessage("SetView",true);stamp=u.recorder.Elapsed;u.Pause();step++;break;
 case 4:foreach(var t in u.pages[2].GetComponentsInChildren<TMP_Text>())Rendered(t);Need(Time.timeScale==0&&u.recorder.Elapsed==stamp,"pause freezes recorder");Need(u.pages[2].GetComponentsInChildren<Button>().All(x=>x.colors.normalColor.a==0&&x.colors.selectedColor.a>.11f),"pause button tint");step++;break;
 case 5:Capture();Click(u,"Guide",MistPage.Guide);u.Back();Click(u,"Settings",MistPage.Settings);u.Back();Click(u,"Quit",MistPage.Quit);u.Back();Click(u,"Resume",MistPage.Field);u.recorder.StopRecording();u.recorder.StartPlayback();step++;break;
 case 6:Need(u.timer.text.Contains("回放")&&u.recorder.SlotPlaying(0),"playback countdown "+u.timer.text);step++;break;
 case 7:if(u.recorder.SlotPlaying(0))return;Need(u.timer.text.Contains("残影"),"recorder returns to idle");Debug.Log("MIST_PROOF_COMPLETE");SessionState.SetBool(Key,false);EditorApplication.Exit(0);break;
 }}catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}


