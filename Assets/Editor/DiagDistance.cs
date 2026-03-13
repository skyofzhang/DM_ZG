using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>诊断距离计数器不更新问题（Edit Mode + Play Mode 均可用）</summary>
public static class DiagDistance
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Distance Counter Diag ===");

        // 1. GameManager 状态
        var gm = GameManager.Instance;
        sb.AppendLine($"GameManager: {(gm == null ? "NULL" : $"state={gm.CurrentState}, IsRunning={gm.IsRunning}")}");

        // 2. HeroController 状态
        var hc = FindHeroController();
        if (hc != null)
        {
            sb.AppendLine($"HeroController: found, enabled={hc.enabled}");
            sb.AppendLine($"  TotalDistance={hc.TotalDistance:F2}m, ForwardSpeedPositive={hc.ForwardSpeedPositive:F2}");
            sb.AppendLine($"  GameObject pos={hc.transform.position}");
        }
        else
        {
            sb.AppendLine("HeroController: NULL (not found in scene)");
        }

        // 3. TopBarUI 状态
        var topBar = Object.FindObjectOfType<TopBarUI>();
        if (topBar != null)
        {
            sb.AppendLine($"TopBarUI: found, enabled={topBar.enabled}, GO active={topBar.gameObject.activeInHierarchy}");

            // 通过反射读取私有字段
            var cdt = GetField<TMP_Text>(topBar, "currentDistText");
            var pit = GetField<TextMeshProUGUI>(topBar, "posIndicatorText");
            var heroRef = GetField<HeroController>(topBar, "_hero");
            var isRunning = GetField<bool>(topBar, "_isRunning");

            sb.AppendLine($"  currentDistText: {(cdt == null ? "NULL" : $"'{cdt.name}' text='{cdt.text}'")}");
            sb.AppendLine($"  posIndicatorText: {(pit == null ? "NULL" : $"'{pit.name}' text='{pit.text}'")}");
            sb.AppendLine($"  _hero ref: {(heroRef == null ? "NULL" : heroRef.name)}");
            sb.AppendLine($"  _isRunning: {isRunning}");
        }
        else
        {
            sb.AppendLine("TopBarUI: NULL (not found in scene)");
        }

        // 4. PosIndicator 节点
        var allTMP = Object.FindObjectsOfType<TMP_Text>(true);
        sb.AppendLine($"TMP_Text objects in scene: {allTMP.Length}");
        foreach (var t in allTMP)
        {
            if (t.name.Contains("Pos") || t.name.Contains("Dist") || t.name.Contains("Center") || t.name.Contains("Marker"))
                sb.AppendLine($"  → '{t.name}' path={GetPath(t.transform)} text='{t.text}' active={t.gameObject.activeInHierarchy}");
        }

        Debug.Log(sb.ToString());
        return sb.ToString();
    }

    private static HeroController FindHeroController()
    {
        var hero = GameObject.Find("Hero") ?? GameObject.Find("KpblUnit");
        return hero?.GetComponent<HeroController>();
    }

    private static T GetField<T>(object obj, string fieldName)
    {
        var f = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);
        if (f == null) return default;
        return (T)f.GetValue(obj);
    }

    private static string GetPath(Transform t)
    {
        var path = t.name;
        var parent = t.parent;
        int limit = 5;
        while (parent != null && limit-- > 0)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
}
