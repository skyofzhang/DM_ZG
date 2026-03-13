using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapybaraDuel.UI;

/// <summary>
/// 删除不完整的 GiftRankingPanel 并重建完整版本
/// </summary>
public class FixGiftRankingPanel
{
    public static void Execute()
    {
        var canvas       = GameObject.Find("Canvas");
        var gameUIPanelT = canvas != null ? canvas.transform.Find("GameUIPanel") : null;
        if (gameUIPanelT == null)
        {
            Debug.LogError("[FixGiftRankingPanel] 未找到 Canvas/GameUIPanel");
            return;
        }

        // 删除旧的不完整 GiftRankingPanel
        var oldPanel = gameUIPanelT.Find("GiftRankingPanel");
        if (oldPanel != null)
        {
            Object.DestroyImmediate(oldPanel.gameObject);
            Debug.Log("[FixGiftRankingPanel] 已删除旧 GiftRankingPanel");
        }

        // 重建
        var panel = BuildPanel(gameUIPanelT);
        EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("[FixGiftRankingPanel] ✅ GiftRankingPanel 重建完成，请 Ctrl+S 保存场景");
    }

    // ── 构建完整面板 ──────────────────────────────────────────────────────────
    static GameObject BuildPanel(Transform parent)
    {
        // 根节点
        var panel = MakeGO("GiftRankingPanel", parent);
        panel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.15f, 0.92f);
        SetRT(panel, new Vector2(1,1), new Vector2(1,1), new Vector2(1,1),
              new Vector2(-10f, -170f), new Vector2(540f, 720f));

        // 标题
        var title = MakeGO("Title", panel.transform);
        SetRT(title, new Vector2(0,1), new Vector2(1,1), new Vector2(0.5f,1),
              Vector2.zero, new Vector2(0, 70));
        var t = title.AddComponent<TextMeshProUGUI>();
        t.text = "礼物贡献榜"; t.fontSize = 28; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.85f, 0.2f, 1f);

        // 表头行
        var header = MakeGO("Header", panel.transform);
        header.AddComponent<Image>().color = new Color(1f,1f,1f,0.08f);
        SetRT(header, new Vector2(0,1), new Vector2(1,1), new Vector2(0.5f,1),
              new Vector2(0,-70), new Vector2(0,50));
        AddRowLayout(header, "排名", "观众", "抖币", isHeader: true);

        // RowContainer
        var container = MakeGO("RowContainer", panel.transform);
        SetRT(container, Vector2.zero, Vector2.one, new Vector2(0.5f,0.5f),
              Vector2.zero, Vector2.zero);
        // 用 offsetMin/offsetMax 代替 sizeDelta 做内边距
        var crt = container.GetComponent<RectTransform>();
        crt.offsetMin = new Vector2(0, 0);
        crt.offsetMax = new Vector2(0, -120);
        var vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment        = TextAnchor.UpperLeft;
        vlg.childControlHeight    = false;
        vlg.childControlWidth     = true;
        vlg.childForceExpandWidth = true;
        vlg.spacing = 4f;
        vlg.padding = new RectOffset(10, 10, 8, 8);

        // RowTemplate（模板行，默认隐藏，放在面板根下）
        var tmpl = MakeGO("RowTemplate", panel.transform);
        tmpl.AddComponent<Image>().color = new Color(1f,1f,1f,0.06f);
        var trt = tmpl.GetComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = trt.pivot = Vector2.zero;
        trt.sizeDelta = new Vector2(520f, 56f);
        AddRowLayout(tmpl, "0", "观众名称", "0抖币", isHeader: false);
        tmpl.SetActive(false);

        // GiftRankingPanelUI 组件
        var ui = panel.AddComponent<GiftRankingPanelUI>();
        ui.rowContainer = container.transform;
        ui.rowTemplate  = tmpl;

        panel.SetActive(false);
        return panel;
    }

    // ── 为行添加 HorizontalLayoutGroup + 三格文字 ────────────────────────────
    static void AddRowLayout(GameObject row,
        string rankT, string nameT, string coinsT, bool isHeader)
    {
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment         = TextAnchor.MiddleLeft;
        hlg.childControlHeight     = true;
        hlg.childControlWidth      = false;
        hlg.childForceExpandHeight = true;
        hlg.spacing = 0f;
        hlg.padding = new RectOffset(8, 8, 0, 0);

        float   fs   = isHeader ? 20f : 22f;
        FontStyles st = isHeader ? FontStyles.Bold : FontStyles.Normal;
        Color gold  = new Color(1f, 0.85f, 0.2f, 1f);
        Color white = Color.white;

        AddCell(row.transform, "RankNum", rankT,  60f,  fs, st, gold,  TextAlignmentOptions.Center);
        AddCell(row.transform, "Name",    nameT,  290f, fs, st, white, TextAlignmentOptions.Left);
        AddCell(row.transform, "Coins",   coinsT, 170f, fs, st, gold,  TextAlignmentOptions.Right);
    }

    static void AddCell(Transform parent, string cellName, string text,
        float width, float fs, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = MakeGO(cellName, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, 0f);

        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.flexibleWidth  = (cellName == "Name") ? 1f : 0f;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text         = text;
        tmp.fontSize     = fs;
        tmp.fontStyle    = style;
        tmp.color        = color;
        tmp.alignment    = align;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }

    // ── 辅助：创建含 RectTransform + CanvasRenderer 的 UI GameObject ─────────
    static GameObject MakeGO(string name, Transform parent)
    {
        // 必须在构造时传入 RectTransform，否则 UI 对象无法正常工作
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(parent, false);
        return go;
    }

    // ── 辅助：设置 RectTransform ──────────────────────────────────────────────
    static void SetRT(GameObject go,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin        = anchorMin;
        rt.anchorMax        = anchorMax;
        rt.pivot            = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta        = sizeDelta;
    }
}
