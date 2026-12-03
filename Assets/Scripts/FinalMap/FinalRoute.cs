#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
namespace YesterdaysMe.FinalMap {
public sealed class FinalRoute : MonoBehaviour {
 public FinalPlayerRig Rig => FinalPlayerRig.Instance;
 public bool MissBox => Array.IndexOf(Environment.GetCommandLineArgs(),"-missBox")>=0;
 public bool CarryExtra => Array.IndexOf(Environment.GetCommandLineArgs(),"-carryExtra")>=0;
 public void Require(bool ok,string description) {if(!ok) throw new InvalidOperationException(description+" at "+Rig.Feet); Mark(description);}
 public void Mark(string note) {Debug.Log("ROUTE " + note+" | "+Rig.Feet.ToString("F2"));}
 public IEnumerator Wait(float seconds) {float end=Time.time+seconds; while(Time.time<end) yield return null;}
 public IEnumerator Walk(Vector3 world,bool jump=false) {
  float end=Time.time+Mathf.Max(4,Vector3.Distance(world,Rig.Feet)/Rig.MoveSpeed*3+2);
  while(Time.time<end) {
   Vector3 d=world-Rig.Feet; d.y=0;
   if(d.magnitude<.15f && Mathf.Abs(world.y-Rig.Feet.y)<1.15f) {Rig.MovementInput=Vector2.zero; yield break;}
   if(jump && Rig.GetComponent<CharacterController>().isGrounded){Rig.JumpInput=true;jump=false;}
   if(d.sqrMagnitude>.0025f) Rig.LookAt(Rig.Feet+Vector3.up*1.62f+d.normalized);
   Rig.MovementInput=Vector2.up*Mathf.Clamp01(d.magnitude/Mathf.Max(.05f,Rig.MoveSpeed*Time.deltaTime)); yield return null;
  }
  Rig.MovementInput=Vector2.zero; string nearby=""; foreach(var c in Physics.OverlapSphere(Rig.Feet+Vector3.up*.6f,1f))nearby+=c.name+" ";throw new Exception("Walk blocked toward "+world.ToString("F2")+" from "+Rig.Feet.ToString("F2")+" near "+nearby);
 }
 public IEnumerator Use(FinalInteractable device) {
  if(!device) throw new Exception("Missing device"); Rig.LookAt(device.transform.position); yield return null;
  if(Rig.Focused!=device || !Rig.InteractFocused()) throw new Exception("Cannot operate "+device.name+" at "+device.transform.position+" from "+Rig.Feet+" focus="+(Rig.Focused?Rig.Focused.name:"none")); yield return null;
 }
 static string Option(string name)
 {
  var args = Environment.GetCommandLineArgs();
  int index = Array.IndexOf(args, name);
  return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
 }
 IEnumerator CaptureMap(string path)
 {
  if (string.IsNullOrEmpty(path)) yield break;
  Rig.SetOverview(true);
  yield return null;
  yield return null;
  Rig.SaveOverviewFrame(path);
  string wide=Option("-wideMapPath");
  if(wide!=null) Rig.SaveOverviewFrame(wide,wide:true);
  Rig.SetOverview(false);
 }
 IEnumerator Run()
 {
  yield return null;
  yield return null;
  Rig.ExternalInput = true;
  Mark("spawn");
  yield return Wait(.6f);
  Require(Rig.GetComponent<CharacterController>().isGrounded, "standing on map");
  var contacts=FindObjectsOfType<FinalOpticalLink>();
  Require(contacts.Length==6 && System.Array.TrueForAll(contacts,c=>!c.Beam.Lit), "spawn has no powered output strokes");
  yield return CaptureMap(Option("-mapFramePath"));
  yield return FinalLowerRoute.First(this);
  Require(System.Array.FindAll(contacts,c=>c.Beam.Lit).Length==2, "only two lower optical contacts powered on first ascent");
  yield return FinalUpperRoute.First(this);
  yield return FinalLowerRoute.Revisit(this);
  yield return FinalUpperRoute.Revisit(this);
  Require(FindObjectOfType<FinalUpperLevels>().Completed, "ME completed");
  yield return null;
  var readout = FindObjectOfType<FinalMapReadout>();
  for(int frameIndex=0;frameIndex<900 && !readout.Visible;frameIndex++) yield return null;
  Require(readout.Visible && readout.HasStraightBase, "ME readout uses straight live E base");
  string framePath = Option("-finalFramePath");
  string tracePath = Option("-traceFramePath");
  string framesDir=Option("-sequenceDir");
  int sequenceIndex=0;
  float began = Time.unscaledTime;
  while (!readout.PresentationComplete && Time.unscaledTime-began < 15f)
  {
   if(framesDir!=null && Time.unscaledTime-began >= sequenceIndex*.25f)
   {
    readout.SaveFrame(System.IO.Path.Combine(framesDir,sequenceIndex.ToString("D3")+".png"));
    sequenceIndex++;
   }
   if (tracePath != null && Time.unscaledTime-began > 3.75f)
   {
    readout.SaveFrame(tracePath);
    tracePath = null;
   }
   yield return null;
  }
  Require(System.Array.TrueForAll(contacts,c=>c.Beam.Lit), "six functional links remain lit at the exit");
  Require(readout.HasLiveCrown, "live third-floor timing beam forms E crown");
  Require(readout.PresentationComplete, "all three optical feeds revealed");
  if (framePath != null) readout.SaveFrame(framePath);
 }
 bool runtimeError;
 void OnLog(string msg,string trace,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)runtimeError=true;}
 IEnumerator Start(){Application.logMessageReceived+=OnLog; Time.captureDeltaTime=1f/60f; var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){object next=null;try{var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}next=top.Current;}catch(Exception ex){Debug.LogError("ROUTE FAILED "+ex);EditorApplication.Exit(2);yield break;}if(next is IEnumerator nested)stack.Push(nested);else yield return next;}Debug.Log(runtimeError?"ROUTE FAILED runtime error":"ROUTE PASS");EditorApplication.Exit(runtimeError?3:0);}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Auto(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-finalRoute")>=0)new GameObject("Route verification").AddComponent<FinalRoute>();}
}
}
#endif
