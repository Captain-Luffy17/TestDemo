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
public static class FieldProof
{
 const string Key="Mist.FieldProof.Enabled";
 const string Shot="F:/Codex/Temp/FieldTape-Dec09/proof.png";
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static readonly Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
 static int step, frame;
 static double deadline;
 static float stamp;
 static bool anim;
 static FieldProof(){EditorApplication.update+=Tick;}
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
 static Texture2D tex; static RenderTexture rt;static int n;static double start;static System.IO.StreamWriter trace;static int lastCard=-1;
 static void Capture(){if(!rt){var win=EditorWindow.GetWindow(Game);for(var type=Game;type!=null&&!rt;type=type.BaseType)foreach(var f in type.GetFields(F|BindingFlags.DeclaredOnly))if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){rt=f.GetValue(win) as RenderTexture;if(rt)break;}Need(rt&&rt.width==1920&&rt.height==1080,"Game View 1080p");tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);}var old=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply(false);File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Shot),n.ToString("D5")+".jpg"),tex.EncodeToJPG(93));RenderTexture.active=old;}
 static double since;static CarryablePuzzleItem lamp;static Material film;static bool waveSeen;static int flashes;static string wanted;
 static object Read(object o,string key)=>o.GetType().GetField(key,F).GetValue(o);
 static void Set(object o,string key,object value)=>o.GetType().GetField(key,F).SetValue(o,value);
 static void Next(){step++;since=Time.realtimeSinceStartupAsDouble;}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{var u=MistInterface.Current;if(!u||Time.frameCount==frame)return;frame=Time.frameCount;var page=u.fieldTape;double age=Time.realtimeSinceStartupAsDouble-since;if(step>1&&age>28)throw new Exception("timeout step "+step);
 switch(step){case 0: if(frame<12)return;u.Enter();Next();break;
 case 1: if(u.page!=MistPage.Field)return;Next();break;
 case 2: if(age<.35)return;Need(u.slots.Length==9&&u.slots.Count(s=>s.gauge.selected)==1&&u.slots.All(s=>!s.gauge.stored),"nine empty slots, one selected");Need(u.view.text==u.fieldView&&Mathf.Abs(u.view.alpha-.45f)<.01f,"FPV resting alpha");Need(page.rightHand.item==-1,"empty hand");Need(u.timer.text=="01 / 0.0s","idle timer");Capture();n++;lamp=UnityEngine.Object.FindObjectsOfType<CarryablePuzzleItem>().First(x=>x.IsAvailable&&!x.CurrentPlace&&!x.IsCarried&&x.ItemKind==PuzzleItemKind.Flashlight); // Aim an available scene prop directly in front of the existing interaction ray in this play session.
 lamp.transform.position=u.hand.ViewCamera.transform.position+u.hand.ViewCamera.transform.forward*1.3f;Physics.SyncTransforms();Next();break;
 case 3: if(age<.25)return;Need(u.hand.InteractionHint.Contains("拿起") && page.interaction.text=="[ E ] 拾取 · 便携灯" && page.hintCursor.gameObject.activeSelf,"physics aim -> HUD pickup prompt: "+u.hand.InteractionHint+" / "+page.interaction.text);Capture();n++;lamp.Interact(u.hand);u.recorder.StartRecording();Next();break;
 case 4: if(u.recorder.Elapsed<1.4f)return;Need(page.rightHand.item==0&&u.timer.text!="01 / 0.0s","held lamp and live recording");u.recorder.StopRecording();u.recorder.StartPlayback();Next();break;
 case 5: if(age<.2)return;Need(u.recorder.SlotPlaying(0)&&u.slots[0].gauge.stored&&u.timer.text!="01 / 0.0s","saved and replaying");Set(u.recorder,"activeSlot",3);u.player.SendMessage("SetView",false);Next();break;
 case 6: if(age<.18)return;Need(u.slots[3].gauge.selected && !u.slots[0].gauge.selected && u.slots[0].gauge.stored&&u.timer.text=="04 / 0.0s","slot 04 selected while 01 stays saved");Need(u.view.text==u.mapView && u.view.alpha>.98f&&!u.reticle.activeSelf,"map view flash and reticle");Capture();n++;Next();break;
 case 7: if(age<1.3)return;Need(Mathf.Abs(u.view.alpha-.45f)<.01f,"view returns to rest");film=(Material)Read(UIInterference.Instance,"film");Next();break;
 case 8: var vec=film.GetVector("_Wave");if(vec.x<=0)return;Need(vec.x<=3.001f&&film.GetInt("_BandCount")==0&&film.GetVector("_Signal").z<0,"natural HUD event uses reduced wave only with brightness");u.recorder.StartRecording();Next();break;
 case 9: if(age<.12)return;Need(film.GetVector("_Wave").x==0&&film.GetVector("_Signal").y==1,"recording clears active interference");if(age<16.3)return;Need(u.recorder.State==PlaybackState.Recording,"remains recording across scheduled burst");SessionState.SetBool(Key,false);Debug.Log("FIELD_PROOF_OK");EditorApplication.Exit(0);break;}}
 catch(Exception ex){Debug.LogError(ex);SessionState.SetBool(Key,false);EditorApplication.Exit(2);}}
}
