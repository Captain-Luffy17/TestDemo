using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using TMPro;
using TMPro.EditorUtilities;
using UnityEditor;
using UnityEditor.TextCore.LowLevel;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;
using YesterdaysMe;
public static class MistFontJob {
 const string P="Assets/MistUI/Prefabs/YesterdayUI.prefab";
 const BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static string Dist(string s)=>new string(s.Where(c=>!char.IsControl(c)).Distinct().ToArray());
 static void Need(bool ok,string s){if(!ok)throw new Exception(s);}
 static TMP_FontAsset Make(string name,string ext,string first,string all){
 var path="Assets/Fonts/"+name+" SDF.asset";
 var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if(existing && all.All(c=>existing.HasCharacter(c)))return existing;
 if(existing)AssetDatabase.DeleteAsset(path);
 var src=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/"+name+ext);
 var seed=TMP_FontAsset.CreateFontAsset(src,64,5,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,false);
 Need(seed.TryAddCharacters(first,out var missing),"first page: "+missing);
 var win=ScriptableObject.CreateInstance<TMPro_FontAssetCreatorWindow>();var type=win.GetType();
 Action<string,object> set=(k,v)=>type.GetField(k,F).SetValue(win,v);
 set("m_SourceFontFile",src);set("m_PointSize",64);set("m_PointSizeSamplingMode",1);set("m_Padding",5);set("m_AtlasWidth",1024);set("m_AtlasHeight",1024);set("m_GlyphRenderMode",GlyphRenderMode.SDFAA);set("m_CharacterSetSelectionMode",7);set("m_CharacterSequence",all);set("m_IncludeFontFeatures",false);
 set("m_FaceInfo",seed.faceInfo);set("m_FontGlyphTable",seed.glyphTable);set("m_FontCharacterTable",seed.characterTable);set("m_FontAtlasTexture",seed.atlasTexture);
 set("m_FreeGlyphRects",typeof(TMP_FontAsset).GetProperty("freeGlyphRects",F).GetValue(seed));set("m_UsedGlyphRects",typeof(TMP_FontAsset).GetProperty("usedGlyphRects",F).GetValue(seed));
 type.GetMethod("Save_SDF_FontAsset",F).Invoke(win,new object[]{Application.dataPath+path.Substring(6)});
 var target=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
 if(all.Any(c=>!target.HasCharacter(c))){target.atlasPopulationMode=AtlasPopulationMode.Dynamic;target.isMultiAtlasTexturesEnabled=true;var reader=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEditor.TextCore.LowLevel.FontEngineEditorUtilities")).First(t=>t!=null);reader.GetMethod("SetAtlasTextureIsReadable",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{target.atlasTexture,true});Need(target.TryAddCharacters(all,out missing),"missing: "+missing);}
 target.atlasPopulationMode=AtlasPopulationMode.Static; foreach(var tex in target.atlasTextures.Where(t=>t)){ EditorUtility.SetDirty(tex); } EditorUtility.SetDirty(target); AssetDatabase.SaveAssets(); Debug.Log("MIST_FONT "+name+" atlas="+target.atlasTextureCount+" glyphs="+target.characterTable.Count);return target;
 }
 public static void Run(){var chars=Dist(File.ReadAllText("charset.txt"));var ascii=new string(Enumerable.Range(32,95).Select(x=>(char)x).ToArray());var core=Dist(ascii+"昨日的我暂停继续游戏操作手册声音与动态离开第一人称全景观察残影正在录制回放余随身记录空槽存播");
 var cn=Make("NotoSansSC-Light",".otf",core,Dist(core+chars));var en=Make("BarlowCondensed-Light",".ttf",ascii,ascii);en.fallbackFontAssetTable=new List<TMP_FontAsset>{cn};EditorUtility.SetDirty(en);
 var settings=new SerializedObject(TMP_Settings.instance);settings.FindProperty("m_defaultFontAsset").objectReferenceValue=cn;settings.FindProperty("m_defaultSpriteAsset").objectReferenceValue=null;settings.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
 var root=PrefabUtility.LoadPrefabContents(P); try {var ui=root.GetComponentInChildren<MistInterface>(true);var nodes=root.GetComponentsInChildren<Transform>(true).Length;
 if(ui.GetComponentsInChildren<TextMeshProUGUI>(true).Length==0){var targets=new List<Text>();var t0=ui.pages[0].GetComponentsInChildren<Text>(true);targets.Add(t0.Single(x=>x.name=="English title"));targets.Add(t0.Single(x=>x.name.StartsWith("Title ·")));var ps=ui.pages[2].GetComponentsInChildren<Text>(true);targets.Add(ps.Single(x=>x.name=="Heading"));foreach(var b in new[]{"Resume","Guide","Settings","Quit"})targets.Add(ps.Single(x=>x.transform.parent.name==b && x.name.StartsWith("Label")));var hud=ui.pages[1].GetComponentsInChildren<Text>(true);targets.Add(hud.Single(x=>x.name=="视角"));targets.Add(hud.Single(x=>x.name.StartsWith("Recording")));targets.Add(hud.Single(x=>x.name=="Inventory binding"));
 var aligns=new[]{TextAlignmentOptions.TopLeft,TextAlignmentOptions.Top,TextAlignmentOptions.TopRight,TextAlignmentOptions.MidlineLeft,TextAlignmentOptions.Midline,TextAlignmentOptions.MidlineRight,TextAlignmentOptions.BottomLeft,TextAlignmentOptions.Bottom,TextAlignmentOptions.BottomRight};
 for(int i=0;i<targets.Count;i++){var old=targets[i];var go=old.gameObject;var s=i==0?"YESTERDAY'S ME":i==1?"昨日的我":old.text;var align=aligns[(int)old.alignment];var hit=old.raycastTarget;var mask=old.maskable;UnityEngine.Object.DestroyImmediate(old);var t=go.AddComponent<TextMeshProUGUI>();t.font=i==0?en:cn;t.fontStyle=FontStyles.UpperCase;t.fontWeight=FontWeight.Light;t.fontSize=i<3?34:i==7||i==9?10:13;t.characterSpacing=12;t.enableWordWrapping=false;t.overflowMode=TextOverflowModes.Overflow;t.alignment=align;t.raycastTarget=hit;t.maskable=mask;t.text=s;t.color=UITheme.Fg;if(i==7)ui.view=t;if(i==8)ui.timer=t;}
 }
 ui.EnsureThemeStyles();Need(nodes==root.GetComponentsInChildren<Transform>(true).Length,"node count changed");Need(ui.GetComponentsInChildren<Text>(true).Length==53 && ui.view && ui.timer && ui.title,"bindings"); PrefabUtility.SaveAsPrefabAsset(root,P,out var ok);Need(ok,"prefab save");}finally{PrefabUtility.UnloadPrefabContents(root);}AssetDatabase.SaveAssets(); Debug.Log("MIST_GENERATION_COMPLETE");}
}

