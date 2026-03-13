using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class FixGiftPanelAlpha
{
    public static void Execute()
    {
        string assetPath = "Assets/Art/BattleUI/透明背景.png";

        var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        imp.isReadable = true;
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        int W = tex.width, H = tex.height;
        var px = tex.GetPixels32();

        // 从四条边 BFS，把所有"外部白/浅色"像素设为 alpha=0
        // 判断条件：R>220 & G>220 & B>220（白色或极浅色背景）
        bool[] visited = new bool[W * H];
        var queue = new Queue<int>();

        void TryAdd(int x, int y)
        {
            if (x < 0 || x >= W || y < 0 || y >= H) return;
            int i = y * W + x;
            if (visited[i]) return;
            var c = px[i];
            if (c.r < 220 || c.g < 220 || c.b < 220) return; // 不是白/浅色
            visited[i] = true;
            queue.Enqueue(i);
        }

        // 从四边播种
        for (int x = 0; x < W; x++) { TryAdd(x, 0); TryAdd(x, H - 1); }
        for (int y = 0; y < H; y++) { TryAdd(0, y); TryAdd(W - 1, y); }

        int cleared = 0;
        while (queue.Count > 0)
        {
            int idx = queue.Dequeue();
            px[idx].a = 0;
            cleared++;
            int x = idx % W, y = idx / W;
            TryAdd(x - 1, y); TryAdd(x + 1, y);
            TryAdd(x, y - 1); TryAdd(x, y + 1);
        }

        var newTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        newTex.SetPixels32(px);
        newTex.Apply();

        string fullPath = Application.dataPath.Replace("/Assets", "") + "/" + assetPath;
        File.WriteAllBytes(fullPath, newTex.EncodeToPNG());

        imp.isReadable = false;
        imp.SaveAndReimport();
        AssetDatabase.Refresh();

        Debug.Log($"[Fix] ✅ 外部白底清除 {cleared} px → alpha=0");
    }
}
