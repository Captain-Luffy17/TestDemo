using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    public abstract class FinalInteractable : MonoBehaviour
    {
        internal static readonly List<FinalInteractable> Active = new List<FinalInteractable>();
        protected virtual void OnEnable() { Active.Add(this); }
        protected virtual void OnDisable() { Active.Remove(this); }
        public abstract string Prompt { get; }
        public virtual bool CanInteract => isActiveAndEnabled;
        public abstract void Interact(FinalPlayerRig player);
    }

    /// <summary>First-person movement uses a physical capsule. Tab is an observation camera; world time continues.</summary>
    public sealed class FinalPlayerRig : MonoBehaviour
    {
        public static FinalPlayerRig Instance { get; private set; }
        public Transform Root => transform;
        public Vector3 Feet => transform.position;
        public Camera ViewCamera { get; private set; }
        public Vector3 Checkpoint { get; private set; }
        public bool Overview { get; private set; }
        public string Objective = "Explore the numbered devices. Follow the light.";
        public float MoveSpeed = 6.5f;
        public float JumpSpeed = 8.2f;
        public bool ExternalInput;
        public Vector2 MovementInput;
        public bool JumpInput;
        public readonly List<FinalItem> Inventory = new List<FinalItem>();
        public int SelectedItemIndex;
        public FinalItem SelectedItem => Inventory.Count == 0 ? null : Inventory[Mathf.Clamp(SelectedItemIndex, 0, Inventory.Count - 1)];
        CharacterController controller;
        Camera overviewCamera;
        GameObject mapMarker;
        Bounds worldBounds;
        float yaw, pitch, velocityY, noticeUntil, overviewZoom=1;
        public Camera OverviewCamera => overviewCamera;
        public int FadedSurfaceCount => faded.Count;
        // Elevated diagonal view: keep ground distances visible around the player.
        readonly Vector3 overviewDirection = new Vector3(-.70f, 1.28f, .72f).normalized;
        bool wholeMap;
        string notice;
        FinalInteractable focused;
        public FinalInteractable Focused => focused;
        public bool InteractFocused() { UpdateFocus(); if(Overview || !focused) return false; focused.Interact(this); return true; }
        Transform support;
        Vector3 supportLocalPoint, supportWorldPoint;
        MeshRenderer[] mapSurfaces;
        readonly Dictionary<Renderer, Material[]> faded = new Dictionary<Renderer, Material[]>();
        readonly List<Renderer> restore = new List<Renderer>();
        Material cutaway;
        void PrepareCutaway()
        {
            mapSurfaces = FindObjectsOfType<MeshRenderer>();
            cutaway = new Material(Shader.Find("Sprites/Default"));
            cutaway.color = new Color(.35f, .44f, .52f, .13f);
        }
        GUIStyle label, title;
        bool initialized;

        void Awake() { Instance = this; }
        public void Initialize(Vector3 feet, Bounds mapBounds)
        {
            worldBounds = mapBounds;
            transform.position = feet;
            Checkpoint = feet;
            controller = GetComponent<CharacterController>();
            if (!controller) controller = gameObject.AddComponent<CharacterController>();
            controller.height=1.8f; controller.radius=.32f; controller.center=Vector3.up*.9f;
            controller.stepOffset=.34f; controller.slopeLimit=50; controller.skinWidth=.035f;
            var eye = new GameObject("Final first person camera"); eye.transform.SetParent(transform,false);
            eye.transform.localPosition=Vector3.up*1.62f;
            eye.tag="MainCamera"; ViewCamera=eye.AddComponent<Camera>(); ViewCamera.nearClipPlane=.06f; ViewCamera.farClipPlane=350; ViewCamera.fieldOfView=72;
            eye.AddComponent<AudioListener>();
            var over = new GameObject("Final 2.5D observation camera");
            overviewCamera=over.AddComponent<Camera>(); overviewCamera.orthographic=true;
            overviewCamera.nearClipPlane=.1f; overviewCamera.farClipPlane=500; overviewCamera.enabled=false;
            overviewCamera.clearFlags=CameraClearFlags.SolidColor;
            overviewCamera.backgroundColor=new Color(.045f,.060f,.075f);
            mapMarker=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mapMarker.name="当前位置"; mapMarker.transform.SetParent(transform,false);
            mapMarker.transform.localScale=new Vector3(.55f,.9f,.55f); mapMarker.transform.localPosition=Vector3.up*.9f;
            mapMarker.GetComponent<Collider>().enabled=false; Destroy(mapMarker.GetComponent<Collider>());
            var markerMaterial = new Material(Shader.Find("Sprites/Default"));
            markerMaterial.color=new Color(1,.75f,.2f);
            mapMarker.GetComponent<Renderer>().material=markerMaterial; mapMarker.SetActive(false);
            Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;
            yaw=transform.eulerAngles.y; initialized=true;
        }
        public void SetCheckpoint(Vector3 feet) { Checkpoint=feet; }
        public void Warp(Vector3 feet)
        {
            bool active=controller && controller.enabled;
            if (controller) controller.enabled=false;
            transform.position=feet; velocityY=0; support=null;
            if (controller) controller.enabled=active;
        }
        public void Notify(string text) { notice=text; noticeUntil=Time.unscaledTime+5; }
        public void LookAt(Vector3 point)
        {
            Vector3 direction=point-(Feet+Vector3.up*1.62f);
            if(direction.sqrMagnitude<.001f) return;
            Vector3 angles=Quaternion.LookRotation(direction).eulerAngles;
            yaw=angles.y; pitch=Mathf.DeltaAngle(0,angles.x);
            transform.rotation=Quaternion.Euler(0,yaw,0);
            if(ViewCamera) ViewCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        void Update()
        {
            if(!initialized) return;
            if(FinalUpperLevels.Instance && FinalUpperLevels.Instance.Completed) return;
            if(Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
            if(Input.GetMouseButtonDown(0) && !Overview && !ExternalInput) {Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false;}
            if(Input.GetKeyDown(KeyCode.Tab)) SetOverview(!Overview);
            if(Input.GetKeyDown(KeyCode.Q) && Inventory.Count>0) SelectedItemIndex=(SelectedItemIndex+1)%Inventory.Count;
            if(!Overview && !ExternalInput && Cursor.lockState==CursorLockMode.Locked)
            {
                yaw+=Input.GetAxisRaw("Mouse X")*2; pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-83,83);
                transform.rotation=Quaternion.Euler(0,yaw,0); ViewCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
            Move();
            UpdateFocus();
            if(!Overview && Input.GetKeyDown(KeyCode.E)) InteractFocused();
            if(Overview)
            {
                if(Input.GetKeyDown(KeyCode.M)) { wholeMap=!wholeMap; overviewZoom=1; }
                UpdateOverview();
            }
            if(Feet.y < worldBounds.min.y-15) { Warp(Checkpoint); Notify("失足后回到安全位置；携带道具保留。"); }
        }
        void Move()
        {
            if(controller==null || !controller.enabled) return;
            if(support && controller.isGrounded)
            {
                Vector3 now=support.TransformPoint(supportLocalPoint);
                Vector3 carry=now-supportWorldPoint;
                if(carry.magnitude<3) controller.Move(carry);
                supportWorldPoint=now;
            }
            Vector2 input=Overview ? Vector2.zero : ExternalInput ? MovementInput : new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            input=Vector2.ClampMagnitude(input,1);
            bool grounded=controller.isGrounded;
            if(grounded && velocityY<0) velocityY=-2;
            bool jump=!Overview && (ExternalInput ? JumpInput : Input.GetKeyDown(KeyCode.Space));
            JumpInput=false;
            if(jump && grounded) {velocityY=JumpSpeed; support=null;}
            velocityY=Mathf.Max(-32,velocityY-22*Time.deltaTime);
            Vector3 planar=(transform.right*input.x+transform.forward*input.y)*MoveSpeed;
            controller.Move((planar+Vector3.up*velocityY)*Time.deltaTime);
            if(Physics.Raycast(Feet+Vector3.up*.2f,Vector3.down,out RaycastHit hit,.5f,~0,QueryTriggerInteraction.Ignore) && hit.normal.y>.5f)
            {
                support=hit.transform; supportLocalPoint=support.InverseTransformPoint(Feet); supportWorldPoint=Feet;
            }
            else support=null;
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var crate=hit.collider.GetComponentInParent<FinalFloorOneCrate>();
            if(crate && Mathf.Abs(hit.normal.y)<.6f) {crate.PushFromPlayer(hit.moveDirection);return;}
            Rigidbody rb=hit.collider.attachedRigidbody;
            if(rb && !rb.isKinematic && hit.moveDirection.y>-.3f)
                rb.AddForce(new Vector3(hit.moveDirection.x,0,hit.moveDirection.z)*5,ForceMode.Acceleration);
        }
        void UpdateFocus()
        {
            focused=null; float best=float.MaxValue;
            if(Overview) return;
            foreach(var candidate in FinalInteractable.Active)
            {
                if(!candidate.CanInteract) continue;
                Vector3 to=candidate.transform.position-ViewCamera.transform.position;
                float distance=to.magnitude;
                if(distance>3.6f) continue;
                float dot=Vector3.Dot(ViewCamera.transform.forward,to.normalized);
                if(dot<-.15f) continue;
                // A close button may be below eye height. Prioritize aim, but keep it usable.
                float score=distance+(1-dot)*1.5f;
                if(score>=best) continue;
                bool blocked=false;
                foreach(var hit in Physics.RaycastAll(ViewCamera.transform.position,to.normalized,Mathf.Max(0,distance-.15f),~0,QueryTriggerInteraction.Ignore))
                {
                    if(hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(candidate.transform) || candidate.transform.IsChildOf(hit.transform)) continue;
                    if(hit.collider.GetComponentInParent<FinalItem>() || hit.collider.GetComponentInParent<FinalSocket>()) continue;
                    blocked=true; break;
                }
                if(!blocked) {best=score; focused=candidate;}
            }
        }
        public void SetOverview(bool enabled)
        {
            if(!initialized) return;
            RestoreHidden(); Overview=enabled; mapMarker.SetActive(enabled);
            ViewCamera.enabled=!enabled; overviewCamera.enabled=enabled;
            Cursor.lockState=enabled ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible=enabled;
            if(enabled) { wholeMap=false; overviewZoom=1; UpdateOverview(); }
        }
        void UpdateOverview()
        {
            if (mapSurfaces == null) PrepareCutaway();
            overviewZoom=Mathf.Clamp(overviewZoom-Input.mouseScrollDelta.y*.08f,.45f,1.6f);
            FrameOverview(overviewCamera.aspect);
            UpdateMapCutaway();
        }
        void FrameOverview(float aspect)
        {
            overviewCamera.transform.rotation=Quaternion.LookRotation(-overviewDirection,Vector3.up);
            if(!wholeMap)
            {
                Vector3 focus=Feet+Vector3.up*.9f;
                overviewCamera.transform.position=focus+overviewDirection*80f;
                overviewCamera.orthographicSize=13f*overviewZoom/Mathf.Min(1f,Mathf.Max(.5f,aspect));
                return;
            }
            Vector3 center=worldBounds.center;
            overviewCamera.transform.position=center+overviewDirection*150f;
            // Project every corner, rather than guessing a zoom for one screen resolution.
            float minX=float.PositiveInfinity,maxX=float.NegativeInfinity;
            float minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
            for(int i=0;i<8;i++)
            {
                Vector3 corner=center+Vector3.Scale(worldBounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                Vector3 p=overviewCamera.transform.InverseTransformPoint(corner);
                minX=Mathf.Min(minX,p.x);maxX=Mathf.Max(maxX,p.x);
                minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);
            }
            float fit=Mathf.Max((maxY-minY)*.5f,(maxX-minX)*.5f/Mathf.Max(.4f,aspect));
            overviewCamera.orthographicSize=(fit+2f)*overviewZoom;
            overviewCamera.transform.position+=overviewCamera.transform.right*((minX+maxX)*.5f)+overviewCamera.transform.up*((minY+maxY)*.5f);
        }
        void UpdateMapCutaway()
        {
            restore.Clear();
            Vector3 target=Feet+Vector3.up*.9f;
            Ray ray=overviewCamera.ViewportPointToRay(overviewCamera.WorldToViewportPoint(target));
            float limit=Vector3.Dot(target-ray.origin,ray.direction)-.45f;
            foreach(var surface in mapSurfaces)
            {
                if(!surface || !surface.enabled || surface.transform.IsChildOf(transform)) continue;
                Bounds bounds=surface.bounds;
                // Broadening the ray to the capsule's width keeps the whole body legible.
                bounds.Expand(.9f);
                bool blocks=bounds.size.sqrMagnitude>9 && bounds.IntersectRay(ray,out float hit) && hit<limit;
                // Foreground walls become a cutaway, while floors, steps and devices remain solid.
                bool wall=surface.transform.name.StartsWith("Bulkhead") || (surface.transform.parent && surface.transform.parent.name.StartsWith("Bulkhead"));
                bool frontWall=wall && Vector3.Dot(bounds.center-worldBounds.center,overviewDirection)>0 && bounds.size.y>2;
                bool fade=blocks || frontWall;
                if(fade && !faded.ContainsKey(surface))
                {
                    var original=surface.sharedMaterials;faded.Add(surface,original);
                    var replacement=new Material[original.Length];
                    for(int i=0;i<replacement.Length;i++)replacement[i]=cutaway;
                    surface.sharedMaterials=replacement;
                }
                else if(!fade && faded.ContainsKey(surface))restore.Add(surface);
            }
            foreach(var surface in restore){surface.sharedMaterials=faded[surface];faded.Remove(surface);}
        }
#if UNITY_EDITOR
        public void SaveOverviewFrame(string path,int width=1280,int height=720,bool wide=false)
        {
            bool wasOverview=Overview;
            float zoom=overviewZoom;
            bool previousWide=wholeMap;
            SetOverview(true);
            wholeMap=wide;
            FrameOverview((float)width/height);
            UpdateMapCutaway();
            var target=RenderTexture.GetTemporary(width,height,24);
            var previous=RenderTexture.active;
            var pixels=new Texture2D(width,height,TextureFormat.RGB24,false);
            try
            {
                overviewCamera.targetTexture=target;overviewCamera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();
                System.IO.File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                overviewCamera.targetTexture=null;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);Destroy(pixels);
                SetOverview(wasOverview);wholeMap=previousWide;overviewZoom=zoom;
                if(wasOverview) UpdateOverview();
            }
        }
#endif
        void RestoreHidden()
        {
            foreach (var pair in faded) if (pair.Key) pair.Key.sharedMaterials = pair.Value;
            faded.Clear();
        }
        void OnDestroy() {RestoreHidden(); if(cutaway) Destroy(cutaway); if(overviewCamera) Destroy(overviewCamera.gameObject); if(Instance==this) Instance=null;}
        void DrawFloorLabel(Vector3 anchor, string text, bool current)
        {
            Vector3 p=overviewCamera.WorldToScreenPoint(anchor);
            float y=Screen.height-p.y;
            if(p.z<=0 || y<90 || y>Screen.height-76 || p.x<40 || p.x>Screen.width) return;
            Rect box=new Rect(Mathf.Clamp(p.x-158f,10,Screen.width-156), y-15, 150,30);
            Color previous=GUI.color;
            GUI.color=new Color(.05f,.09f,.11f,.88f);
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=current?new Color(1f,.78f,.33f):new Color(.76f,.85f,.89f);
            GUI.DrawTexture(new Rect(box.x,box.y,3,30),Texture2D.whiteTexture);
            GUI.Label(new Rect(box.x+9,box.y+3,142,28),text,label);
            GUI.color=previous;
        }
        void OnGUI()
        {
            if(!initialized) return;
            if(label==null)
            {
                Font font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},16);
                label=new GUIStyle(GUI.skin.label){font=font,fontSize=16,wordWrap=true}; label.normal.textColor=new Color(.92f,.95f,1);
                title=new GUIStyle(label){fontSize=19,fontStyle=FontStyle.Bold};
            }
            if(FinalUpperLevels.Instance && FinalUpperLevels.Instance.Completed)
            {
                GUI.Label(new Rect(30, Screen.height-72, Screen.width-60, 56), "昨日的我   /   谢谢每一个曾等待你的自己。",title);
                return;
            }
            if(Overview)
            {
                GUI.Box(new Rect(16,16,Mathf.Min(900,Screen.width-32),66),GUIContent.none);
                GUI.Label(new Rect(30,24,Mathf.Min(870,Screen.width-60),52),CurrentObjective(),title);
            }
            else
            {
            GUI.Box(new Rect(16,16,Mathf.Min(680,Screen.width-32),185),GUIContent.none);
            GUI.Label(new Rect(30,26,640,52),CurrentObjective(),title);
            GUI.Label(new Rect(30,81,640,100),"WASD 移动 / Space 跳跃 / E 交互 / Tab 全图 / Q 切换携带物\n1、2 选择录制槽 / R 开始·结束录制 / F 播放当前槽 / G 同时播放\n"+InventoryText(),label);
            }
            if(focused && !Overview) GUI.Label(new Rect(Screen.width*.5f-260,Screen.height-100,520,60),"[E] "+focused.Prompt,title);
            if(Time.unscaledTime<noticeUntil) GUI.Label(new Rect(30,212,Mathf.Min(800,Screen.width-60),80),notice,title);
            if(!Overview) GUI.Label(new Rect(Screen.width/2-5,Screen.height/2-10,20,20),"+",label);
            else
            {
                GUI.Label(new Rect(30,Screen.height-70,Screen.width-60,50),"斜俯视 · 金色标记为本体 / M 切换当前区域与三层全图 / 滚轮缩放 / Tab 返回",label);
                int level=Feet.y>21 && Feet.z<-49?3:(Feet.y>10 && Feet.z<-18?2:1);
                DrawFloorLabel(new Vector3(18,4.7f,-9),"01   渡桥与升降台",level==1);
                DrawFloorLabel(new Vector3(18,11.3f,-34),"02   双镜与联动桥",level==2);
                DrawFloorLabel(new Vector3(18,23.4f,-60),"03   接光器与末门",level==3);
                Vector3 point=overviewCamera.WorldToScreenPoint(Feet+Vector3.up*2.1f);
                if(point.z>0)
                {
                    var old=GUI.color;GUI.color=new Color(1,.82f,.3f);
                    GUI.Label(new Rect(point.x-40,Screen.height-point.y-20,120,40),"▼ 你在这里",title);GUI.color=old;
                }
            }
        }
        string CurrentObjective()
        {
            var lower = FinalFloorOne.Instance;
            var upper = FinalUpperLevels.Instance;
            if (!lower || !upper) return Objective;
            if (upper.ThirdVisited)
            {
                if (!upper.FinalLamp.InInventory && !upper.BridgeLampSocket.Installed && !upper.FinalLampSocket.Installed)
                    return "三层 · 带上时序灯回访下层，楼梯灯留在原位。";
                if (!lower.FinalSupplyLit) return "一层回访 · 用暗道运送额外灯，让左岸两盏灯同时供光。";
                if (!upper.MirrorCircuitLit || Feet.y < 22) return "二层回访 · 地面镜归位，用时序灯临时降台，过桥时取回灯。";
                return "三层 · 把时序灯装入灯座，让残影在光束对齐时踩下停止踏板。";
            }
            if (Feet.y > 10.5f && Feet.z < -18) return "二层 · 两段残影分别守门、守桥。找齐两面镜子，点亮楼梯灯。";
            if (lower.EBottomLit) return "一层 · 左台升起时跨河。推开右台上的箱子，随右台上楼。";
            if (lower.FirstMirrorSolved) return "一层 · 右岸出现了第二盏灯，带回左岸的 04 灯座。";
            return Objective;
        }
        string InventoryText()
        {
            if(Inventory.Count==0) return "携带：无";
            var result="携带：";
            for(int i=0;i<Inventory.Count;i++) result+=(i==SelectedItemIndex ? "[" : "")+Inventory[i].DisplayName+(i==SelectedItemIndex ? "]" : "")+"  ";
            return result;
        }
    }
}
