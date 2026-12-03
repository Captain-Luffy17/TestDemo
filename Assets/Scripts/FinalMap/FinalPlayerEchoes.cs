using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    [Serializable]
    public struct FinalEchoFrame
    {
        public float Time;
        public Vector3 Feet;
        public Quaternion Rotation;
    }
    public sealed class FinalEcho : MonoBehaviour
    {
        public bool Active {get; private set;}
        public Vector3 Feet => transform.position;
        public float Elapsed {get;private set;}
        public float Duration => frames==null||frames.Count==0 ? 0:frames[frames.Count-1].Time;
        List<FinalEchoFrame> frames;
        Renderer visual;
        Material material;
        float startTime;
        int cursor;
        public void Initialize(int slot)
        {
            var model=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            model.name="Recorded presence "+(slot+1);model.transform.SetParent(transform,false);
            model.transform.localPosition=Vector3.up*.9f;model.transform.localScale=new Vector3(.58f,.9f,.58f);
            // Ghosts are recorded positions only: no collision, no pushing, no platform parenting.
            var collider=model.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            visual=model.GetComponent<Renderer>();material=new Material(Shader.Find("Sprites/Default"));
            material.color=slot==0?new Color(.1f,.75f,1,.48f):new Color(.75f,.45f,1,.48f);
            visual.sharedMaterial=material;visual.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;visual.enabled=false;
        }
        public void Begin(List<FinalEchoFrame> recording)
        {
            if(recording==null||recording.Count<2) return;
            frames=new List<FinalEchoFrame>(recording);startTime=Time.time;cursor=0;Elapsed=0;Active=true;
            transform.SetParent(null,true);transform.position=frames[0].Feet;transform.rotation=frames[0].Rotation;
            if(visual) visual.enabled=true;
        }
        void Update()
        {
            if(!Active||frames==null) return;
            Elapsed=Time.time-startTime;
            if(Elapsed>Duration) {Dissolve();return;}
            while(cursor<frames.Count-2&&frames[cursor+1].Time<Elapsed) cursor++;
            var a=frames[cursor];var b=frames[Mathf.Min(cursor+1,frames.Count-1)];
            float fraction=Mathf.InverseLerp(a.Time,b.Time,Elapsed);
            transform.position=Vector3.Lerp(a.Feet,b.Feet,fraction);transform.rotation=Quaternion.Slerp(a.Rotation,b.Rotation,fraction);
        }
        public void Dissolve() {Active=false;if(visual) visual.enabled=false;}
        void OnDestroy() {if(material) Destroy(material);}
    }

    public sealed class FinalPlayerEchoes : MonoBehaviour
    {
        public static FinalPlayerEchoes Instance {get;private set;}
        public FinalEcho[] Echoes {get;private set;}
        public bool Recording {get;private set;}
        public int SelectedSlot {get;private set;}
        public const float MaxDuration=30;
        public float RecordingElapsed => Recording?Mathf.Min(Time.time-recordingStart,MaxDuration):0;
        public readonly List<FinalEchoFrame>[] Recordings={new List<FinalEchoFrame>(),new List<FinalEchoFrame>()};
        float recordingStart;
        GUIStyle style;
        void Awake()
        {
            Instance=this;Echoes=new FinalEcho[2];
            for(int i=0;i<2;i++) {var g=new GameObject("Final Echo slot "+(i+1));Echoes[i]=g.AddComponent<FinalEcho>();Echoes[i].Initialize(i);}
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(0);
            if(Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(1);
            if(Input.GetKeyDown(KeyCode.R)) {if(Recording) StopRecording();else StartRecording();}
            if(Input.GetKeyDown(KeyCode.F)) {if(Recording)StopRecording();PlaySlot(SelectedSlot);}
            if(Input.GetKeyDown(KeyCode.G)) {if(Recording)StopRecording();PlayAll();}
            if(Recording&&RecordingElapsed>=MaxDuration) StopRecording();
        }
        void LateUpdate() {if(Recording) Sample();}
        public void SelectSlot(int slot)
        {
            if(slot<0||slot>1) return;
            if(Recording) StopRecording();SelectedSlot=slot;
        }
        public void StartRecording()
        {
            if(!FinalPlayerRig.Instance) return;
            Recordings[SelectedSlot].Clear();Echoes[SelectedSlot].Dissolve();Recording=true;recordingStart=Time.time;Sample();
        }
        public void StopRecording() {if(!Recording)return;Sample(true);Recording=false;}
        void Sample(bool final=false)
        {
            var player=FinalPlayerRig.Instance;if(!player)return;
            var frames=Recordings[SelectedSlot];float elapsed=RecordingElapsed;
            if(frames.Count>0 && elapsed-frames[frames.Count-1].Time<(final?.0001f:.02f)) return;
            frames.Add(new FinalEchoFrame{Time=elapsed,Feet=player.Feet,Rotation=player.transform.rotation});
        }
        public void PlaySlot(int slot)
        {
            if(slot<0||slot>1)return;
            if(Recordings[slot].Count<2){if(FinalPlayerRig.Instance)FinalPlayerRig.Instance.Notify("该槽还没有录制。按 R 录制一段动作，再按 R 保存。");return;}
            Echoes[slot].Begin(Recordings[slot]);
        }
        public void PlayAll() {PlaySlot(0);PlaySlot(1);}
        public void ClearAll() {Recording=false;for(int i=0;i<2;i++){Echoes[i].Dissolve();Recordings[i].Clear();}}
        public static bool Occupies(Bounds bounds)
        {
            var player=FinalPlayerRig.Instance;
            if(player&&FootInside(bounds,player.Feet)) return true;
            if(Instance) foreach(var echo in Instance.Echoes) if(echo&&echo.Active&&FootInside(bounds,echo.Feet)) return true;
            return false;
        }
        static bool FootInside(Bounds bounds,Vector3 feet)
        {
            // Pressure plates accept feet within 25 cm of their surface, not bodies through a floor above.
            bounds.Expand(new Vector3(.25f,.3f,.25f));return bounds.Contains(feet+Vector3.up*.08f);
        }
        void OnGUI()
        {
            if(FinalUpperLevels.Instance && FinalUpperLevels.Instance.Completed) return;
            if(style==null) {style=new GUIStyle(GUI.skin.label){fontSize=16};style.normal.textColor=Color.cyan;}
            string text="";
            for(int i=0;i<2;i++)
            {
                float duration=Recordings[i].Count==0?0:Recordings[i][Recordings[i].Count-1].Time;
                string state=Recording&&SelectedSlot==i?"REC "+RecordingElapsed.ToString("0.0")+" / 30s":Echoes[i].Active?"PLAY "+Echoes[i].Elapsed.ToString("0.0")+" / "+duration.ToString("0.0")+"s":duration>0?"SAVED "+duration.ToString("0.0")+"s":"EMPTY";
                text+=(SelectedSlot==i?"> ":"  ")+"ECHO "+(i+1)+"  "+state+"\n";
            }
            GUI.Label(new Rect(Screen.width-290,20,280,70),text,style);
        }
        void OnDestroy() {if(Echoes!=null)foreach(var e in Echoes)if(e)Destroy(e.gameObject);if(Instance==this)Instance=null;}
    }
}
