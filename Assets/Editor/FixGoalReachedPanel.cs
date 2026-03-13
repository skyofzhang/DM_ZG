using UnityEngine;
using TMPro;
using UnityEditor;

/// <summary>
/// 修复 GoalReachedPanel：确保 distanceText 子节点存在并连线
/// </summary>
public static class FixGoalReachedPanel
{
    public static string Execute()
    {
        var panel = GameObject.Find("Canvas/GoalReachedPanel");
        if (panel == null)
        {
            // 尝试找 inactive 的
            var comp = Object.FindObjectOfType<GoalReachedPanel>(true);
            if (comp == null) return "❌ GoalReachedPanel not found";
            panel = comp.gameObject;
        }

        var sb = new System.Text.StringBuilder();

        // 1. 查找或创建 DistanceText 子节点
        var childT = panel.transform.Find("DistanceText");
        GameObject textGo;
        if (childT != null)
        {
            textGo = childT.gameObject;
            sb.AppendLine("✅ DistanceText 已存在，复用");
        }
        else
        {
            textGo = new GameObject("DistanceText");
            textGo.transform.SetParent(panel.transform, false);
            var rt = textGo.AddComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0.5f, 0.5f);
            rt.anchorMax        = new Vector2(0.5f, 0.5f);
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.sizeDelta        = new Vector2(700f, 60f);
            rt.anchoredPosition = new Vector2(0f, -60f);
            sb.AppendLine("✅ 创建 DistanceText 子节点");
        }

        // 2. 确保 TextMeshProUGUI 组件存在
        var tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = textGo.AddComponent<TextMeshProUGUI>();

        // 3. 加载中文字体
        var chFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Resources/Fonts/ChineseFont SDF.asset");
        if (chFont != null) { tmp.font = chFont; sb.AppendLine("✅ 赋予 ChineseFont SDF"); }

        tmp.fontSize  = 32f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;
        tmp.text      = "已跑 0.0m · 还剩 0s";
        tmp.outlineWidth = 0.3f;
        tmp.outlineColor = new Color32(0, 0, 0, 200);

        // 4. 连线 GoalReachedPanel.distanceText
        var goalPanel = panel.GetComponent<GoalReachedPanel>();
        if (goalPanel != null)
        {
            var f = typeof(GoalReachedPanel).GetField("distanceText",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Public);
            if (f != null)
            {
                f.SetValue(goalPanel, tmp);
                sb.AppendLine("✅ 连线 distanceText");
            }
            else sb.AppendLine("⚠️ 未找到 distanceText 字段");
        }

        EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        sb.AppendLine("✅ 场景已标脏 → Ctrl+S 保存");
        return sb.ToString();
    }
}
