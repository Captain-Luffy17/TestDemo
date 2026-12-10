using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using YesterdaysMe;
public static class BakePauseTape {
 const string P="Assets/MistUI/Prefabs/YesterdayUI.prefab", D="Assets/MistUI/PauseTape/", F="Assets/MistUI/TitleTape/";
 static Color Ink(float alpha){return new Color(157/255f,191/255f,180/255f,alpha);}
 static TMP_FontAsset Font(string name,string source,string chars){var old=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(D+name+".asset");if(old)return old;var f=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(F+source),64,7,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,false);if(!f.TryAddCharacters(chars,out var missing))throw new Exception(missing);f.atlasPopulationMode=AtlasPopulationMode.Static;f.name=name;f.material.name=name+" Material";f.atlasTexture.name=name+" Atlas";AssetDatabase.CreateAsset(f,D+name+".asset");AssetDatabase.AddObjectToAsset(f.material,f);AssetDatabase.AddObjectToAsset(f.atlasTexture,f);return f;}
 static RectTransform Node(string name,Transform parent){var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);r.gameObject.layer=parent.gameObject.layer;return r;}
 static void At(RectTransform r,Vector2 anchor,float x,float y,float w,float h){r.anchorMin=r.anchorMax=anchor;r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
 static Vector2 z=Vector2.zero;
 static void Type(TMP_Text t,TMP_FontAsset f,string s,float size,float a){t.font=f;t.fontSharedMaterial=f.material;t.fontStyle=FontStyles.Normal;t.fontWeight=FontWeight.Regular;t.enableAutoSizing=false;t.fontSize=size;t.characterSpacing=0;t.wordSpacing=0;t.margin=Vector4.zero;t.color=Ink(a);t.enableVertexGradient=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.enableWordWrapping=false;t.raycastTarget=false;t.text=s;}
 public static void Run(){var root=PrefabUtility.LoadPrefabContents(P);try{var u=root.GetComponent<MistInterface>();var page=u.pages[(int)MistPage.Pause];var p=page.transform;var panel=p.Find("Panel · 纸面");if(!panel)throw new Exception("expected original pause hierarchy");var en=Font("Pause Mono","IBMPlexMono-Regular.ttf",new string(Enumerable.Range(32,95).Select(i=>(char)i).ToArray())+"·");var cn=Font("Pause Han","NotoSansCJKsc-Regular.otf","暂停继续游戏操作手册声音与动态离开");en.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{cn};EditorUtility.SetDirty(en);
 var stack=Node("左下 · 菜单",p);At(stack,new Vector2(.05f,.08f),0,0,260,205);var group=page.AddComponent<CanvasGroup>();var script=page.AddComponent<TapePausePage>();script.stack=stack;
 var names=new[]{"Resume","Guide","Settings","Quit"};for(int i=0;i<4;i++){var b=panel.Find(names[i]).GetComponent<Button>();var r=(RectTransform)b.transform;r.SetParent(stack,false);At(r,z,i%2==1?6:0,(3-i)*34,152,26);b.transition=Selectable.Transition.None;var surface=b.GetComponent<Image>();surface.color=Color.clear;surface.raycastTarget=true;b.targetGraphic=surface;var label=b.GetComponentInChildren<TMP_Text>();Type(label,cn,label.text,15,.78f);At(label.rectTransform,z,0,0,143,26);var cur=Node("光标 · 4px",r);At(cur,z,label.GetPreferredValues(label.text).x+8,11,4,4);var im=cur.gameObject.AddComponent<Image>();im.color=Ink(1);im.raycastTarget=false;cur.gameObject.SetActive(false);var opt=b.gameObject.AddComponent<TapePauseOption>();opt.label=label;opt.cursor=cur.gameObject;}
 var heading=panel.Find("Heading").GetComponent<TMP_Text>();heading.transform.SetParent(stack,false);Type(heading,en,"PAUSED / 暂停",22,.78f);At(heading.rectTransform,z,0,156,240,29);
 var clock=Node("时间码",stack);At(clock,z,0,190,112,16);script.timecode=clock.gameObject.AddComponent<TextMeshProUGUI>();Type(script.timecode,en,script.startTimecode,11,.78f);var dot=Node("REC · 6px",stack);At(dot,z,script.timecode.GetPreferredValues(script.startTimecode).x+8,195,6,6);script.recordDot=dot.gameObject.AddComponent<TapeRecordDot>();script.recordDot.raycastTarget=false;script.recordDot.color=Ink(.78f);
 var status=Node("后台状态",p);At(status,new Vector2(.05f,.95f),0,-16,260,16);script.statusLine=status;script.status=status.gameObject.AddComponent<TextMeshProUGUI>();Type(script.status,en,"REC 00:03 · SLOT 04",11,.5f);
 UnityEngine.Object.DestroyImmediate(panel.gameObject);UnityEngine.Object.DestroyImmediate(p.Find("Glass · 暗面").gameObject);PrefabUtility.SaveAsPrefabAsset(root,P,out bool ok);if(!ok)throw new Exception("save failed");AssetDatabase.SaveAssets();}finally{PrefabUtility.UnloadPrefabContents(root);} }
}

