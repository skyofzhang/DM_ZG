using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapybaraDuel.UI;

/// <summary>
/// 一键搭建礼物贡献排行榜相关场景对象：
/// 1. [Managers] 添加 GiftRankingManager 组件
/// 2. Canvas/GameUIPanel 添加 BtnRanking 按钮（设置按钮左侧）
/// 3. Canvas/GameUIPanel 添加 GiftRankingPanel 面板（默认隐藏）
/// </summary>
public class SetupGiftRanking
{
    public static void Execute()
    {
        // ── 1. 找到关键父节点 ─────────────────────────────────────────
        var canvas      = GameObject.Find("Canvas");
        var gameUIPanelT = canvas != null ? canvas.transform.Find("GameUIPanel") : null;

        if (gameUIPanelT == null)
        {
            Debug.LogError("[SetupGiftRanking] 未找到 Canvas/GameUIPanel，请先确认场景结构");
            return;
        }
        var gameUIPanel = gameUIPanelT.gameObject;

        // ── 2. [Managers] 加 GiftRankingManager 组件 ─────────────────
        var managers = GameObject.Find("[Managers]");
        if (managers == null)
        {
            managers = new GameObject("[Managers]");
            Debug.Log("[SetupGiftRanking] 已创建 [Managers] 对象");
        }
        if (managers.GetComponent<GiftRankingManager>() == null)
        {
            managers.AddComponent<GiftRankingManager>();
            Debug.Log("[SetupGiftRanking] 已将 GiftRankingManager 添加到 [Managers]");
        }
        else
        {
            Debug.Log("[SetupGiftRanking] [Managers] 已有 GiftRankingManager，跳过");
        }

        // ── 3. 创建 BtnRanking（排行按钮） ───────────────────────────
        if (gameUIPanel.transform.Find("BtnRanking") != null)
        {
            Debug.Log("[SetupGiftRanking] BtnRanking 已存在，跳过创建");
        }
        else
        {
            var btnSettingsGo = gameUIPanel.transform.Find("BtnSettings")?.gameObject;
            GameObject btnRanking;

            if (btnSettingsGo != null)
            {
                btnRanking = Object.Instantiate(btnSettingsGo, gameUIPanel.transform);
                btnRanking.name = "BtnRanking";

                // 清除 persistent listeners，运行时由 UIManager 接线
                var btn = btnRanking.GetComponent<Button>();
                if (btn != null) btn.onClick.RemoveAllListeners();

                // 在 BtnSettings(-15,-50) 左侧 120px
                var rt = btnRanking.GetComponent<RectTransform>();
                if (rt != null)
                    rt.anchoredPosition = new Vector2(-135f, -50f);

                SetButtonLabel(btnRanking, "排行");
                Debug.Log("[SetupGiftRanking] BtnRanking 已复制 BtnSettings 创建");
            }
            else
            {
                btnRanking = CreateBasicButton(gameUIPanel.transform, "BtnRanking",
                    new Vector2(-135f, -50f), new Vector2(110f, 110f), "排行");
                Debug.Log("[SetupGiftRanking] BtnRanking 已手动创建");
            }
            EditorUtility.SetDirty(btnRanking);
        }

        // ── 4. 创建 GiftRankingPanel 面板 ─────────────────────────────
        if (gameUIPanel.transform.Find("GiftRankingPanel") != null)
        {
            Debug.Log("[SetupGiftRanking] GiftRankingPanel 已存在，跳过创建");
        }
        else
        {
            var panel = CreateGiftRankingPanel(gameUIPanel.transform);
            Debug.Log("[SetupGiftRanking] GiftRankingPanel 已创建并默认隐藏");
            EditorUtility.SetDirty(panel);
        }

        // 标记场景为脏
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[SetupGiftRanking] ✅ 完成！请 Ctrl+S 保存场景，然后进入 Play Mode 验证");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 修改按钮标签文字
    // ─────────────────────────────────────────────────────────────────────────
    private static void SetButtonLabel(GameObject btn, string text)
    {
        foreach (var t in btn.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.gameObject != btn) { t.text = text; return; }
        }
        foreach (var t in btn.GetComponentsInChildren<Text>(true))
        {
            if (t.gameObject != btn) { t.text = text; return; }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 手动创建基础按钮
    // ─────────────────────────────────────────────────────────────────────────
    private static GameObject CreateBasicButton(Transform parent, string name,
        Vector2 anchoredPos, Vector2 size, string labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<CanvasRenderer>();
        var img = go.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.6f);
        go.AddComponent<Button>();

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        labelGo.AddComponent<CanvasRenderer>();
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text = labelText; tmp.fontSize = 22;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return go;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 创建 GiftRankingPanel
    // ─────────────────────────────────────────────────────────────────────────
    private static GameObject CreateGiftRankingPanel(Transform parent)
    {
        // ── 面板根节点 ──
        var panel = new GameObject("GiftRankingPanel");
        panel.transform.SetParent(parent, false);
        panel.AddComponent<CanvasRenderer>();
        var bgImg = panel.AddComponent<Image>();
        bgImg.color = new Color(0.05f, 0.05f, 0.15f, 0.92f);

        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot     = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-10f, -170f);
        rt.sizeDelta = new Vector2(540f, 720f);

        // ── 标题 ──
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(panel.transform, false);
        titleGo.AddComponent<CanvasRenderer>();
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f); titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = Vector2.zero; titleRt.sizeDelta = new Vector2(0f, 70f);
        var titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
        titleTmp.text = "礼物贡献榜"; titleTmp.fontSize = 28;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.85f, 0.2f, 1f);

