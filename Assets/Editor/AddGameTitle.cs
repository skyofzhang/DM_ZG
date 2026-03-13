using UnityEngine;
using UnityEditor;
using TMPro;

public class AddGameTitle
{
    public static void Execute()
    {
        var topBar = GameObject.Find("Canvas/GameUIPanel/TopBar");
        if (topBar == null) { Debug.LogError("[AddTitle] TopBar not found"); return; }

        var existing = topBar.transform.Find("GameTitleText");
        GameObject go;
        if (existing != null)
            go = existing.gameObject;
        else
        {
            go = new GameObject("GameTitleText");
            go.transform.SetParent(topBar.transform, false);
        }

        var rt = go.GetComponent<RectTransform>();
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin        = new Vector2(0.5f, 1f);
        rt.anchorMax        = new Vector2(0.5f, 1f);
        rt.pivot            = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -220f);
        rt.sizeDelta        = new Vector2(320f, 70f);

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/ChineseFont SDF.asset");
        var tmp  = go.GetComponent<TextMeshProUGUI>();
        if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text                = "整蛊闯关冒险";
        tmp.font                = font;
        tmp.fontSize            = 40f;
        tmp.fontStyle           = FontStyles.Bold;
        tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tmp.verticalAlignment   = VerticalAlignmentOptions.Middle;
        tmp.overflowMode        = TextOverflowModes.Overflow;
        tmp.enableWordWrapping  = false;
        tmp.color               = new Color(0.15f, 0.08f, 0.02f, 1f);
        tmp.outlineWidth        = 0.25f;
        tmp.outlineColor        = new Color(0.8f, 0.55f, 0.05f, 1f);

        EditorUtility.SetDirty(go);
        Debug.Log("[AddTitle] Done");
    }
}
