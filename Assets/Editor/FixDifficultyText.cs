using UnityEngine;
using UnityEditor;
using TMPro;

public class FixDifficultyText
{
    public static void Execute()
    {
        var panel = GameObject.Find("Canvas/DifficultySelectPanel");
        if (panel == null)
        {
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var g in all)
                if (g.name == "DifficultySelectPanel") { panel = g; break; }
        }
        if (panel == null) { Debug.LogError("[Fix] DifficultySelectPanel not found"); return; }

        var data = new[]
        {
            ("BtnEasy/Text",   "<b>简单</b>\n<size=36>15分钟 · 500m</size>"),
            ("BtnNormal/Text", "<b>困难</b>\n<size=36>30分钟 · 1000m</size>"),
            ("BtnHard/Text",   "<b>极难</b>\n<size=36>60分钟 · 2000m</size>"),
        };

        foreach (var (path, txt) in data)
        {
            var t = panel.transform.Find(path);
            if (t == null) { Debug.LogError($"[Fix] Not found: {path}"); continue; }
            var tmp = t.GetComponent<TextMeshProUGUI>();
            if (tmp == null) { Debug.LogError($"[Fix] No TMP on {path}"); continue; }
            tmp.text = txt;
            tmp.fontSize = 58f;
            tmp.color = new Color(0.15f, 0.08f, 0.02f, 1f);
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            EditorUtility.SetDirty(tmp);
            Debug.Log($"[Fix] ✅ {path}");
        }

        EditorUtility.SetDirty(panel);
    }
}
