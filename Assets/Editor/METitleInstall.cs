using TMPro;
using UnityEditor;
using UnityEngine;
using YesterdaysMe;
public static class METitleInstall
{
    public static void Run()
    {
        const string path="Assets/MistUI/Prefabs/YesterdayUI.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var page=root.GetComponentInChildren<TapeTitlePage>(true);
            var hook=page.GetComponent<UISignalPage>();
            if(hook.staticReadout) Object.DestroyImmediate(hook.staticReadout.gameObject);
            var heading=(RectTransform)page.titles[0].transform.parent;
            heading.anchorMin=heading.anchorMax=page.menuArea.anchorMax;
            heading.pivot=new Vector2(1,0);
            heading.anchoredPosition=new Vector2(0,page.menuArea.rect.height+16);
            foreach(var title in page.titles){var r=title.rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new Vector2(0,r.anchoredPosition.y);title.alignment=TextAlignmentOptions.TopRight;}
            var left=(RectTransform)new GameObject("左侧字标 · ME",typeof(RectTransform)).transform;
            left.gameObject.layer=heading.gameObject.layer;
            left.SetParent(heading.parent,false);left.anchorMin=left.anchorMax=new Vector2(.135f,.49f);left.pivot=new Vector2(0,.5f);left.sizeDelta=new Vector2(210,150);left.anchoredPosition=Vector2.zero;
            var monogram=Object.Instantiate(page.titles[0],left,false);
            monogram.name="ME";monogram.text="ME";monogram.fontSize=118;monogram.characterSpacing=1;monogram.color=page.titles[1].color;monogram.alignment=TextAlignmentOptions.MidlineLeft;
            var rect=monogram.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            page.monogramAsh=Object.Instantiate(page.ash,left,false);page.monogramAsh.name="ME · 碎灰";
            page.titles=new[]{page.titles[0],page.titles[1],monogram};
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AshProof.Run();
    }
}
