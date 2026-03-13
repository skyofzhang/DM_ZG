using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class FixGiftInfoLayout
{
    public static void Execute()
    {
        var panel = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (panel == null) { Debug.LogError("[Fix] GiftInfoPanel not found"); return; }

        // ── 1. 面板背景：深棕色半透明，有对比度 ──────────────────────────────
        var bg = panel.GetComponent<Image>();
        if (bg != null)
        {
            bg.sprite = null;
            bg.color  = new Color(0.10f, 0.06f, 0.02f, 0.92f);   // 深棕色
        }

        // ── 2. 确认面板尺寸 370×480，稍微加高以容纳标题 ──────────────────────
        var panelRT = panel.GetComponent<RectTransform>();
        panelRT.sizeDelta = new Vector2(370f, 480f);

        // ── 3. 添加/更新标题节点 ──────────────────────────────────────────────
        var titleT = panel.transform.Find("GiftPanelTitle");
        GameObject titleGO;
        if (titleT == null)
        {
            titleGO = new GameObject("GiftPanelTitle");
            titleGO.transform.SetParent(panel.transform, false);
            titleGO.transform.SetSiblingIndex(0);
        }
        else titleGO = titleT.gameObject;

        var titleRT = titleGO.GetComponent<RectTransform>() ?? titleGO.AddComponent<RectTransform>();
        titleRT.anchorMin        = new Vector2(0f, 1f);
        titleRT.anchorMax        = new Vector2(1f, 1f);
        titleRT.pivot            = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector2(0f, 0f);
        titleRT.sizeDelta        = new Vector2(0f, 56f);

        var titleImg = titleGO.GetComponent<Image>() ?? titleGO.AddComponent<Image>();
        titleImg.sprite = null;
        titleImg.color  = new Color(0.55f, 0.30f, 0.05f, 1f);   // 深橙棕色头部

        // 标题文字
        var titleTxtT = titleGO.transform.Find("Label");
        GameObject labelGO = titleTxtT != null ? titleTxtT.gameObject : new GameObject("Label");
        if (titleTxtT == null) labelGO.transform.SetParent(titleGO.transform, false);

        var labelRT = labelGO.GetComponent<RectTransform>() ?? labelGO.AddComponent<RectTransform>();
        labelRT.anchorMin        = Vector2.zero;
        labelRT.anchorMax        = Vector2.one;
        labelRT.pivot            = new Vector2(0.5f, 0.5f);
        labelRT.anchoredPosition = Vector2.zero;
        labelRT.sizeDelta        = Vector2.zero;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/ChineseFont SDF.asset");
        var labelTmp = labelGO.GetComponent<TextMeshProUGUI>() ?? labelGO.AddComponent<TextMeshProUGUI>();
        labelTmp.text                = "点击下方 参与玩法";
        labelTmp.font                = font;
        labelTmp.fontSize            = 28f;
        labelTmp.fontStyle           = FontStyles.Bold;
        labelTmp.color               = Color.white;
        labelTmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        labelTmp.verticalAlignment   = VerticalAlignmentOptions.Middle;
        labelTmp.enableWordWrapping  = false;
        labelTmp.overflowMode        = TextOverflowModes.Overflow;

        // ── 4. 重排 GiftRow1-6：垂直均匀分布在标题下方 ──────────────────────
        string[] texts = {
            "仙女棒  小猪×1  减速 1.5m/s",
            "能力药丸  小熊×3  减速 3.0m/s",
            "甜甜圈  牛群×5  减速 5.0m/s",
            "能量电池  大象×3  减速 8.0m/s",
            "爱的爆炸  水豚×5  减速 15m/s",
            "神秘空投  豚王×2  减速 30m/s",
        };

        float titleH  = 56f;
        float rowH    = (480f - titleH) / 6f;           // ≈70.7px
        float panelW  = 370f;

        for (int i = 0; i < 6; i++)
        {
            var rowT = panel.transform.Find($"GiftRow{i + 1}");
            if (rowT == null) continue;
            var go = rowT.gameObject;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0f, 1f);
            rt.anchorMax        = new Vector2(1f, 1f);
            rt.pivot            = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(titleH + rowH * i));
            rt.sizeDelta        = new Vector2(0f, rowH);

            // 更新文字（保持原有文字格式也可，这里用简洁版）
            var txt = go.GetComponent<Text>();
            if (txt != null)
            {
                txt.text      = texts[i];
                txt.fontSize  = 22;
                txt.alignment = TextAnchor.MiddleLeft;

                // 奇偶行略有区分
                txt.color = (i % 2 == 0)
                    ? new Color(1f, 0.95f, 0.70f, 1f)
                    : new Color(0.85f, 0.80f, 0.55f, 1f);
            }

            // 奇数行加一丝深底
            var rowImg = go.GetComponent<Image>();
            if (rowImg == null) rowImg = go.AddComponent<Image>();
            rowImg.sprite = null;
            rowImg.color  = (i % 2 == 0)
                ? new Color(1f, 1f, 1f, 0.04f)
                : new Color(0f, 0f, 0f, 0.10f);

            EditorUtility.SetDirty(go);
        }

        EditorUtility.SetDirty(panel);
        Debug.Log("[Fix] GiftInfoPanel layout fixed ✅");
    }
}
