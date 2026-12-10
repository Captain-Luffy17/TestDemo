using System.Linq;
using UnityEditor;
using UnityEngine;
using YesterdaysMe;
public static class SignalInstall {
 public static void Run(){const string path="Assets/MistUI/Prefabs/YesterdayUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);try{var ui=root.GetComponent<MistInterface>(); var m=new Material(Shader.Find("Yesterday/WaveDistort"));AssetDatabase.CreateAsset(m,"Assets/MistUI/Signal/WaveDistort.mat");var fx=root.AddComponent<UIInterference>();var so=new SerializedObject(fx);so.FindProperty("compositeMaterial").objectReferenceValue=m;so.ApplyModifiedPropertiesWithoutUndo(); foreach(var tr in root.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=LayerMask.NameToLayer("UI");for(int i=0;i<8;i++){var page=ui.pages[i].AddComponent<UISignalPage>();page.dampOnPage=i==5;var names=i==0?new[]{"水塔 · Reservoir","近景 · 湿栏杆","远雾 · Far mist","近雾 · Near mist"}:i==7?new[]{"取水塔 · 返照","暮色"}:new string[0];page.backgroundArt=names.Select(n=>(RectTransform)page.transform.Find(n)).OrderBy(x=>x.GetSiblingIndex()).ToArray();}Object.DestroyImmediate(ui.pages[0].transform.Find("录像屏 · 扫描与颗粒").gameObject);PrefabUtility.SaveAsPrefabAsset(root,path,out var ok);if(!ok)throw new System.Exception();}finally{PrefabUtility.UnloadPrefabContents(root);}AssetDatabase.SaveAssets();Debug.Log("SIGNAL_INSTALLED");}
}
