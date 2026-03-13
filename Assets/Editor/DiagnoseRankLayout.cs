using UnityEngine;
using UnityEditor;

/// <summary>
/// 诊断排行榜各行当前位置，输出到 Console 用于对齐修复
/// </summary>
public class DiagnoseRankLayout
{
    public static void Execute()
    {
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col == null) { Debug.LogError("[Diag] LeftRankColumn not found"); return; }

        var colRT = col.GetComponent<RectTransform>();
        Debug.Log($"[Diag] LeftRankColumn: anchorMin={colRT.anchorMin} anchorMax={colRT.anchorMax} anchoredPos={colRT.anchoredPosition} sizeDelta={colRT.sizeDelta}");

        // 列出所有直接子节点
        for (int i = 0; i < col.transform.childCount; i++)
        {
            var child = col.transform.GetChild(i);
            var rt = child.GetComponent<RectTransform>();
            if (rt != null)
                Debug.Log($"[Diag]   [{i}] {child.name} | anchor={rt.anchorMin}/{rt.anchorMax} pivot={rt.pivot} pos={rt.anchoredPosition} size={rt.sizeDelta} active={child.gameObject.activeSelf}");
        }

        // 同时诊断 StatsBar
        var stats = FindGO("Canvas/SettlementPanel/StatsBar");
        if (stats != null)
        {
            var sRT = stats.GetComponent<RectTransform>();
            Debug.Log($"[Diag] StatsBar: anchorMin={sRT.anchorMin} anchorMax={sRT.anchorMax} pos={sRT.anchoredPosition} size={sRT.sizeDelta} active={stats.activeSelf}");
        }
    }

    static GameObject FindGO(string path)
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.isLoaded && GetPath(go.transform) == path)
                return go;
        return null;
    }

    static string GetPath(Transform t)
    {
        return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
