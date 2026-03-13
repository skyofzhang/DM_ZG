using UnityEngine;
using UnityEditor;

public class FixTitleBgOrder
{
    public static void Execute()
    {
        var panel = FindPanel();
        if (panel == null) return;

        var titleT   = panel.transform.Find("Title");
        var titleBgT = panel.transform.Find("Title/TitleBg");

        if (titleT == null)   { Debug.LogError("[Fix] Title not found"); return; }
        if (titleBgT == null) { Debug.LogError("[Fix] TitleBg not found"); return; }

        // 把 TitleBg 从 Title 子节点移出，改为 panel 的直接子节点
        titleBgT.SetParent(panel.transform, true);

        // Title 在 panel 里的 sibling index
        int titleIdx = titleT.GetSiblingIndex();

        // TitleBg 放在 Title 前面（先渲染 = 在后面）
        titleBgT.SetSiblingIndex(titleIdx);       // titleBg occupies titleIdx, Title shifts to titleIdx+1

        // 让 TitleBg 的 anchor/size 跟 Title 完全一致
        var titleRT  = titleT.GetComponent<RectTransform>();
        var titleBgRT = titleBgT.GetComponent<RectTransform>();
        titleBgRT.anchorMin        = titleRT.anchorMin;
        titleBgRT.anchorMax        = titleRT.anchorMax;
        titleBgRT.anchoredPosition = titleRT.anchoredPosition;
        titleBgRT.sizeDelta        = titleRT.sizeDelta;
        titleBgRT.pivot            = titleRT.pivot;

        EditorUtility.SetDirty(panel);
        Debug.Log("[Fix] TitleBg moved to sibling before Title ✅");
    }

    static GameObject FindPanel()
    {
        var go = GameObject.Find("Canvas/DifficultySelectPanel");
        if (go != null) return go;
        foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>())
            if (g.name == "DifficultySelectPanel") return g;
        Debug.LogError("[Fix] DifficultySelectPanel not found");
        return null;
    }
}
