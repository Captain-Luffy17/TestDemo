using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[InitializeOnLoad]
public static class EndingProof
{
 const string Key="Yesterday.EndingProof";
 static readonly BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static int step,frame,shot; static double deadline; static float stamp; static Type Game=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"); static bool triggered;
 static string output="F:/Codex/Workspace/YesterdayEnding-Dec10";
 static EndingProof(){EditorApplication.update+=Tick;}
 public static void Run(){Directory.CreateDirectory(output);var view=EditorWindow.GetWindow(Game);view.Show();view.Focus();EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");SessionState.SetBool(Key,true);Time.captureDeltaTime=1f/30;EditorApplication.isPlaying=true;}
 static void Need(bool ok,string message){if(!ok)throw new Exception(message);Debug.Log("ENDING_PROOF "+message);}
 static string PathOf(Transform t){var parts=new System.Collections.Generic.Stack<string>();while(t){parts.Push(t.name);t=t.parent;}return string.Join("/",parts.ToArray());}
 static T Find<T>(string path) where T:Component=>UnityEngine.Object.FindObjectsOfType<T>(true).FirstOrDefault(x=>x.transform.parent&&x.transform.parent.name==path || x.name==path);
 static RenderTexture GameTarget(){for(Type t=Game;t!=null;t=t.BaseType)foreach(var f in t.GetFields(F|BindingFlags.DeclaredOnly))if(typeof(RenderTexture).IsAssignableFrom(f.FieldType)){var rt=f.GetValue(EditorWindow.GetWindow(Game)) as RenderTexture;if(rt)return rt;}return null;}
 static void Capture(){try{var rt=GameTarget();if(!rt)return;var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);if(SystemInfo.graphicsUVStartsAtTop){var px=tex.GetPixels32();var row=new Color32[rt.width];for(int y=0;y<rt.height/2;y++){int a=y*rt.width,b=(rt.height-1-y)*rt.width;Array.Copy(px,a,row,0,row.Length);Array.Copy(px,b,px,a,row.Length);Array.Copy(row,0,px,b,row.Length);}tex.SetPixels32(px);}tex.Apply();File.WriteAllBytes(Path.Combine(output,$"frame_{shot++:D5}.png"),tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);RenderTexture.active=old;}catch{}}
 static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;try{
 if(deadline==0)deadline=EditorApplication.timeSinceStartup+600;if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("proof timed out at "+step);
 if(Time.frameCount==frame)return;frame=Time.frameCount; if(triggered)Capture();
 var ui=MistInterface.Current;if(!ui)return;var director=DialogueDirector.Current;
 if(step==0){if(Time.frameCount<10)return;ui.Show(MistPage.Field);stamp=Time.realtimeSinceStartup;step++;return;}
 if(step==1){if(director&&director.ActiveId!=null){director.Advance();return;}if(Time.realtimeSinceStartup-stamp<.4f)return;var items=UnityEngine.Object.FindObjectsOfType<CarryablePuzzleItem>(true).Where(i=>i.IsAvailable&&!i.IsCarried&&!i.CurrentPlace).ToList();
 string[] wanted={"Layer1/LighterPlace","Layer1/MirrorPlace (1)","Layer2/Receipter&Mirror/MirrorPlace","Layer2/Receipter&Mirror 2/MirrorPlace","Layer1/Button&Bridge/Bridge/LighterPlace 2","Layer1/LighterPlace 2 (2)","Layer2/LighterPlace","Layer3/LighterPlace (1)"};
 foreach(var visibility in UnityEngine.Object.FindObjectsOfType<PowerVisibilityTarget>(true)) visibility.SetPowered(true);
 foreach(string route in wanted){var socket=UnityEngine.Object.FindObjectsOfType<PuzzlePlace>(true).FirstOrDefault(x=>PathOf(x.transform)==route || PathOf(x.transform).EndsWith("/"+route,StringComparison.Ordinal));if(!socket){Debug.LogWarning("ENDING_PROOF missing socket "+route);continue;}var item=items.FirstOrDefault(x=>socket.Accepts(x));if(!item){Debug.LogWarning("ENDING_PROOF missing item for "+route);continue;}ui.hand.TryHold(item);var before=socket.PlacedItem;socket.Interact(ui.hand);Need(socket.PlacedItem!=before,"placed "+route);items.Remove(item);}
 stamp=Time.realtimeSinceStartup;step++;return;}
 if(step==2){if(director&&director.ActiveId!=null){director.Advance();return;}if(Time.realtimeSinceStartup-stamp<1)return;
 foreach(var beam in UnityEngine.Object.FindObjectsOfType<BeamOptics>(true))if(beam.TryGetPathBounds(out _))Debug.Log("ENDING_PATH "+beam.name);
 var goal=UnityEngine.Object.FindObjectsOfType<ExitGoal>(true).FirstOrDefault();Need(goal,"ExitGoal exists");var player=UnityEngine.Object.FindObjectsOfType<PlayerController>(true).FirstOrDefault();Need(player,"Player exists");
 var trigger=goal.GetComponent<Collider>();Need(trigger,"ExitGoal collider exists");var body=player.GetComponent<Rigidbody>();body.position=trigger.bounds.center;Physics.SyncTransforms();step++;stamp=Time.realtimeSinceStartup;triggered=true;return;}
 if(step==3){if(!ui.GetComponent<TapeEndingSequence>() && Time.realtimeSinceStartup-stamp>1){var goal=UnityEngine.Object.FindObjectsOfType<ExitGoal>(true).FirstOrDefault();var collider=UnityEngine.Object.FindObjectsOfType<Collider>(true).FirstOrDefault(c=>c.transform==goal.transform);var player=UnityEngine.Object.FindObjectsOfType<PlayerController>(true).FirstOrDefault();var pc=player.GetComponentInChildren<Collider>();typeof(ExitGoal).GetMethod("OnTriggerEnter",F).Invoke(goal,new object[]{pc});}var sequence=ui.GetComponent<TapeEndingSequence>();if(!sequence)return;var request=typeof(TapeEndingSequence).GetMethod("RequestShutdown",F);if(request!=null&&Time.realtimeSinceStartup-stamp>11){request.Invoke(sequence,null);stamp=Time.realtimeSinceStartup;return;}if(Time.realtimeSinceStartup-stamp>22)throw new TimeoutException("ending visual did not start");}
 }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}}
}