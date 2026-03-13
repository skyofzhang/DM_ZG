using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FixDuplicateButtons
{
    public static string Execute()
    {
        GameObject panel = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "DifficultySelectPanel" && go.scene.IsValid())
            { panel = go; break; }
        }
        if (panel == null) return "DifficultySelectPanel not found";

        var sb = new System.Text.StringBuilder();

        // Delete duplicate buttons (those using Legacy Text instead of TMPro)
        var toDelete = new System.Collections.Generic.List<GameObject>();
        for (int i = 0; i < panel.transform.childCount; i++)
        {
            var child = panel.transform.GetChild(i);
            if (child.name == "Title") continue;

            // Check if this button uses Legacy Text (it's a duplicate)
            var textChild = child.Find("Text");
            if (textChild != null && textChild.GetComponent<Text>() != null && textChild.GetComponent<TextMeshProUGUI>() == null)
            {
                toDelete.Add(child.gameObject);
            }
        }

        foreach (var go in toDelete)
        {
            sb.AppendLine($"Deleting duplicate: {go.name}");
            Object.DestroyImmediate(go);
        }

        // Now set button text and colors
        SetBtn(panel, "BtnEasy",   "简单\n15分钟 · 500m",   new Color(0.2f, 0.55f, 0.9f));
        SetBtn(panel, "BtnNormal", "困难\n30分钟 · 1000m",  new Color(0.9f, 0.65f, 0.1f));
        SetBtn(panel, "BtnHard",   "极难\n60分钟 · 2000m",  new Color(0.85f, 0.2f, 0.2f));
        SetBtn(panel, "BtnStart",  "开始游戏",               new Color(0.15f, 0.65f, 0.3f));

        sb.AppendLine($"Done. Remaining children: {panel.transform.childCount}");

        // Mark scene dirty
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panel.scene);
#endif

        Debug.Log("[FixDuplicateButtons] " + sb);
        return sb.ToString();
    }

    static void SetBtn(GameObject panel, string btnName, string label, Color color)
    {
        var t = panel.transform.Find(btnName);
        if (t == null) { Debug.LogWarning($"[Fix] {btnName} not found"); return; }

        // Set image color
        var img = t.GetComponent<Image>();
        if (img != null) img.color = color;

        // Set TMPro text
        var tmp = t.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = label;
            tmp.color = Color.white;
            tmp.fontSize = 28;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
        }
    }
}
