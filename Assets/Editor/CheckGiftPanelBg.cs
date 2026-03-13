using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class CheckGiftPanelBg
{
    public static void Execute()
    {
        // 1. 检查纹理导入设置
        string assetPath = "Assets/Art/BattleUI/透明背景.png";
        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        Debug.Log($"[Check] alphaIsTransparency={imp.alphaIsTransparency}  alphaSource={imp.alphaSource}  textureType={imp.textureType}");

        // 2. 遍历 GiftInfoPanel 及其所有祖先，找 Image 组件
        var go = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (go == null) { Debug.LogError("[Check] GiftInfoPanel not found"); return; }

        Transform t = go.transform;
        while (t != null)
        {
            var img = t.GetComponent<Image>();
            if (img != null)
                Debug.Log($"[Check] Image on [{t.name}]  sprite={img.sprite?.name ?? "null"}  color={img.color}  enabled={img.enabled}");
            t = t.parent;
        }

        // 3. 检查 GiftInfoPanel 直接子节点是否有 Image
        foreach (Transform child in go.transform)
        {
            var img = child.GetComponent<Image>();
            if (img != null)
                Debug.Log($"[Check] Child Image [{child.name}]  sprite={img.sprite?.name ?? "null"}  color={img.color}  active={child.gameObject.activeSelf}");
        }
    }
}
