// 把用户提供的两个静态 FBX 做成运行时 Resources 预制件：
// - PlayerAvatar：人物本体，2.5D 总览里显示；
// - GhostAvatar：同一造型的“昨天”，用青色半透明材质。
// 两个模型都没有骨骼，所以这里只做材质、比例、碰撞清理，动作由 AvatarActor 程序化驱动。
using System.IO;
using UnityEditor;
using UnityEngine;

namespace YesterdaysMe.Game.EditorTools
{
    public static class CreateAvatarAssets
    {
        [MenuItem("YesterdaysMe/Create Avatar Prefabs")]
        public static void Create()
        {
            Directory.CreateDirectory("Assets/YM/Resources");
            Directory.CreateDirectory("Assets/YM/Materials");

            Material player = CreateMaterial("Assets/YM/Materials/PlayerSculpt.mat",
                new Color(0.82f, 0.76f, 0.66f), false);
            Material ghost = CreateMaterial("Assets/YM/Materials/GhostSculpt.mat",
                new Color(0.22f, 0.90f, 0.90f, 0.52f), true);

            CreatePrefab("Assets/YM/Characters/ModelA.fbx", player, "Assets/YM/Resources/PlayerAvatar.prefab");
            CreatePrefab("Assets/YM/Characters/ModelB.fbx", ghost, "Assets/YM/Resources/GhostAvatar.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Avatar prefabs created.");
        }

        private static Material CreateMaterial(string path, Color color, bool transparent)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
                return null;
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Metallic", transparent ? 0.1f : 0.0f);
            material.SetFloat("_Glossiness", transparent ? 0.55f : 0.35f);
            if (transparent)
            {
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.renderQueue = 3000;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(0.10f, 0.55f, 0.50f));
            }
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void CreatePrefab(string sourcePath, Material material, string targetPath)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null)
            {
                Debug.LogError("Missing source model " + sourcePath);
                return;
            }

            GameObject instance = (GameObject)Object.Instantiate(source);
            instance.name = Path.GetFileNameWithoutExtension(targetPath);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;

            // 这两个 FBX 的网格包围盒只有约 0.01 米，原始预制件靠根缩放（约 100 倍）才成立。
            // 不要写死 1.45，否则模型会缩成 1.7 厘米；按目标身高 1.70 米反算缩放。
            Renderer sourceRenderer = instance.GetComponentInChildren<Renderer>(true);
            if (sourceRenderer != null)
            {
                float sourceHeight = Mathf.Max(0.0001f, sourceRenderer.bounds.size.y);
                float factor = 1.70f / sourceHeight;
                instance.transform.localScale = instance.transform.localScale * factor;
                Debug.Log("Avatar source height=" + sourceHeight + " scaleFactor=" + factor +
                          " finalScale=" + instance.transform.localScale);
            }
            else
            {
                instance.transform.localScale = Vector3.one * 145f;
            }

            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (material != null)
                    renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            AssetDatabase.DeleteAsset(targetPath);
            PrefabUtility.SaveAsPrefabAsset(instance, targetPath);
            Object.DestroyImmediate(instance);
            Debug.Log("Created " + targetPath);
        }
    }
}
