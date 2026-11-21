// 临时脚本：把两个 FBX 按标准材质重新导入，并渲染正面、侧面、三分之四视图，
// 便于确认它们是人物、影子还是静态浮雕，以及贴图是否成功提取。
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace YesterdaysMe.Game.EditorTools
{
    public static class RenderFbxPreview
    {
        private const string OutputDir = "F:/Codex/Temp/ym-unity/model-previews";

        [MenuItem("YesterdaysMe/Render FBX Previews")]
        public static void Render()
        {
            Directory.CreateDirectory(OutputDir);
            string[] paths =
            {
                "Assets/YM/Characters/ModelA.fbx",
                "Assets/YM/Characters/ModelB.fbx"
            };

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject lightObject = new GameObject("Preview Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightObject.transform.rotation = Quaternion.Euler(32f, -28f, 0f);
            RenderSettings.ambientLight = new Color(0.38f, 0.41f, 0.46f);

            GameObject cameraObject = new GameObject("Preview Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 0.78f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.09f, 0.11f);
            cameraObject.transform.position = new Vector3(0f, 0.6f, -2.4f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.6f, 0f));

            RenderTexture target = new RenderTexture(800, 800, 24);
            camera.targetTexture = target;

            foreach (string path in paths)
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    importer.SaveAndReimport();
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                    continue;

                GameObject instance = (GameObject)Object.Instantiate(prefab);
                instance.name = Path.GetFileNameWithoutExtension(path) + " Preview";
                instance.transform.position = Vector3.zero;

                RenderAngle(instance, camera, target, 0f, Path.GetFileNameWithoutExtension(path) + "-front");
                RenderAngle(instance, camera, target, 90f, Path.GetFileNameWithoutExtension(path) + "-right");
                RenderAngle(instance, camera, target, 180f, Path.GetFileNameWithoutExtension(path) + "-back");
                RenderAngle(instance, camera, target, 35f, Path.GetFileNameWithoutExtension(path) + "-threequarter");

                Object.DestroyImmediate(instance);
            }

            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Debug.Log("FBX previews written to " + OutputDir);
        }

        private static void RenderAngle(GameObject instance, Camera camera, RenderTexture target, float yaw, string name)
        {
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            camera.Render();
            RenderTexture.active = target;
            Texture2D texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(OutputDir, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            RenderTexture.active = null;
            Debug.Log("wrote " + name);
        }
    }
}
