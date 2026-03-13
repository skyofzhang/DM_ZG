using UnityEngine;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 诊断：把 LeftRankTitle 改成超大红字，并检查 Canvas 尺寸
/// </summary>
public class DebugTitlePos
{
    public static void Execute()
    {
        // 检查 Canvas 参考分辨率
        var canvas = FindGO("Canvas");
        if (canvas != null)
        {
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null)
                Debug.Log($"[DbgTitle] Canvas scaler: refRes={scaler.referenceResolution} screenMatchMode={scaler.screenMatchMode} scaleFactor={scaler.scaleFactor}");
            var canvasComp = canvas.GetComponent<Canvas>();
            if (canvasComp != null)
                Debug.Log($"[DbgTitle] Canvas renderMode={canvasComp.renderMode}  pixelRect={canvasComp.pixelRect}");
        }

        // 把 LeftRankTitle 改成大红字，极易辨认
        var go = FindGO("Canvas/SettlementPanel/LeftRankColumn/LeftRankTitle");
        if (go == null) { Debug.LogError("[DbgTitle] LeftRankTitle not found"); return; }

        var rt  = go.GetComponent<RectTransform>();
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) { Debug.LogError("[DbgTitle] TMP not found"); return; }

        // 强制醒目
        tmp.color     = Color.red;
        tmp.fontSize  = 60f;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.text      = "礼物贡献榜";

        // 检查 LeftRankColumn 是否有 Mask/RectMask2D
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col != null)
        {
            var mask  = col.GetComponent<UnityEngine.UI.Mask>();
            var mask2 = col.GetComponent<UnityEngine.UI.RectMask2D>();
            Debug.Log($"[DbgTitle] LeftRankColumn Mask={mask != null} RectMask2D={mask2 != null}");
        }

        // 检查 SettlementPanel 是否有遮挡的兄弟
        var panel = FindGO("Canvas/SettlementPanel");
        if (panel != null)
        {
            Debug.Log($"[DbgTitle] SettlementPanel children ({panel.transform.childCount}):");
            for (int i = 0; i < panel.transform.childCount; i++)
            {
                var child = panel.transform.GetChild(i);
                var cRT = child.GetComponent<RectTransform>();
                Debug.Log($"[DbgTitle]   [{i}] {child.name} active={child.gameObject.activeSelf} Y={cRT?.anchoredPosition.y}");
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[DbgTitle] LeftRankTitle → 红色60px  当前pos={rt.anchoredPosition}");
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
