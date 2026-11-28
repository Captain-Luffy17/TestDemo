// 关卡烘焙：把 LevelDef.Build 里用代码描述的几何，一次性落成真正的 Unity 场景资源。
//
// 为什么要烘焙：
// - 组里其他人打开工程要看得到关卡。运行时生成的话，场景视图里是空的，只能读代码才知道房间长什么样。
// - 摆位、尺寸、灯光这类调整应该在场景里直接拖，而不是改 C# 再跑一次。
// - 省掉每次进关创建几百个物体的启动开销。
//
// 烘焙之后场景就是唯一事实来源；代码里的 Build 只作为“重新生成”的初始模板。
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YesterdaysMe.Game;

namespace YesterdaysMe.Game.EditorTools
{
    public static class YmBakeLevels
    {
        public const string PaletteDir = "Assets/YM/Resources/Palette";
        public const string LevelDir = "Assets/YM/Scenes/Levels";

        [MenuItem("YesterdaysMe/Bake/1 - Generate Palette Materials")]
        public static void GeneratePaletteMaterials()
        {
            Directory.CreateDirectory(PaletteDir);

            // preferAssets=false：强制现建材质，这样才能把它们存成资源本身。
            Palette palette = new Palette(false);
            int saved = 0;
            foreach (KeyValuePair<string, Material> entry in palette.Generated)
            {
                if (entry.Value == null)
                    continue;

                string path = PaletteDir + "/" + entry.Key + ".mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                {
                    // 保留 .meta（GUID 不变），只覆盖内容，已引用它的场景不会断开。
                    EditorUtility.CopySerialized(entry.Value, existing);
                }
                else
                {
                    AssetDatabase.CreateAsset(entry.Value, path);
                }
                saved++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("YM palette materials saved: " + saved + " -> " + PaletteDir);
        }

        [MenuItem("YesterdaysMe/Bake/2 - Bake All Levels")]
        public static void BakeAllLevels()
        {
            Directory.CreateDirectory(LevelDir);

            string previousScene = EditorSceneManager.GetActiveScene().path;
            List<string> bakedPaths = new List<string>();

            foreach (LevelDef level in LevelCatalog.All)
            {
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // 只放房间本身；玩家、HUD、相机仍由 PlayableDemo 里的 GameApp 负责，避免两关各存一份。
                GameObject root = new GameObject("Level " + level.Id);
                RoomRuntime room = root.AddComponent<RoomRuntime>();
                room.Anchor = level.Anchor;
                room.AnchorYaw = level.AnchorYaw;
                room.OverviewBounds = level.OverviewBounds;
                room.InteractionArtBaked = true;

                RoomBuilder builder = new RoomBuilder(room, new Palette());
                level.Build(builder);

                string path = LevelDir + "/" + level.Id + ".unity";
                EditorSceneManager.SaveScene(scene, path);
                bakedPaths.Add(path);
                Debug.Log("YM baked " + level.Id + " -> " + path +
                          " objects=" + room.transform.childCount);
            }

            RegisterInBuildSettings(bakedPaths);

            // 烘焙完回到入口场景，避免编辑器停在一间空房间里。
            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>把烘焙场景加进 Build Settings：GameApp 用 Application.CanStreamedLevelBeLoaded 判断能否按名装载。</summary>
        private static void RegisterInBuildSettings(List<string> levelPaths)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);

            // 入口场景必须排第一，否则打包出来的 exe 直接进关卡、没有 GameApp。
            if (scenes.Count == 0 || scenes[0].path != YmSetup.ScenePath)
            {
                scenes.RemoveAll(s => s.path == YmSetup.ScenePath);
                scenes.Insert(0, new EditorBuildSettingsScene(YmSetup.ScenePath, true));
            }

            foreach (string path in levelPaths)
            {
                if (scenes.Exists(s => s.path == path))
                    continue;
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("YM build settings now has " + scenes.Count + " scenes");
        }

        [MenuItem("YesterdaysMe/Bake/3 - Bake Everything (Materials + Levels)")]
        public static void BakeEverything()
        {
            GeneratePaletteMaterials();
            BakeAllLevels();
        }

        /// <summary>校验烘焙结果：场景里每个 MonoBehaviour 的脚本是否解析成功、房间容器能否被找到。</summary>
        [MenuItem("YesterdaysMe/Bake/Validate Baked Levels")]
        public static void ValidateLevels()
        {
            string previousScene = EditorSceneManager.GetActiveScene().path;

            foreach (LevelDef level in LevelCatalog.All)
            {
                string path = LevelDir + "/" + level.Id + ".unity";
                if (!File.Exists(path))
                {
                    Debug.LogError("YM validate: missing " + path);
                    continue;
                }

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                int total = 0, broken = 0;
                RoomRuntime room = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (room == null)
                        room = root.GetComponentInChildren<RoomRuntime>(true);

                    foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    {
                        GameObject go = child.gameObject;
                        Component[] components = go.GetComponents<Component>();
                        for (int i = 0; i < components.Length; i++)
                        {
                            if (!(components[i] is MonoBehaviour))
                                continue;
                            total++;
                            if (components[i] == null)
                            {
                                broken++;
                                Debug.LogWarning("YM validate: missing script on '" + go.name + "' (slot " + i + ")");
                            }
                        }
                    }
                }

                Debug.Log("YM validate " + level.Id + ": behaviours=" + total + " broken=" + broken +
                          " room=" + (room != null ? room.name : "NULL") +
                          " plates=" + (room != null ? room.GetComponentsInChildren<EchoPlate>(true).Length : -1) +
                          " mechanisms=" + (room != null ? room.GetComponentsInChildren<Mechanism>(true).Length : -1));

                EditorSceneManager.CloseScene(scene, true);
            }

            if (!string.IsNullOrEmpty(previousScene) && File.Exists(previousScene))
                EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
        }
    }
}
