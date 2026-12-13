using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YesterdaysMe;
using YesterdaysMe.Art;

public static class ClarityInspection
{
    const string ScenePath = "Assets/TestFinalScene.unity";
    const string Folder = "Assets/Debug/Clarity";
    const int Fps = 60;

    public static void BatchCapture()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Capture();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root = new GameObject("Layer3");
        var doors = new DoorMover[3];
        for(int i=0;i<3;i++) {
            doors[i]=new GameObject("Door").AddComponent<DoorMover>();
            doors[i].transform.parent=root.transform;
            doors[i].SendMessage("Awake");
        }
        var watcher=root.AddComponent<ClarityDoors>();
        string events="";
        watcher.Advanced += n => events += n;
        doors[2].transform.position=Vector3.up*3;
        watcher.SendMessage("Start");
        void Check(int i,float height,int count) {
            doors[i].transform.position=Vector3.up*height;
            watcher.SendMessage("LateUpdate");
            if(watcher.Count!=count) throw new System.Exception("Door count failed");
        }
        Check(2,0,1); Check(2,3,1); Check(0,2,1); Check(0,3,2); Check(1,3,3);
        if(events!="123") throw new System.Exception(events);
        Debug.Log("Clarity: initial, close, reopen, partial and unordered PASS " + events);
    }

    [MenuItem("Yesterday/Lighting/Capture clarity levels")]
    static void Capture()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new System.InvalidOperationException("Open TestFinalScene in Edit Mode first.");
        var original = Object.FindObjectsOfType<WorldLens>(true).Single(f =>
            f.focusTarget && f.transform.IsChildOf(f.focusTarget));
        var layer = GameObject.Find("Layer3").transform;
        foreach (var door in layer.GetComponentsInChildren<DoorMover>(true))
            Debug.Log($"Clarity: {door.name} {door.transform.position:F3}");

        var randomState = Random.state;
        var oldDelta = Time.captureDeltaTime;
        var oldTarget = RenderTexture.active;
        var rig = new GameObject("Clarity inspection") { hideFlags = HideFlags.HideAndDontSave };
        var view = rig.AddComponent<Camera>();
        var target = new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var frame = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var hide = Object.FindObjectsOfType<Renderer>().Where(r => !r.forceRenderingOff &&
            (r is ParticleSystemRenderer || r is TrailRenderer || r.GetComponentInParent<GhostPlayback>() ||
             r.GetComponentInParent<Canvas>() || r.GetComponentInParent<PlayerController>() ||
             r.name.ToLowerInvariant().Contains("dust") || r.name.ToLowerInvariant().Contains("float"))).ToArray();
        try
        {
            Time.captureFramerate = Fps;
            Random.InitState(20261212);
            foreach (var r in hide) r.forceRenderingOff = true;
            view.CopyFrom(original.GetComponent<Camera>());
            view.enabled = false;
            view.cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
            view.targetTexture = target;
            view.aspect = 16f / 9f;
            rig.transform.SetPositionAndRotation(new Vector3(-7.1f,25.1f,-50.5f),Quaternion.Euler(12f,10f,0f));
            Debug.Log($"Clarity: position {rig.transform.position:F3}, forward {rig.transform.forward:F3}, FOV {view.fieldOfView}");
            var fx = rig.AddComponent<WorldLens>();
            EditorUtility.CopySerialized(original,fx);
            fx.focusTarget = rig.transform;
            fx.fixedPhase = 8f;
            Directory.CreateDirectory(Folder);
            var csv = new StringBuilder("level,seconds,fog,heightFog,saturation,vignette,grain,fringe,blur,sky");
            for (int level = 0; level < 4; ++level)
            {
                Random.InitState(20261212);
                fx.PreviewLevel(level);
                // Advance only the lens clock. Physics and all other world motion stay frozen in Edit Mode.
                for (int step = 0; step <= Fps * 2; ++step)
                {
                    if (step > 0) fx.StepClarity(1f / Fps);
                    if (step % 24 != 0) continue;
                    var v = fx.Current;
                    csv.AppendLine().Append(System.FormattableString.Invariant($"{level},{step/(float)Fps:F1},{v.fog:F6},{v.heightFog:F6},{v.saturation:F6},{v.vignette:F6},{v.grain:F6},{v.fringe:F6},{v.blur:F6},{v.sky:F6}"));
                }
                view.Render();
                RenderTexture.active = target;
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                frame.Apply();
                RenderTexture.active = oldTarget;
                File.WriteAllBytes($"{Folder}/L{level}.png",frame.EncodeToPNG());
            }
            File.WriteAllText(Folder + "/levels.csv",csv.ToString());
        }
        finally
        {
            foreach (var r in hide) if (r) r.forceRenderingOff = false;
            view.targetTexture = null;
            RenderTexture.active = oldTarget;
            Object.DestroyImmediate(rig);
            Object.DestroyImmediate(frame);
            target.Release();
            Object.DestroyImmediate(target);
            Time.captureDeltaTime = oldDelta;
            Random.state = randomState;
        }
    }
}
