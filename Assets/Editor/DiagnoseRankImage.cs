using UnityEngine;
using UnityEditor;

/// <summary>
/// 诊断 rank_list_left 图片的实际显示尺寸和位置，以便对齐文字行
/// </summary>
public class DiagnoseRankImage
{
    public static void Execute()
    {
        // 1. 获取 LeftRankColumn 的 Image 组件
        var col = FindGO("Canvas/SettlementPanel/LeftRankColumn");
        if (col == null) { Debug.LogError("[DiagImg] LeftRankColumn not found"); return; }

        var img = col.GetComponent<UnityEngine.UI.Image>();
        if (img == null || img.sprite == null) { Debug.LogError("[DiagImg] Image/Sprite not found"); return; }

        var sprite = img.sprite;
        var tex    = sprite.texture;
        Debug.Log($"[DiagImg] Sprite: {sprite.name}  Texture: {tex.width}x{tex.height}  Rect: {sprite.rect}");

        // 2. 计算在 LeftRankColumn RectTransform 中的实际显示尺寸（preserveAspect=true）
        var colRT   = col.GetComponent<RectTransform>();
        float colW  = colRT.rect.width;   // 实际宽度（来自 anchor）
        float colH  = colRT.sizeDelta.y;  // 840

        float imgW  = tex.width;
        float imgH  = tex.height;
        float imgAR = imgW / imgH;
        float colAR = colW / colH;

        float displayW, displayH;
        if (imgAR > colAR)
        {
            // 宽度撑满，高度按比例
            displayW = colW;
            displayH = colW / imgAR;
        }
        else
        {
            // 高度撑满，宽度按比例
            displayH = colH;
            displayW = colH * imgAR;
        }

        Debug.Log($"[DiagImg] colW={colW:F1} colH={colH:F1}  displayW={displayW:F1} displayH={displayH:F1}");
        Debug.Log($"[DiagImg] 图片在列中居中显示：X 偏移={( colW - displayW) / 2f:F1}  Y 偏移={(colH - displayH) / 2f:F1}");
        Debug.Log($"[DiagImg] 图片顶部在列局部坐标 Y = {(colH / 2f - (colH - displayH) / 2f):F1}  底部 Y = {(-(colH / 2f - (colH - displayH) / 2f)):F1}");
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
