using UnityEngine;
using UnityEditor;

public class DiagTransparentBg
{
    public static void Execute()
    {
        string assetPath = "Assets/Art/BattleUI/透明背景.png";
        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        imp.isReadable = true; imp.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        int W = tex.width, H = tex.height;
        var px = tex.GetPixels32();

        // 标准棋盘格颜色：白色(255,255,255) 和浅灰(192,192,192)
        // 检测：R>180 & G>180 & B>180 & 饱和度<0.08
        // 统计每行高亮低饱和像素数，找出棋盘格集中的行
        int firstRow = -1, lastRow = -1;
        for (int y = H - 1; y >= 0; y--)   // Unity y=0 是底部
        {
            int checkCount = 0;
            for (int x = 0; x < W; x++)
            {
                var c = px[y * W + x];
                float max = Mathf.Max(c.r, c.g, c.b) / 255f;
                float min = Mathf.Min(c.r, c.g, c.b) / 255f;
                float sat = max > 0 ? (max - min) / max : 0;
                if (c.r > 180 && c.g > 180 && c.b > 180 && sat < 0.08f)
                    checkCount++;
            }
            if (checkCount > W * 0.3f)  // 该行 30% 以上是高亮灰/白色
            {
                int fromTop = H - 1 - y;
                if (firstRow < 0) firstRow = fromTop;
                lastRow = fromTop;
                // 采样该行中间几个像素的颜色
                if (checkCount > W * 0.5f)
                {
                    var s = px[y * W + W / 2];
                    Debug.Log($"[Diag] y={y}(from_top={fromTop}) count={checkCount}  mid_color=({s.r},{s.g},{s.b})");
                }
            }
        }
        Debug.Log($"[Diag] 棋盘格 from_top: {firstRow} ~ {lastRow}  image: {W}x{H}");

        imp.isReadable = false; imp.SaveAndReimport();
    }
}
