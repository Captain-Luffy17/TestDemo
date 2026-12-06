using UnityEngine;
namespace YesterdaysMe.FinalMap {
 public sealed class FinalWorldHint:MonoBehaviour {
  public int Floor {get;private set;} public bool Visible {get;private set;}
  Transform source;float range;Renderer body;TextMesh text;Material depth;
  public void Configure(int floor,Transform owner,float distance){Floor=floor;source=owner;range=distance;body=GetComponent<Renderer>();text=GetComponent<TextMesh>();
   if(!text.font)text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   depth=new Material(Shader.Find("YesterdaysMe/WorldTextDepth"));depth.mainTexture=text.font.material.mainTexture;body.sharedMaterial=depth;
  }
  public static int PlayerFloor(Vector3 feet)=>feet.y<10.7f?1:feet.y<22.3f?2:3;
  void LateUpdate(){
   var rig=FinalPlayerRig.Instance;if(!rig||!body)return;var camera=rig.ViewCamera;
   bool show=!rig.Overview&&PlayerFloor(rig.Feet)==Floor&&!(FinalUpperLevels.Instance&&FinalUpperLevels.Instance.Completed)&&Vector3.Distance(camera.transform.position,transform.position)<range;
   if(show&&Floor==1&&source&&FinalFloorOne.Instance){
    var lower=FinalFloorOne.Instance;var upper=FinalUpperLevels.Instance;bool revisiting=upper&&upper.ThirdVisited;
    if(source.name=="Box"&&(lower.BoxBlockingRight||lower.FirstMirrorSolved))show=false;
    if(source==lower.FinalSocket.transform&&!revisiting)show=false;
    if(source==lower.DarkSocket.transform&&!revisiting&&!(lower.EBottomLit&&!lower.BoxBlockingRight&&lower.RightMotion.AtTop))show=false;
    if(source==lower.BridgeSocket.transform&&!lower.BridgeLamp.Available&&!lower.BridgeSocket.Installed)show=false;
   }
   if(show&&Floor==2&&source&&source.name=="TAKE RETURN LAMP"&&FinalUpperLevels.Instance&&!FinalUpperLevels.Instance.ThirdVisited)show=false;
   if(show){Vector3 delta=transform.position-camera.transform.position;
    foreach(var hit in Physics.RaycastAll(camera.transform.position,delta.normalized,Mathf.Max(0,delta.magnitude-.08f),~0,QueryTriggerInteraction.Ignore)){
     if(hit.transform.IsChildOf(rig.transform)||hit.transform==source||(source&&hit.transform.IsChildOf(source))||hit.transform==transform)continue;
     show=false;break;
    }
   }
   Visible=show;body.enabled=show;if(show){transform.rotation=Quaternion.LookRotation(transform.position-camera.transform.position);depth.mainTexture=text.font.material.mainTexture;}
  }
  void OnDestroy(){if(depth)Destroy(depth);}
 }
}
