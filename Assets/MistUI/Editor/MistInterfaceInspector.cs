using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdaysMe;

[CustomEditor(typeof(MistInterface))]
public class MistInterfaceInspector : Editor
{
    const string ScenePath = "Assets/TestFinalScene.unity";
    static readonly string[] Labels = { "标题", "关卡 HUD", "暂停", "随身记录", "操作手册", "设置", "退出确认", "片尾" };

    [MenuItem("Yesterday UI/打开可编辑界面")]
    public static void OpenInterface()
    {
        var ui = Object.FindObjectOfType<MistInterface>(true);
        if (!ui)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            ui = Object.FindObjectOfType<MistInterface>(true);
        }
        if (!ui) return;
        Selection.activeGameObject = ui.gameObject;
        EditorGUIUtility.PingObject(ui.gameObject);
        // Game view previews the screen-space Canvas at its real game resolution in edit mode.
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    public override void OnInspectorGUI()
    {
        var ui = (MistInterface)target;
        EditorGUILayout.LabelField("编辑模式 · 页面预览", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(Application.isPlaying || EditorUtility.IsPersistent(ui)))
        {
            for (int i = 0; i < Labels.Length; i += 2)
            {
                EditorGUILayout.BeginHorizontal();
                for (int j = i; j < i+2; j++)
                    if (GUILayout.Button(Labels[j])) Preview(ui,j);
                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.HelpBox("选择页面后，在 Hierarchy 展开对应子物体修改。运行游戏始终从标题进入。", MessageType.Info);
        DrawDefaultInspector();
    }
    static void Preview(MistInterface ui,int page)
    {
        Undo.SetCurrentGroupName("预览 UI 页面");
        for (int i = 0; i < ui.pages.Length; i++)
        {
            GameObject panel = ui.pages[i];
            if (panel.activeSelf == (i == page)) continue;
            Undo.RecordObject(panel,"预览 UI 页面");
            panel.SetActive(i == page);
            PrefabUtility.RecordPrefabInstancePropertyModifications(panel);
        }
        SceneView.RepaintAll();
        EditorApplication.QueuePlayerLoopUpdate();
    }
}
