using UnityEngine;
using UnityEditor;
using System.IO;

public class RestoreCheckerboard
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

        // 棋盘格区域：from_top 24~161 → Unity y = 862~999
        int yStart = H - 1 - 161;   // 862
        int yEnd   = H - 1 - 24;    // 999

        // 标准棋盘格：8×8 方块，白(255,255,255) 与浅灰(192,192,192) 交替
        int squareSize = 8;
        Color32 white     = new Color32(255, 255, 255, 255);
        Color32 lightGray = new Color32(192, 192, 192, 255);

        int restored = 0;
        for (int y = yStart; y <= yEnd; y++)
        {
            for (int x = 0; x < W; x++)
            {
                // 只还原当前 alpha=0 或被填充为深灰的像素（不动边框像素）
                var cur = px[y * W + x];
                bool needRestore = cur.a < 10 ||   // alpha=0 的（第二次改动）
                                   (cur.r < 160 && cur.g < 160 && cur.b < 160 &&
                                    Mathf.Abs(cur.r - cur.g) < 10); // 深灰（第一次填充）

                if (!needRestore) continue;

                // 棋盘格坐标：用 image-space y（从顶部算）
                int imgY = H - 1 - y;   // 转回 from_top
                int blockX = x / squareSize;
                int blockY = imgY / squareSize;
                bool isWhite = (blockX + blockY) % 2 == 0;
                px[y * W + x] = isWhite ? white : lightGray;
                restored++;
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

        Debug.Log($"[Restore] 透明背景.png ✅ restored {restored} px to checkerboard");
    }
}
