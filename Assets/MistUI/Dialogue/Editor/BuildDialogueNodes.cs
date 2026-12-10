using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YesterdaysMe;

public static class BuildDialogueNodes
{
    const string Path="Assets/MistUI/Prefabs/YesterdayUI.prefab";
    static Color green=new Color32(157,191,180,255);
    static Font zh,mono;
    static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos,Vector2 size) {
        var o=new GameObject(name,typeof(RectTransform));o.layer=parent.gameObject.layer;o.transform.SetParent(parent,false);var r=(RectTransform)o.transform;
        r.anchorMin=min;r.anchorMax=max;r.pivot=pivot;r.sizeDelta=size;r.anchoredPosition=pos;return r;
    }
    static Text Label(RectTransform r,string value,int size,Font font,TextAnchor align) {
        var t=r.gameObject.AddComponent<Text>();t.text=value;t.font=font;t.fontSize=size;t.alignment=align;t.color=green;t.raycastTarget=false;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
    }
    static void Line(RectTransform root,string name,Vector2 min,Vector2 max,Vector2 s){var r=Rect(root,name,min,max,new Vector2(.5f,.5f),Vector2.zero,s);var i=r.gameObject.AddComponent<Image>();i.color=new Color(green.r,green.g,green.b,.45f);i.raycastTarget=false;}
    static void BindTutorial(DialogueDirector director)
    {
        director.recordHint.anchorMin = director.recordHint.anchorMax = new Vector2(.5f, .54f);
        director.tutorialKey = director.recordHint.GetComponent<Text>();
        director.tutorialCaption = director.recordHint.Find("Caption").GetComponent<Text>();
        director.tutorialCaption.font = director.body.font;
        director.tutorialKey.color = new Color32(247, 210, 137, 255);
        director.tutorialCaption.color = new Color32(255, 229, 179, 255);
        director.tutorialKey.fontSize = 18;
        director.tutorialCaption.fontSize = 13;
        director.progress.GetComponent<Image>().color = director.tutorialKey.color;
        director.tutorialCaption.text = "按 R 开始录制";
        director.tutorialCaption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 290);
    }

    public static void RefreshTutorialStyle()
    {
        var root = PrefabUtility.LoadPrefabContents(Path);
        try
        {
            BindTutorial(root.GetComponent<DialogueDirector>());
            PrefabUtility.SaveAsPrefabAsset(root, Path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    public static void Bake(){
        var root=PrefabUtility.LoadPrefabContents(Path);
        try {
            var existing = root.GetComponent<DialogueDirector>();
            if (existing)
            {
                if (!existing.tutorialCaption || !existing.tutorialKey)
                {
                    BindTutorial(existing);
                    PrefabUtility.SaveAsPrefabAsset(root, Path);
                }
                return;
            }
            var ui=root.GetComponent<MistInterface>();var d=root.AddComponent<DialogueDirector>();
            zh=AssetDatabase.LoadAssetAtPath<Font>("Assets/MistUI/TitleTape/NotoSansCJKsc-Regular.otf");mono=AssetDatabase.LoadAssetAtPath<Font>("Assets/MistUI/TitleTape/IBMPlexMono-Regular.ttf");
            var r=Rect(ui.pages[1].transform,"Dialogue · 独白",new Vector2(.21f,.1f),new Vector2(.79f,.1f),new Vector2(0,0),Vector2.zero,new Vector2(0,96));
            d.subtitles=r.gameObject.AddComponent<CanvasGroup>();d.subtitles.blocksRaycasts=false;d.subtitles.interactable=false;
            var l=Vector2.zero;var right=new Vector2(1,0);
            d.speaker=Label(Rect(r,"Speaker",l,right,l,new Vector2(0,73),new Vector2(0,20)),"ME",9,mono,TextAnchor.MiddleLeft);
            d.body=Label(Rect(r,"Line",l,right,l,new Vector2(0,18),new Vector2(0,56)),"我在哪……为什么会在这里？",15,zh,TextAnchor.UpperLeft);d.body.color=new Color32(201,214,210,255);d.body.lineSpacing=1.9f;
            d.advance=Label(Rect(r,"Advance",right,right,right,Vector2.zero,new Vector2(110,20)),"▸ SPACE",11,zh,TextAnchor.MiddleRight);
            d.strips=new[]{d.speaker,d.body,d.advance}.Select(t=>t.gameObject.AddComponent<DialogueStrips>()).ToArray();d.strips[0].letterSpacing=2;
            var mid=new Vector2(.5f,.36f);var center=Vector2.one*.5f;
            d.recordHint=Rect(ui.pages[1].transform,"Record tutorial · R",mid,mid,center,Vector2.zero,new Vector2(22,22));
            Label(d.recordHint,"R",15,mono,TextAnchor.MiddleCenter);
            Line(d.recordHint,"Top",Vector2.up,Vector2.one,new Vector2(0,1));Line(d.recordHint,"Bottom",l,right,new Vector2(0,1));Line(d.recordHint,"Left",l,Vector2.up,new Vector2(1,0));Line(d.recordHint,"Right",right,Vector2.one,new Vector2(1,0));
            d.progress=Rect(d.recordHint,"3s · 上沿进度",Vector2.up,Vector2.up,Vector2.up,Vector2.zero,new Vector2(0,1));var ink=d.progress.gameObject.AddComponent<Image>();ink.color=green;ink.raycastTarget=false;
            Label(Rect(d.recordHint,"Caption",center,center,center,new Vector2(0,-23),new Vector2(140,20)),"按 R 开始录制",9,zh,TextAnchor.MiddleCenter);
            BindTutorial(d);
            var motion=ui.pages[5].GetComponentsInChildren<Button>(true).Single(b=>b.name=="Motion");
            var b=Rect(motion.transform.parent,"Language · 对白语言",center,center,center,new Vector2(0,-94),new Vector2(265,38));d.languageLabel=Label(b,"对白语言  /  中文",15,zh,TextAnchor.MiddleCenter);d.languageLabel.raycastTarget=true;d.languageButton=b.gameObject.AddComponent<Button>();d.languageButton.targetGraphic=d.languageLabel;
            foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))if(text.text.Contains("I / ESC"))text.text=text.text.Replace("I / ESC","B / ESC");
            foreach(var text in root.GetComponentsInChildren<Text>(true))if(text.text.Contains("I   查看随身记录"))text.text=text.text.Replace("I   查看随身记录","B   打开背包");
            PrefabUtility.SaveAsPrefabAsset(root,Path);
        } finally {PrefabUtility.UnloadPrefabContents(root);} AssetDatabase.SaveAssets();
    }
}
