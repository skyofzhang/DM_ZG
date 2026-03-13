using UnityEngine;
using UnityEditor;
using System.IO;

public class FixTransparentBg
{
    public static void Execute()
    {
        string assetPath = "Assets/Art/BattleUI/透明背景.png";

        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        imp.isReadable = true;
        imp.alphaSource = TextureImporterAlphaSource.FromInput;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        int W = tex.width, H = tex.height;
        var px = tex.GetPixels32();

        // 棋盘格区域 from_top 24~161 → Unity y = (H-1-161) ~ (H-1-24)
        int yStart = H - 1 - 161;   // y=862
        int yEnd   = H - 1 - 24;    // y=999

        // 先采样区域中心像素的实际颜色，打印出来
        var mid = px[(yStart + yEnd) / 2 * W + W / 2];
        Debug.Log($"[Fix] 区域中心像素: ({mid.r},{mid.g},{mid.b},{mid.a})");

        // 把整个区域内所有像素都设为透明（不做颜色判断，直接清除整个带状区域）
        // 边缘留4px防止把框线也清掉
        int cleared = 0;
        for (int y = yStart; y <= yEnd; y++)
        {
            for (int x = 4; x < W - 4; x++)
            {
                px[y * W + x] = new Color32(0, 0, 0, 0);
                cleared++;
            }
        }

        var newTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        newTex.SetPixels32(px);
        newTex.Apply();

        string fullPath = Application.dataPath.Replace("/Assets", "") + "/" + assetPath;
        File.WriteAllBytes(fullPath, newTex.EncodeToPNG());

        imp.isReadable = false;
        imp.SaveAndReimport();
        AssetDatabase.Refresh();

        // 重挂 sprite
        var panelGo = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (panelGo != null)
        {
            var img = panelGo.GetComponent<UnityEngine.UI.Image>();
            if (img != null)
            {
                img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                img.color  = Color.white;
                EditorUtility.SetDirty(panelGo);
            }
        }

        Debug.Log($"[Fix] ✅ cleared {cleared} px → alpha=0");
    }
}
