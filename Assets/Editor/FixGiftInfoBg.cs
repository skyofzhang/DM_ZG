using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class FixGiftInfoBg
{
    public static void Execute()
    {
        var go = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (go == null) { Debug.LogError("[Fix] GiftInfoPanel not found"); return; }

        var img = go.GetComponent<Image>();
        if (img == null) { Debug.LogError("[Fix] No Image"); return; }

        img.sprite = null;
        img.color  = new Color(0f, 0f, 0f, 0f);   // 全透明，不显示棋盘格

        EditorUtility.SetDirty(go);
        Debug.Log("[Fix] GiftInfoPanel transparent ✅");
    }
}
