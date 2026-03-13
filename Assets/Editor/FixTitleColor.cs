using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

public class FixTitleColor
{
    public static void Execute()
    {
        var go = FindGO("Canvas/SettlementPanel/LeftRankColumn/LeftRankTitle");
        if (go == null) { Debug.LogError("[FixTitle] LeftRankTitle not found"); return; }

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) { Debug.LogError("[FixTitle] TMP not found"); return; }

        // 深棕色：在金色卷轴背景上清晰可见
        tmp.color = new Color(0.25f, 0.10f, 0.02f, 1f);
        tmp.fontStyle = TMPro.FontStyles.Bold;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[FixTitle] ✅ LeftRankTitle 颜色改为深棕色，fontSize={tmp.fontSize}");
    }

    static GameObject FindGO(string path)
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.isLoaded && GetPath(go.transform) == path)
                return go;
        return null;
    }

    static string GetPath(Transform t)
    {
        return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
