using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;
using YesterdaysMe;
public static class AshInstall {
 const string D="Assets/MistUI/TitleTape/", P="Assets/MistUI/Prefabs/YesterdayUI.prefab";
 public static void Run(){
 var importer=(TextureImporter)AssetImporter.GetAtPath(D+"TitleNoise512.png");importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
 var root=PrefabUtility.LoadPrefabContents(P);try{
 var page=root.GetComponentInChildren<TapeTitlePage>(true);var heading=(RectTransform)page.titles[0].transform.parent;heading.anchorMin=heading.anchorMax=new Vector2(.58f,.56f);heading.anchoredPosition=Vector2.zero;
 foreach(var text in page.titles){var path=D+text.font.name+" Ash.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(text.font.material);mat.shader=Shader.Find("Yesterday/Title ash type");mat.SetTexture("_TapeNoise",AssetDatabase.LoadAssetAtPath<Texture2D>(D+"TitleNoise512.png"));AssetDatabase.CreateAsset(mat,path);}text.fontSharedMaterial=mat;}
 if(!page.ash){var node=new GameObject("Title ash · 4px",typeof(RectTransform));var rect=(RectTransform)node.transform;rect.SetParent(heading,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=heading.pivot;rect.offsetMin=rect.offsetMax=Vector2.zero;page.ash=node.AddComponent<TitleAshGraphic>();page.ash.raycastTarget=false;}
 var hook=page.GetComponent<UISignalPage>();if(!hook.staticReadout){var obj=new GameObject("CAM-01 · Static readout",typeof(RectTransform));var r=(RectTransform)obj.transform;r.SetParent(page.transform,false);r.anchorMin=r.anchorMax=new Vector2(.04f,.06f);r.pivot=Vector2.zero;r.sizeDelta=new Vector2(200,16);r.anchoredPosition=Vector2.zero;var text=obj.AddComponent<Text>();text.font=AssetDatabase.LoadAssetAtPath<Font>(D+"IBMPlexMono-Regular.ttf");text.fontSize=9;text.alignment=TextAnchor.LowerLeft;text.raycastTarget=false;text.color=new Color(157/255f,191/255f,180/255f,.35f);text.text="CAM-01 · 04:17 · TAPE 03";hook.staticReadout=r;}
 if(!page.ash.GetComponent<CanvasRenderer>()) page.ash.gameObject.AddComponent<CanvasRenderer>(); page.ash.gameObject.layer=page.gameObject.layer; hook.staticReadout.gameObject.layer=page.gameObject.layer; PrefabUtility.SaveAsPrefabAsset(root,P);AssetDatabase.SaveAssets();}finally{PrefabUtility.UnloadPrefabContents(root);} AshProof.Run();}
}
