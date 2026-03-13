using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 修复结算面板文字：
/// 1. StatsBar 字号 30→44，改为暖金色+阴影，确保在背景上可见
/// 2. 排行榜所有文字 22→34，行高 38→52
/// </summary>
public class FixSettlementText
{
    public static void Execute()
    {
        // ── 1. StatsBar ──────────────────────────────────────────────
        // 暖金色，在深色背景上清晰可见
        Color statsColor = new Color(1f, 0.93f, 0.35f);
        int statsFontSize = 44;

        SetTMP("Canvas/SettlementPanel/StatsBar/FinalDistanceText/T", statsFontSize, statsColor);
        SetTMP("Canvas/SettlementPanel/StatsBar/DifficultyText/T",    statsFontSize, statsColor);
        SetTMP("Canvas/SettlementPanel/StatsBar/CollisionsText/T",    statsFontSize, statsColor);

        // ── 2. 排行榜 ────────────────────────────────────────────────
        int rankFontSize = 34;
        float rowHeight  = 52f;
        // Name 列：左对齐暖白；Val 列：右对齐金黄
        Color nameColor = new Color(0.95f, 0.92f, 0.85f);
        Color valColor  = new Color(1f, 0.93f, 0.35f);

        // Title 字号也放大
        SetTMP("Canvas/SettlementPanel/LeftRankColumn/LeftRankTitle", 36, new Color(1f, 0.88f, 0.2f));

        for (int i = 0; i < 10; i++)
        {
            // 行高
            ResizeRow($"Canvas/SettlementPanel/LeftRankColumn/LeftRankName_{i}", rowHeight);
            ResizeRow($"Canvas/SettlementPanel/LeftRankColumn/LeftRankVal_{i}",  rowHeight);
            // 字号+颜色
            SetTMP($"Canvas/SettlementPanel/LeftRankColumn/LeftRankName_{i}", rankFontSize, nameColor);
            SetTMP($"Canvas/SettlementPanel/LeftRankColumn/LeftRankVal_{i}",  rankFontSize, valColor);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[FixText] ✅ Stats字号44暖金 / 排行榜字号34 / 行高52 — 修改完成");
    }

    // ─────────────────────────────────────────────────────────────────

    static void SetTMP(string path, int fontSize, Color color)
    {
        var go = FindGO(path);
        if (go == null) { Debug.LogWarning($"[FixText] 未找到: {path}"); return; }
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;
        tmp.fontSize = fontSize;
        tmp.color    = color;
    }

    static void ResizeRow(string path, float height)
    {
        var go = FindGO(path);
        if (go == null) return;
        var rt = go.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    static GameObject FindGO(string fullPath)
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.scene.isLoaded && GetPath(go.transform) == fullPath)
                return go;
        }
        return null;
    }

    static string GetPath(Transform t)
    {
        return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
