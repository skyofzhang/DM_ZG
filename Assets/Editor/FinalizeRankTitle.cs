using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 最终设置：标题位置、字号、颜色，以及行位置修正
/// </summary>
public class FinalizeRankTitle
{
    public static void Execute()
    {
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col == null) { Debug.LogError("[Final] LeftRankColumn not found"); return; }

        // ── 1. 标题 ──────────────────────────────────────────────
        var titleGO = col.transform.Find("LeftRankTitle")?.gameObject;
        if (titleGO != null)
        {
            var rt  = titleGO.GetComponent<RectTransform>();
            var tmp = titleGO.GetComponent<TextMeshProUGUI>();

            rt.anchoredPosition = new Vector2(0f, 335f);
            rt.sizeDelta        = new Vector2(560f, 65f);

            tmp.text          = "礼物贡献榜";
            tmp.fontSize      = 30f;
            tmp.fontStyle     = TMPro.FontStyles.Bold;
            tmp.color         = new Color(0.25f, 0.10f, 0.02f, 1f); // 深棕色，金色卷轴上可见
            tmp.overflowMode  = TextOverflowModes.Overflow;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment   = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            EditorUtility.SetDirty(titleGO);
            Debug.Log($"[Final] ✅ LeftRankTitle → Y=335 size=30 深棕色  renderedW={tmp.renderedWidth:F0}");
        }

        // ── 2. 修正 10 行位置（确保与背景图行格对齐）──────────────
        // 根据图片比例：column 840px 高，图片第一数据行约在顶部 32% 处
        // 行间距约 60px，共 10 行
        const float ROW0_Y   = 205f;  // 第 0 行中心 Y（在 LeftRankColumn 本地坐标）
        const float ROW_STEP = 60f;   // 行间距

        for (int i = 0; i < 10; i++)
        {
            float y = ROW0_Y - ROW_STEP * i;
            AdjustRow(col, $"LeftRankName_{i}", y);
            AdjustRow(col, $"LeftRankVal_{i}",  y);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[Final] ✅ 行布局完成 row0Y={ROW0_Y} step={ROW_STEP} row9Y={ROW0_Y - 9 * ROW_STEP:F0}");
    }

    static void AdjustRow(GameObject parent, string name, float y)
    {
        var t = parent.transform.Find(name);
        if (t == null) return;
        var rt = t.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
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
