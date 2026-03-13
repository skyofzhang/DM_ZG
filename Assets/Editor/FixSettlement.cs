using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;

/// <summary>
/// 结算面板适配：隐藏旧有双列和积分区，补加跑酷统计文本节点并连线 SettlementUI 字段
/// </summary>
public static class FixSettlement
{
    public static string Execute()
    {
        // GameObject.Find 不搜索 inactive 对象，改用 Resources 方式遍历所有 SettlementUI
        var sui = Object.FindObjectOfType<SettlementUI>(true);
        if (sui == null) return "❌ SettlementUI component not found in scene";
        var settlementGo = sui.gameObject;


        var sb = new System.Text.StringBuilder();

        // 1. 隐藏右侧排行列和积分分配区（跑酷版不需要）
        var rightCol    = settlementGo.transform.Find("RightRankColumn");
        var scoreArea   = settlementGo.transform.Find("ScoreDistArea");
        var streakText  = settlementGo.transform.Find("StreakInfoText");
        if (rightCol  != null) { rightCol.gameObject.SetActive(false);  sb.AppendLine("✅ 隐藏 RightRankColumn"); }
        if (scoreArea != null) { scoreArea.gameObject.SetActive(false); sb.AppendLine("✅ 隐藏 ScoreDistArea"); }
        if (streakText != null){ streakText.gameObject.SetActive(false);sb.AppendLine("✅ 隐藏 StreakInfoText"); }

        // 2. 将 WinnerText 也连线到 resultTitleText（避免 null 路径）
        var winnerGo = settlementGo.transform.Find("WinnerText");
        if (winnerGo != null)
        {
            var wt = winnerGo.GetComponent<TMP_Text>();
            if (wt != null)
            {
                SetField(sui, "resultTitleText", wt);
                sb.AppendLine("✅ resultTitleText → WinnerText");
            }
        }

        // 3. 找或创建 StatsPanel（存放三行统计文本）
        var statsTransform = settlementGo.transform.Find("StatsPanel");
        GameObject statsPanel;
        if (statsTransform != null)
        {
            statsPanel = statsTransform.gameObject;
            // 每次执行都同步位置，避免旧值残留
            var existRt = statsPanel.GetComponent<RectTransform>();
            if (existRt != null) existRt.anchoredPosition = new Vector2(0f, -260f);
            sb.AppendLine("✅ StatsPanel 已存在，复用并更新位置");
        }
        else
        {
            statsPanel = new GameObject("StatsPanel");
            statsPanel.transform.SetParent(settlementGo.transform, false);
            var rt = statsPanel.AddComponent<RectTransform>();
            // 放在面板顶部 WinnerText 下方：anchor 顶部居中，宽度 900，高度 130
            rt.anchorMin        = new Vector2(0.5f, 1f);
            rt.anchorMax        = new Vector2(0.5f, 1f);
            rt.pivot            = new Vector2(0.5f, 1f);
            rt.sizeDelta        = new Vector2(900f, 130f);
            rt.anchoredPosition = new Vector2(0f, -260f);  // WinnerText bottom ≈ world y=1677，从顶部 -260 ≈ y=1660
            sb.AppendLine("✅ 创建 StatsPanel");
        }

        // 4. 创建/更新三个统计文本
        TMP_Text finalDist    = GetOrCreateText(statsPanel, "FinalDistanceText",    new Vector2(0f,  -10f), 36);
        TMP_Text difficultyT  = GetOrCreateText(statsPanel, "DifficultyText",       new Vector2(0f,  -55f), 30);
        TMP_Text collisionsT  = GetOrCreateText(statsPanel, "TotalCollisionsText",  new Vector2(0f, -100f), 30);

        finalDist.text   = "跑了 0 m";
        difficultyT.text = "难度：--";
        collisionsT.text = "碰撞 0 次";
        finalDist.color  = new Color(1f, 0.9f, 0.4f);   // 金黄
        difficultyT.color = Color.white;
        collisionsT.color = Color.white;

        // 赋予中文字体，避免方块乱码
        var chFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Resources/Fonts/ChineseFont SDF.asset");
        if (chFont != null)
        {
            finalDist.font   = chFont;
            difficultyT.font = chFont;
            collisionsT.font = chFont;
            sb.AppendLine("✅ 赋予 ChineseFont SDF");
        }
        else sb.AppendLine("⚠️ ChineseFont SDF 未找到，字体未设置");

        // 5. 连线 SettlementUI 序列化字段
        SetField(sui, "finalDistanceText",    finalDist);
        SetField(sui, "difficultyText",       difficultyT);
        SetField(sui, "totalCollisionsText",  collisionsT);
        sb.AppendLine("✅ 连线 finalDistanceText / difficultyText / totalCollisionsText");

        // 6. 标脏保存
        EditorUtility.SetDirty(sui);
        EditorUtility.SetDirty(settlementGo);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        sb.AppendLine("✅ 场景已标脏 → 请 Ctrl+S 保存");
        return sb.ToString();
    }

    // ─── helpers ──────────────────────────────────────────────────────────────
    private static TMP_Text GetOrCreateText(GameObject parent, string childName, Vector2 anchoredPos, float fontSize)
    {
        var child = parent.transform.Find(childName);
        GameObject go;
        if (child != null)
        {
            go = child.gameObject;
        }
        else
        {
            go = new GameObject(childName);
            go.transform.SetParent(parent.transform, false);
        }

        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 1f);
        rt.anchorMax        = new Vector2(0.5f, 1f);
        rt.pivot            = new Vector2(0.5f, 1f);
        rt.sizeDelta        = new Vector2(900f, 44f);
        rt.anchoredPosition = anchoredPos;

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize  = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;
        return tmp;
    }

    private static void SetField(object obj, string name, object value)
    {
        var f = obj.GetType().GetField(name,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);
        if (f != null)
            f.SetValue(obj, value);
        else
            Debug.LogWarning($"[FixSettlement] Field not found: {name}");
    }
}
