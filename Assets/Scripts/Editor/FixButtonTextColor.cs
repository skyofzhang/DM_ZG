using UnityEngine;
using TMPro;

public class FixButtonTextColor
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

        var darkColor = new Color(0.1f, 0.1f, 0.1f);
        var sb = new System.Text.StringBuilder();

        string[] btnNames = { "BtnEasy", "BtnNormal", "BtnHard" };
        string[] labels   = { "简单\n15分钟 · 500m", "困难\n30分钟 · 1000m", "极难\n60分钟 · 2000m" };

        for (int i = 0; i < btnNames.Length; i++)
        {
            var t = panel.transform.Find(btnNames[i]);
            if (t == null) { sb.AppendLine($"{btnNames[i]} not found"); continue; }

            var tmp = t.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = labels[i];
                tmp.color = darkColor;
                tmp.fontSize = 26;
                tmp.alignment = TMPro.TextAlignmentOptions.Center;
                sb.AppendLine($"{btnNames[i]}: text set to dark");
            }
            else
            {
                sb.AppendLine($"{btnNames[i]}: no TMPro found");
            }
        }

        // BtnStart text stays white (it has a dark green background)
        var startT = panel.transform.Find("BtnStart");
        if (startT != null)
        {
            var tmp = startT.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) { tmp.color = Color.white; tmp.text = "开始游戏"; }
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(panel.scene);
#endif
        Debug.Log("[FixButtonTextColor] " + sb);
        return sb.ToString();
    }
}
