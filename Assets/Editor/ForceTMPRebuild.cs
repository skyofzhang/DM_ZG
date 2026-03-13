using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

public class ForceTMPRebuild
{
    public static void Execute()
    {
        var go = FindGO("Canvas/SettlementPanel/LeftRankColumn/LeftRankTitle");
        if (go == null) { Debug.LogError("[ForceTMP] LeftRankTitle not found"); return; }

        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) { Debug.LogError("[ForceTMP] TMP not found"); return; }

        // Fix overflow so text is never clipped
        tmp.overflowMode = TextOverflowModes.Overflow;

        // Set good size for 60px font
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(560f, 100f);

        // Move up to scroll ribbon area
        rt.anchoredPosition = new Vector2(0f, 360f);

        // Force text color to bright red (unmistakable)
        tmp.color = Color.red;
        tmp.fontSize = 60f;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.text = "礼物贡献榜";

        // Force mesh update
        tmp.ForceMeshUpdate(true, true);

        var info = tmp.textInfo;
        Debug.Log($"[ForceTMP] characterCount={info.characterCount} wordCount={info.wordCount} lineCount={info.lineCount}");
        Debug.Log($"[ForceTMP] bounds={tmp.bounds}  renderedWidth={tmp.renderedWidth}  renderedHeight={tmp.renderedHeight}");
        Debug.Log($"[ForceTMP] isTextOverflowing={tmp.isTextOverflowing}");

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[ForceTMP] Done. anchoredPos={rt.anchoredPosition}  sizeDelta={rt.sizeDelta}");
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
