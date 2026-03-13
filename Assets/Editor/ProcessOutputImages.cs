using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 将 img/ 目录下的源图裁剪/缩放成抖音平台规格，输出到 img/output/
///   - 整蛊冲冲冲游戏截图+规则贴纸.png  → rules_sticker_750x1334.png  (750×1334, 居中裁剪)
///   - 游戏底部操作区装饰横幅.png        → joystick_bg_750x104.png     (750×104,  居中裁剪)
/// </summary>
public class ProcessOutputImages
{
    private static readonly string IMG_ROOT =
        Path.Combine(Application.dataPath, "..", "img");

    public static void Execute()
    {
        string outputDir = Path.Combine(IMG_ROOT, "output");
        Directory.CreateDirectory(outputDir);

        // 1. 规则贴纸 → 750×1334（居中裁剪）
        ProcessImage(
            Path.Combine(IMG_ROOT, "整蛊冲冲冲游戏截图+规则贴纸.png"),
            Path.Combine(outputDir, "rules_sticker_750x1334.png"),
            750, 1334,
            ScaleMode.ScaleAndCrop);

        // 2. 底部横幅 → 750×104（居中裁剪）
        ProcessImage(
            Path.Combine(IMG_ROOT, "游戏底部操作区装饰横幅.png"),
            Path.Combine(outputDir, "joystick_bg_750x104.png"),
            750, 104,
            ScaleMode.ScaleAndCrop);

        Debug.Log("[ProcessOutputImages] ✅ 全部完成，已输出到 img/output/");
    }

    // ──────────────────────────────────────────────────────────────────────
    private static void ProcessImage(
        string srcPath, string dstPath,
        int dstW, int dstH,
        ScaleMode mode)
    {
        if (!File.Exists(srcPath))
        {
            Debug.LogError($"[ProcessOutputImages] 找不到源文件: {srcPath}");
            return;
        }

        // 加载源图（不需要在 Assets 内，直接读字节）
        byte[] srcBytes = File.ReadAllBytes(srcPath);
        Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(srcBytes); // LoadImage 会自动 Resize
        int srcW = src.width;
        int srcH = src.height;

        // 计算裁剪/缩放区域（ScaleAndCrop: 等比缩放使最短边=目标，然后居中裁剪）
        float srcRatio = (float)srcW / srcH;
        float dstRatio = (float)dstW / dstH;

        int readW, readH, offX, offY;
        if (srcRatio > dstRatio)
        {
            // 源更宽 → 高度撑满，宽度裁剪
            readH = srcH;
            readW = Mathf.RoundToInt(srcH * dstRatio);
            offY = 0;
            offX = (srcW - readW) / 2;
        }
        else
        {
            // 源更高 → 宽度撑满，高度裁剪
            readW = srcW;
            readH = Mathf.RoundToInt(srcW / dstRatio);
            offX = 0;
            offY = (srcH - readH) / 2;
        }

        // 用 RenderTexture 缩放到目标尺寸
        RenderTexture rt = new RenderTexture(dstW, dstH, 0, RenderTextureFormat.ARGB32);
        rt.Create();

        // 先把裁剪区绘制到临时纹理，再 Blit 缩放
        Texture2D cropped = new Texture2D(readW, readH, TextureFormat.RGBA32, false);
        cropped.SetPixels(src.GetPixels(offX, offY, readW, readH));
        cropped.Apply();

        Graphics.Blit(cropped, rt);

        Texture2D dst = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        dst.ReadPixels(new Rect(0, 0, dstW, dstH), 0, 0);
        dst.Apply();
        RenderTexture.active = null;

        byte[] pngBytes = dst.EncodeToPNG();
        File.WriteAllBytes(dstPath, pngBytes);

        // 清理
        Object.DestroyImmediate(src);
        Object.DestroyImmediate(cropped);
        Object.DestroyImmediate(dst);
        rt.Release();
        Object.DestroyImmediate(rt);

        Debug.Log($"[ProcessOutputImages] ✅ {Path.GetFileName(dstPath)}" +
                  $"  ({srcW}×{srcH} → crop {readW}×{readH} → {dstW}×{dstH})");
    }
}
