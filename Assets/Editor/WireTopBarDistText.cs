using UnityEngine;
using UnityEditor;
using TMPro;

/// <summary>
/// 直接在 Inspector 里把 TopBarUI.currentDistText 连线到 PosIndicator，
/// 持久化到场景文件，不再依赖运行时查找。
/// </summary>
public static class WireTopBarDistText
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();

        // 找 TopBarUI
        var topBar = Object.FindObjectOfType<TopBarUI>();
        if (topBar == null) return "❌ TopBarUI not found";

        // 找 PosIndicator TMP_Text
        TMP_Text posIndicator = null;
        foreach (var t in topBar.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.name == "PosIndicator") { posIndicator = t; break; }
        }
        if (posIndicator == null)
        {
            // 全场景搜索
            foreach (var t in Object.FindObjectsOfType<TMP_Text>(true))
            {
                if (t.name == "PosIndicator") { posIndicator = t; break; }
            }
        }
        if (posIndicator == null) return "❌ PosIndicator TMP_Text not found";

        sb.AppendLine($"Found PosIndicator: {GetPath(posIndicator.transform)}");

        // 通过反射设置 currentDistText 字段（SerializeField，私有）
        var field = typeof(TopBarUI).GetField("currentDistText",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);

        if (field == null) return "❌ currentDistText field not found in TopBarUI";

        field.SetValue(topBar, posIndicator);
        sb.AppendLine($"✅ currentDistText → '{posIndicator.name}'");

        // 验证
        var val = field.GetValue(topBar) as TMP_Text;
        sb.AppendLine($"验证: {(val != null ? val.name : "NULL")}");

        // 标脏保存
        EditorUtility.SetDirty(topBar);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        sb.AppendLine("✅ 场景已标脏，请 Ctrl+S 保存。");
        Debug.Log(sb.ToString());
        return sb.ToString();
    }

    static string GetPath(Transform t)
    {
        var path = t.name;
        var p = t.parent;
        int limit = 6;
        while (p != null && limit-- > 0) { path = p.name + "/" + path; p = p.parent; }
        return path;
    }
}
