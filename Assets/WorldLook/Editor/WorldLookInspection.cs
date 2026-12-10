using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using YesterdaysMe.Art;
using Object = UnityEngine.Object;

// Captures the open level with the same world lens used in play. No scene edits are saved.
public static class WorldLookInspection
{
    [MenuItem("Yesterday/Lighting/Export dawn, noon and dusk")]
    public static void Export()
    {
        var folder = EditorUtility.OpenFolderPanel("World lighting proofs", "", "");
        if (!string.IsNullOrEmpty(folder)) Capture(folder);
    }

    public static void BatchCapture() => Capture(System.Environment.GetEnvironmentVariable("SOLITUDE_OUT"));

    static void Capture(string folder)
    {
        if (SceneManager.GetActiveScene().path != "Assets/TestFinalScene.unity")
            throw new System.InvalidOperationException("Open Assets/TestFinalScene.unity first.");
        var original = Object.FindObjectOfType<WorldLens>(true);
        var rig = new GameObject("Lighting review camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = rig.AddComponent<Camera>();
        var oldTarget = RenderTexture.active;
        var oldFog = RenderSettings.fogDensity;
        var rt = new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var frame = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        try
        {
            camera.enabled = false;
            camera.allowHDR = true;
            camera.fieldOfView = 46;
            camera.nearClipPlane = .12f;
            camera.farClipPlane = 250;
            camera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            camera.targetTexture = rt;
            rig.transform.position = new Vector3(-5.8f,6.7f,-10.1f);
            var subject = new Vector3(-9.7f,6.1f,-12.4f);
            rig.transform.LookAt(subject);
            var fx = rig.AddComponent<WorldLens>();
            EditorUtility.CopySerialized(original,fx);
            fx.focusTarget = null;
            fx.firstPersonFocus = Vector3.Distance(rig.transform.position,subject);
            fx.fixedPhase = 8;
            Directory.CreateDirectory(folder);
            void Shoot(string name,float density,float temperature)
            {
                RenderSettings.fogDensity = density;
                fx.temperature = temperature;
                camera.Render();
                RenderTexture.active = rt;
                frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                frame.Apply();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),frame.EncodeToPNG());
            }
            Shoot("dawn",.014f,-.6f);
            Shoot("noon",.012f,0);
            Shoot("dusk",.013f,.68f);
        }
        finally
        {
            RenderSettings.fogDensity = oldFog;
            camera.targetTexture = null;
            RenderTexture.active = oldTarget;
            Object.DestroyImmediate(rig);
            Object.DestroyImmediate(frame);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
