using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 修复排行榜行位置：在 840px 列高内均匀分布 Title + 10行
/// 背景图 rank_list_left.png 按列高拉伸，此脚本确保文字与图像行槽对齐
/// </summary>
public class FixRankPositions
{
    public static void Execute()
    {
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col == null) { Debug.LogError("[FixRankPos] LeftRankColumn not found"); return; }

        var colRT = col.GetComponent<RectTransform>();
        float colH   = colRT.sizeDelta.y;   // 840
        float halfH  = colH / 2f;           // 420 (列顶 = +420, 列底 = -420)

        // ── 布局参数 ────────────────────────────────────────────────────
        float margin  = 15f;   // 上下留白
        float titleH  = 36f;   // 标题高度
        float rowH    = 52f;   // 每行高度
        int   rowCnt  = 10;

        // 计算间距：margin + title + gap*rowCnt + row*rowCnt + margin = colH
        // → gap = (colH - 2*margin - titleH - rowH*rowCnt) / rowCnt
        float gap = (colH - 2f * margin - titleH - rowH * rowCnt) / rowCnt;

        // 标题中心 Y（从列中心算，向上为正）
        float titleCenterY = halfH - margin - titleH * 0.5f;  // 420-15-18 = 387

        // 第0行中心 Y
        float row0CenterY = titleCenterY - titleH * 0.5f - gap - rowH * 0.5f;
        float rowStep     = rowH + gap;

        // ── 设置 Title ───────────────────────────────────────────────────
        var title = FindChildGO(col, "LeftRankTitle");
        if (title != null)
        {
            var rt = title.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, titleCenterY);
        }

        // ── 设置 10 行 ───────────────────────────────────────────────────
        for (int i = 0; i < rowCnt; i++)
        {
            float rowY = row0CenterY - rowStep * i;

            SetRowY(col, $"LeftRankName_{i}", rowY, rowH);
            SetRowY(col, $"LeftRankVal_{i}",  rowY, rowH);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[FixRankPos] ✅ colH={colH} gap={gap:F1} titleY={titleCenterY:F0} row0Y={row0CenterY:F0} step={rowStep:F1}");
    }

    // ─────────────────────────────────────────────────────────────────

    static void SetRowY(GameObject col, string childName, float y, float rowH)
    {
        var go = FindChildGO(col, childName);
        if (go == null) { Debug.LogWarning($"[FixRankPos] 未找到 {childName}"); return; }
        var rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        rt.sizeDelta        = new Vector2(rt.sizeDelta.x, rowH);
    }

    static GameObject FindChildGO(GameObject parent, string name)
    {
        var t = parent.transform.Find(name);
        return t != null ? t.gameObject : null;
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
