using UnityEngine;
using TMPro;
using UnityEditor;

/// <summary>
/// 将场景中仍在使用 LiberationSans（默认字体）的 TMP_Text 全部换成 ChineseFont SDF
/// </summary>
public static class FixChineseFonts
{
    public static string Execute()
    {
        var chFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Resources/Fonts/ChineseFont SDF.asset");
        if (chFont == null) return "❌ ChineseFont SDF.asset not found";

        int fixed_count = 0;
        var allTexts = Object.FindObjectsOfType<TextMeshProUGUI>(true);
        foreach (var t in allTexts)
        {
            if (t.font == null || t.font.name.Contains("LiberationSans") || t.font.name.Contains("liberation"))
            {
                t.font = chFont;
                EditorUtility.SetDirty(t);
                fixed_count++;
                Debug.Log($"[FixChineseFonts] 修复字体: {t.gameObject.name} ({GetPath(t.transform)})");
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return $"✅ 共修复 {fixed_count} 个 TMP_Text 节点 → Ctrl+S 保存场景";
    }

    private static string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }
}
