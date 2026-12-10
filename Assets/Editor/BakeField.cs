using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using YesterdaysMe;
public static class BakeField {
 const string P="Assets/MistUI/Prefabs/YesterdayUI.prefab", D="Assets/MistUI/FieldTape/", F="Assets/MistUI/TitleTape/";
 static Color Ink(float alpha){return new Color(157/255f,191/255f,180/255f,alpha);}
 static TMP_FontAsset Font(string name,string source,string chars){var old=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(D+name+".asset");if(old)return old;var f=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(F+source),64,7,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,false);if(!f.TryAddCharacters(chars,out var missing))throw new Exception(missing);f.atlasPopulationMode=AtlasPopulationMode.Static;f.name=name;f.material.name=name+" Material";f.atlasTexture.name=name+" Atlas";AssetDatabase.CreateAsset(f,D+name+".asset");AssetDatabase.AddObjectToAsset(f.material,f);AssetDatabase.AddObjectToAsset(f.atlasTexture,f);return f;}
 static RectTransform Node(string name,Transform parent){var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;r.SetParent(parent,false);r.gameObject.layer=parent.gameObject.layer;return r;}
 static void At(RectTransform r,Vector2 anchor,float x,float y,float w,float h){r.anchorMin=r.anchorMax=anchor;r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);r.localScale=Vector3.one;}
 static Vector2 z=Vector2.zero;
 static void Type(TMP_Text t,TMP_FontAsset f,string s,float size,float a){t.font=f;t.fontSharedMaterial=f.material;t.fontStyle=FontStyles.Normal;t.fontWeight=FontWeight.Regular;t.enableAutoSizing=false;t.fontSize=size;t.characterSpacing=0;t.wordSpacing=0;t.margin=Vector4.zero;t.color=Ink(a);t.enableVertexGradient=false;t.alignment=TextAlignmentOptions.MidlineLeft;t.enableWordWrapping=false;t.raycastTarget=false;t.text=s;}
 public static void Repair(){var root=PrefabUtility.LoadPrefabContents(P);try{foreach(var gauge in root.GetComponentsInChildren<FieldGauge>(true)){if(!gauge.GetComponent<CanvasRenderer>())gauge.gameObject.AddComponent<CanvasRenderer>();}PrefabUtility.SaveAsPrefabAsset(root,P,out bool ok);if(!ok)throw new Exception();}finally{PrefabUtility.UnloadPrefabContents(root);}}
 static TMP_FontAsset font;
 static TMP_Text Label(Transform parent,string name,string text,float size,float alpha,float x,float y,float width,float height){var r=Node(name,parent);At(r,z,x,y,width,height);var t=r.gameObject.AddComponent<TextMeshProUGUI>();Type(t,font,text,size,alpha);return t;}
 static RectTransform Group(Transform p,string name,float ax,float ay,float w,float h,Vector2 pivot){var r=Node(name,p);At(r,new Vector2(ax,ay),0,0,w,h);r.pivot=pivot;return r;}
 public static void Run(){var root=PrefabUtility.LoadPrefabContents(P);try{var u=root.GetComponent<MistInterface>();var page=u.pages[1];var p=page.transform;var fs=page.AddComponent<FieldTapePage>();u.fieldTape=fs;
 foreach(Transform child in p.Cast<Transform>().ToArray())if(child.gameObject!=u.reticle && child.gameObject!=u.endHint)UnityEngine.Object.DestroyImmediate(child.gameObject);
 var cn=Font("Field Han","NotoSansCJKsc-Regular.otf","观察返回暂停录制中播放升降平台正在移动已停止无法残影拾取便携灯反射镜接收器手电筒子拿起放置道具下安装操作按回车查看片尾结束游戏全景第一人称。，：·");cn.atlasPopulationMode=AtlasPopulationMode.Dynamic;EditorUtility.SetDirty(cn);
 font=Font("Field Mono","IBMPlexMono-Regular.ttf",new string(Enumerable.Range(32,95).Select(i=>(char)i).ToArray())+"·");font.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{cn};EditorUtility.SetDirty(font);
 var top=Group(p,"View · 视角",.03f,.97f,280,16,new Vector2(0,1));u.fieldView="FPV · TAB 观察 · ESC 暂停";u.mapView="MAP · TAB 返回 · ESC 暂停";u.view=Label(top,"视角与操作",u.fieldView,11,.45f,0,0,280,16);
 var rack=Group(p,"Shadow · 残影槽",.04f,.04f,122,65,z);Label(rack,"标题","SHADOW",11,.78f,0,49,47,16);u.timer=Label(rack,"所选槽与计时","01 / 0.0s",11,.78f,46,49,74,16);u.slots=new MistInterface.Slot[9];
 for(int i=0;i<9;i++){string n=(i+1).ToString("00");var slot=Node("Slot "+n,rack);At(slot,z,i*11,0,6,48);var bar=Node("竖条与光标",slot);At(bar,z,0,13,6,22);var g=bar.gameObject.AddComponent<FieldGauge>();g.color=Ink(1);g.raycastTarget=false;g.selected=i==0;u.slots[i]=new MistInterface.Slot{root=slot,gauge=g};var number=Label(slot,"编号",n,9,.78f,-4,0,14,12);number.alignment=TextAlignmentOptions.Center;}
 var hand=Group(p,"Hands · 手持",.96f,.04f,53,36,new Vector2(1,0));for(int i=0;i<2;i++){string n=i==0?"L":"R";var r=Node(n+" · 手框",hand);At(r,z,i*31,0,22,22);var g=r.gameObject.AddComponent<FieldGauge>();g.face=FieldGauge.Face.Hand;g.outlineAlpha=.60f;g.raycastTarget=false;g.color=Ink(1);if(i==1)fs.rightHand=g;var label=Label(hand,n,n,9,.78f,i*31,24,22,12);label.alignment=TextAlignmentOptions.Center;}
 var hint=Group(p,"Interaction · 交互提示",.5f,.38f,120,20,new Vector2(.5f,.5f));fs.interaction=Label(hint,"交互文字","",13,.9f,12,0,600,20);var cur=Node("方块光标",hint);At(cur,z,0,8,4,4);fs.hintCursor=cur.gameObject.AddComponent<Image>();fs.hintCursor.color=Ink(1);fs.hintCursor.raycastTarget=false;cur.gameObject.SetActive(false);
 var beacon=u.endHint.GetComponent<Text>();if(beacon){beacon.color=Ink(.78f);beacon.font=AssetDatabase.LoadAssetAtPath<Font>(F+"NotoSansCJKsc-Regular.otf");beacon.fontSize=13;}
 var ret=u.reticle.GetComponent<Graphic>();if(ret)ret.color=Ink(.55f);
 PrefabUtility.SaveAsPrefabAsset(root,P,out bool ok);if(!ok)throw new Exception("could not save");AssetDatabase.SaveAssets();}finally{PrefabUtility.UnloadPrefabContents(root);}}
}
