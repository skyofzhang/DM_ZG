using UnityEngine;
using UnityEditor;

public class PreviewDifficultyPanel
{
    public static void Show()
    {
        var go = GameObject.Find("Canvas/DifficultySelectPanel");
        if (go == null)
        {
            // Try finding by name
            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var g in all)
                if (g.name == "DifficultySelectPanel") { go = g; break; }
        }
        if (go != null) { go.SetActive(true); Debug.Log("[Preview] DifficultySelectPanel activated"); }
        else Debug.LogError("[Preview] DifficultySelectPanel not found");
    }

    public static void Hide()
    {
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var g in all)
            if (g.name == "DifficultySelectPanel") { g.SetActive(false); Debug.Log("[Preview] hidden"); break; }
    }
}
