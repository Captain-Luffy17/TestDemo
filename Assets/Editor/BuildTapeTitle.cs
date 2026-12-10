using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;
using YesterdaysMe;
public static class BuildTapeTitle {
 const string Dir="Assets/MistUI/TitleTape/", P="Assets/MistUI/Prefabs/YesterdayUI.prefab";
 static TMP_FontAsset FontAsset(string file,string name,string chars){
 var font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Dir+file),64,7,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,false);
 if(!font.TryAddCharacters(chars,out var missing))throw new Exception("Missing "+missing);
 font.atlasPopulationMode=AtlasPopulationMode.Static; font.name=name; font.material.name=name+" Material";font.atlasTexture.name=name+" Atlas";
 var original=font.material;var m=new Material(Shader.Find("Yesterday/Tape type"));m.CopyPropertiesFromMaterial(original);m.name=name+" Material";font.material=m;
 AssetDatabase.CreateAsset(font,Dir+name+".asset");AssetDatabase.AddObjectToAsset(m,font);AssetDatabase.AddObjectToAsset(font.atlasTexture,font);EditorUtility.SetDirty(font);return font;
 }
 static void Place(RectTransform r,Vector2 anchor,Vector2 pivot,Vector2 size,Vector2 offset){r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.sizeDelta=size;r.anchoredPosition=offset;r.localScale=Vector3.one;}
 static RectTransform Node(string n,Transform parent){var r=(RectTransform)new GameObject(n,typeof(RectTransform)).transform;r.SetParent(parent,false);return r;}
 static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,.5f);r.offsetMin=r.offsetMax=Vector2.zero;}
 static void Type(TMP_Text t,TMP_FontAsset font,string str,float size,float tracking,float alpha,TextAlignmentOptions align){t.font=font;t.fontSharedMaterial=font.material;t.text=str;t.enableAutoSizing=false;t.fontSize=size;t.fontWeight=FontWeight.Regular;t.fontStyle=FontStyles.Normal;t.characterSpacing=100*tracking/size;t.alignment=align;t.enableWordWrapping=false;t.overflowMode=TextOverflowModes.Overflow;t.margin=Vector4.zero;t.color=new Color(157/255f,191/255f,180/255f,alpha);t.raycastTarget=false;}
 public static void Run(){ var az=new string(Enumerable.Range(32,95).Select(x=>(char)x).ToArray());var en=FontAsset("IBMPlexMono-Regular.ttf","Plex Mono Title",az);var cn=FontAsset("NotoSansCJKsc-Regular.otf","Noto Sans Title","昨日的我进入游戏操作设置退出");en.fallbackFontAssetTable=new List<TMP_FontAsset>{cn};EditorUtility.SetDirty(en);
 var film=new Material(Shader.Find("Yesterday/Tape screen"));AssetDatabase.CreateAsset(film,Dir+"Tape Screen.mat");AssetDatabase.SaveAssets();
 var root=PrefabUtility.LoadPrefabContents(P);try{var page=root.GetComponentInChildren<MistInterface>(true).pages[0].transform;var enTitle=page.Find("English title").GetComponent<TMP_Text>();var cnTitle=page.Find("Title · 主标题").GetComponent<TMP_Text>();var buttons=page.GetComponentsInChildren<Button>(true);UnityEngine.Object.DestroyImmediate(page.Find("Rule · 分隔线").gameObject);
 var fg=Node("标题前景",page);Stretch(fg);var group=fg.gameObject.AddComponent<CanvasGroup>();var heading=Node("标题组",fg);Place(heading,new Vector2(.09f,.58f),new Vector2(0,1),new Vector2(260,80),Vector2.zero);
 foreach(var txt in new[]{enTitle,cnTitle}){txt.transform.SetParent(heading,false);bool english=txt==enTitle;Place(txt.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(250,english?16:54),new Vector2(0,english?0:-19));Type(txt,english?en:cn,english?"YESTERDAY'S ME":"昨日的我",english?11:38,english?2:6,english?.55f:.90f,TextAlignmentOptions.TopLeft);}
 var menu=Node("右下菜单 · 悬停区",fg);Place(menu,new Vector2(.94f,.09f),new Vector2(1,0),new Vector2(180,104),Vector2.zero);var names=new[]{"Enter","Guide","Settings","Exit"};var texts=new[]{"[ ENTER ]  进入游戏","操作","设置","退出"};var extra=new CanvasGroup[3];
 for(int i=0;i<4;i++){var button=buttons.Single(b=>b.name.StartsWith(names[i]+" ·"));button.transform.SetParent(menu,false);Place((RectTransform)button.transform,Vector2.right,Vector2.right,new Vector2(180,26),new Vector2(0,i*26));button.transition=Selectable.Transition.None;button.targetGraphic=null;button.GetComponent<Image>().color=Color.clear;var old=button.GetComponentInChildren<Text>();var obj=old.gameObject;UnityEngine.Object.DestroyImmediate(old);var label=obj.AddComponent<TextMeshProUGUI>();Stretch(label.rectTransform);Type(label,i==0?en:cn,texts[i],15,0,.78f,TextAlignmentOptions.BottomRight);if(i>0){var g=button.gameObject.AddComponent<CanvasGroup>();g.alpha=0;g.interactable=g.blocksRaycasts=false;extra[i-1]=g;}}
 var screen=Node("录像屏 · 扫描与颗粒",page);Stretch(screen);var image=screen.gameObject.AddComponent<RawImage>();image.raycastTarget=false;image.material=film;var control=page.gameObject.AddComponent<TapeTitlePage>();control.titles=new[]{enTitle,cnTitle};control.foreground=group;control.menuArea=menu;control.extraRows=extra;PrefabUtility.SaveAsPrefabAsset(root,P,out var ok);if(!ok)throw new Exception("Prefab");}finally{PrefabUtility.UnloadPrefabContents(root);}AssetDatabase.SaveAssets();Debug.Log("TAPE_BUILD_OK");}
}


