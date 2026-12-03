using UnityEditor;
using UnityEditor.SceneManagement;
public static class FinalRouteEntry {
 public static void Run(){EditorSceneManager.OpenScene("Assets/TestFinalScene.unity");EditorApplication.EnterPlaymode();}
}
