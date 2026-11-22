// 编辑器入口：创建唯一的入口场景、配置图层与播放器参数，并打包 Windows 版本。
// 批处理命令：
//   Unity.exe -batchmode -quit -projectPath <项目> -executeMethod YesterdaysMe.Game.EditorTools.YmSetup.Setup
//   Unity.exe -batchmode -quit -projectPath <项目> -executeMethod YesterdaysMe.Game.EditorTools.YmSetup.BuildWindows

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YesterdaysMe.Game.EditorTools
{
    public static class YmSetup
    {
        public const string ScenePath = "Assets/YM/Scenes/PlayableDemo.unity";
        /// <summary>烘焙出来的关卡场景目录；构建时按这个目录扫描，不依赖 Build Settings 的保存状态。</summary>
        public const string LevelSceneDir = "Assets/YM/Scenes/Levels";
        public const string BuildDirectory = "Build";
        public const string BuildPath = "Build/YesterdaysMe.exe";

        [MenuItem("YesterdaysMe/Playable/Setup Project And Scene")]
        public static void Setup()
        {
            EnsureLayer(8, "Player");
            EnsureLayer(9, "Ghost");
            EnsureLayer(10, "Mechanism");
            EnsureLayer(11, "Cutaway");
            // 运行时用 Shader.Find("Standard") 建材质；若只靠运行时查找，构建会把 shader 剥离成品红。
            EnsureAlwaysIncludedShader("Standard");

            Directory.CreateDirectory("Assets/YM/Scenes");
            if (!File.Exists(ScenePath))
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject root = new GameObject("YesterdaysMe");
                root.AddComponent<GameApp>();
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "YesterdaysMe Team";
            PlayerSettings.productName = "YesterdaysMe";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            QualitySettings.vSyncCount = 1;

            AssetDatabase.SaveAssets();
            Debug.Log("YmSetup: scene and player settings ready.");
        }

        [MenuItem("YesterdaysMe/Playable/Build Windows Player")]
        public static void BuildWindows()
        {
            Setup();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Directory.CreateDirectory(BuildDirectory);

            // 必须把烘焙好的关卡场景一起打进包，否则 GameApp 找不到它们只能退回代码生成。
            // 这里直接扫描目录，不依赖 EditorBuildSettings 是否已经保存到磁盘（批处理烘焙时它可能还没落盘）。
            // 注意 BuildPlayerOptions.scenes 只认工程相对路径，绝对路径会被静默忽略。
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            List<string> scenes = new List<string> { ScenePath };
            foreach (string levelPath in Directory.GetFiles(LevelSceneDir, "*.unity", SearchOption.TopDirectoryOnly))
            {
                string absolute = Path.GetFullPath(levelPath);
                string relative = absolute.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase)
                    ? absolute.Substring(projectRoot.Length).TrimStart('\\', '/')
                    : levelPath;
                scenes.Add(relative.Replace('\\', '/'));
            }
            Debug.Log("YmSetup scenes: " + string.Join(", ", scenes.ToArray()));
            if (!scenes.Exists(s => s.Contains("/Levels/")))
                Debug.LogWarning("YmSetup: no baked level scenes found in " + LevelSceneDir +
                                 ". Run YesterdaysMe > Bake > 3 - Bake Everything first, " +
                                 "otherwise the player falls back to building levels at runtime.");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            DateTime started = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            TimeSpan took = DateTime.Now - started;
            BuildSummary summary = report.summary;

            string line = string.Format(
                "result={0}\noutput={1}\nsizeMB={2:0.0}\nerrors={3}\nwarnings={4}\nduration={5}",
                summary.result, summary.outputPath, summary.totalSize / (1024f * 1024f),
                summary.totalErrors, summary.totalWarnings, took);
            File.WriteAllText(Path.Combine(BuildDirectory, "build-report.txt"), line);
            Debug.Log("YmSetup: " + line);

            if (summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        private static void EnsureAlwaysIncludedShader(string shaderName)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets.Length == 0)
                return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
                return;
            SerializedObject graphics = new SerializedObject(assets[0]);
            SerializedProperty list = graphics.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return;
            }
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            graphics.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureLayer(int index, string name)
        {
            SerializedObject tagManager = new SerializedObject(
                AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset"));
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (index < layers.arraySize)
                layers.GetArrayElementAtIndex(index).stringValue = name;
            // 工程里曾把 9 和 11 都命名为 Ghost；同名图层会让 NameToLayer 结果不确定，这里顺手清掉重复项。
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (i != index && layers.GetArrayElementAtIndex(i).stringValue == name)
                    layers.GetArrayElementAtIndex(i).stringValue = string.Empty;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