        // ── 列标题行 ──
        var headerGo = new GameObject("Header");
        headerGo.transform.SetParent(panel.transform, false);
        headerGo.AddComponent<CanvasRenderer>();
        var hdrImg = headerGo.AddComponent<Image>();
        hdrImg.color = new Color(1f, 1f, 1f, 0.08f);
        var headerRt = headerGo.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f); headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = new Vector2(0f, -70f); headerRt.sizeDelta = new Vector2(0f, 50f);
        SetupRowLayout(headerGo, "排名", "观众", "抖币", isHeader: true);

        // ── RowContainer ──
        var containerGo = new GameObject("RowContainer");
        containerGo.transform.SetParent(panel.transform, false);
        var containerRt = containerGo.GetComponent<RectTransform>();
        containerRt.anchorMin = new Vector2(0f, 0f); containerRt.anchorMax = new Vector2(1f, 1f);
        containerRt.offsetMin = new Vector2(0f, 0f); containerRt.offsetMax = new Vector2(0f, -120f);
        var vlg = containerGo.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment         = TextAnchor.UpperLeft;
        vlg.childControlHeight     = false;
        vlg.childControlWidth      = true;
        vlg.childForceExpandWidth  = true;
        vlg.spacing = 4f;
        vlg.padding = new RectOffset(10, 10, 8, 8);

        // ── RowTemplate（模板行，默认隐藏，放在 panel 根下以免被 VerticalLayout 管理）──
        var templateGo = new GameObject("RowTemplate");
        templateGo.transform.SetParent(panel.transform, false);
        templateGo.AddComponent<CanvasRenderer>();
        var tplImg = templateGo.AddComponent<Image>();
        tplImg.color = new Color(1f, 1f, 1f, 0.06f);
        var templateRt = templateGo.GetComponent<RectTransform>();
        templateRt.sizeDelta = new Vector2(520f, 56f);
        SetupRowLayout(templateGo, "0", "观众名称", "0抖币", isHeader: false);
        templateGo.SetActive(false);

        // ── GiftRankingPanelUI 组件 ──
        var panelUI = panel.AddComponent<GiftRankingPanelUI>();
        panelUI.rowContainer = containerGo.transform;
        panelUI.rowTemplate  = templateGo;

        panel.SetActive(false);
        return panel;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // 为一行添加 HorizontalLayoutGroup + 三列 TMP 文字（RankNum/Name/Coins）
    // ─────────────────────────────────────────────────────────────────────────
    private static void SetupRowLayout(GameObject row,
        string rankText, string nameText, string coinsText, bool isHeader)
    {
        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment         = TextAnchor.MiddleLeft;
        hlg.childControlHeight     = true;
        hlg.childControlWidth      = false;
        hlg.childForceExpandHeight = true;
        hlg.spacing  = 0f;
        hlg.padding  = new RectOffset(8, 8, 0, 0);

        float fs = isHeader ? 20f : 22f;
        FontStyles style = isHeader ? FontStyles.Bold : FontStyles.Normal;
        Color gold  = new Color(1f, 0.85f, 0.2f, 1f);
        Color white = Color.white;

        AddCell(row.transform, "RankNum", rankText, 60f,  fs, style, gold,  TextAlignmentOptions.Center);
        AddCell(row.transform, "Name",    nameText, 290f, fs, style, white, TextAlignmentOptions.Left);
        AddCell(row.transform, "Coins",   coinsText,170f, fs, style, gold,  TextAlignmentOptions.Right);
    }

    private static void AddCell(Transform parent, string cellName, string text,
        float width, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(cellName);
        go.transform.SetParent(parent, false);
        go.AddComponent<CanvasRenderer>();

        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, 0f);

        var le = go.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.flexibleWidth  = (cellName == "Name") ? 1f : 0f;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text         = text;
        tmp.fontSize     = fontSize;
        tmp.fontStyle    = style;
        tmp.color        = color;
        tmp.alignment    = align;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
    }
}
