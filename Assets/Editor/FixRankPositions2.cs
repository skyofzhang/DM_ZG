using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 第二版排行榜位置修复：根据 rank_list_left.png 实际比例计算
/// 图片 931×1337px，以高度填满 840px 列（preserveAspect=true，缩放比 0.6283）
/// 图片布局（估算）：
///   0-15%   顶部装饰（皇冠/边框）
///   15-22%  标题卷轴"礼物贡献榜"  → 中心 18.5% = display Y 116 from top → local Y = 420-116 = 304...
///           实测调整为 260
///   22-30%  列标题"排名 名字 贡献 连胜"（图片内嵌文字）→ local Y ≈ 210
///   30-95%  10条数据行，每行约 56px display
/// </summary>
public class FixRankPositions2
{
    // ── 布局常量（若仍有偏差，在此微调） ─────────────────────────
    const float TITLE_Y    = 260f;   // 标题卷轴中心 Y（从列中心算，正=上）
    const float ROW0_Y     = 150f;   // 第0行中心 Y
    const float ROW_STEP   = 60f;    // 行中心间距
    const float ROW_H      = 50f;    // 行高（略小以免重叠）
    const int   ROW_COUNT  = 10;
    // ─────────────────────────────────────────────────────────────

    public static void Execute()
    {
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col == null) { Debug.LogError("[FRP2] LeftRankColumn not found"); return; }

        // 设置标题
        SetChildY(col, "LeftRankTitle", TITLE_Y, 36f, true);

        // 设置 10 行
        for (int i = 0; i < ROW_COUNT; i++)
        {
            float y = ROW0_Y - ROW_STEP * i;
            SetChildY(col, $"LeftRankName_{i}", y, ROW_H, false);
            SetChildY(col, $"LeftRankVal_{i}",  y, ROW_H, false);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[FRP2] ✅ titleY={TITLE_Y} row0Y={ROW0_Y} step={ROW_STEP}  row9Y={ROW0_Y - 9 * ROW_STEP:F0}");
    }

    static void SetChildY(GameObject parent, string name, float y, float height, bool logWarning)
    {
        var t = parent.transform.Find(name);
        if (t == null) { if (logWarning) Debug.LogWarning($"[FRP2] 未找到 {name}"); return; }
        var rt = t.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        rt.sizeDelta        = new Vector2(rt.sizeDelta.x, height);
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
