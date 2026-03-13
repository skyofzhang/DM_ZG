using UnityEngine;
using UnityEditor;
using TMPro;
using System.IO;

public class FixDifficultyUI
{
    public static void Execute()
    {
        ConvertJpegToPng();
        AssetDatabase.Refresh();
        ReassignSprites();
        FixTitleColor();
        FixCardText();
        EditorApplication.delayCall += () =>
        {
            var panel = FindPanel();
            if (panel != null) EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            Debug.Log("[FixDifficultyUI] ✅ All done");
        };
    }

    // ── 1. 检测文件头，若是PNG则直接复制，若是JPEG则用色键抠透明 ─────────────
    static void ConvertJpegToPng()
    {
        var pairs = new[]
        {
            ("Assets/Art/UI/DifficultySelect/title_banner.jpeg",
             "Assets/Art/UI/DifficultySelect/title_banner.png"),
            ("Assets/Art/UI/DifficultySelect/card_panel.jpeg",
             "Assets/Art/UI/DifficultySelect/card_panel.png"),
        };

        foreach (var (src, dst) in pairs)
        {
            string srcFull = Path.GetFullPath(src);
            string dstFull = Path.GetFullPath(dst);
            if (!File.Exists(srcFull)) { Debug.LogError($"[Fix] Missing: {src}"); continue; }

            byte[] header = new byte[4];
            using (var fs = File.OpenRead(srcFull)) fs.Read(header, 0, 4);
            bool isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

            if (isPng)
            {
                // 文件实际是PNG，直接复制
                File.Copy(srcFull, dstFull, true);
                Debug.Log($"[Fix] Copied PNG: {dst}");
            }
            else
            {
                // 真JPEG：先让它可读，再用色键（去掉棋盘格灰白）
                var imp = AssetImporter.GetAtPath(src) as TextureImporter;
                if (imp != null) { imp.isReadable = true; imp.SaveAndReimport(); }

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(src);
                if (tex == null) { Debug.LogError($"[Fix] Can't load {src}"); continue; }

                var rgba = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                var px = tex.GetPixels();
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    // 棋盘格白色 >235 或浅灰 (灰度>175 且饱和度<0.08) → 透明
                    float sat = Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b);
                    float bri = (c.r + c.g + c.b) / 3f;
                    if ((c.r > 0.92f && c.g > 0.92f && c.b > 0.92f) ||
                        (bri > 0.68f && sat < 0.08f))
                        px[i].a = 0f;
                }
                rgba.SetPixels(px);
                rgba.Apply();
                File.WriteAllBytes(dstFull, rgba.EncodeToPNG());
                Debug.Log($"[Fix] Color-keyed PNG: {dst}");

                if (imp != null) { imp.isReadable = false; imp.SaveAndReimport(); }
            }
        }
    }

    // ── 2. 把 Image 组件引用从 .jpeg 换成 .png ────────────────────────────────
    static void ReassignSprites()
    {
        string cardPng   = "Assets/Art/UI/DifficultySelect/card_panel.png";
        string bannerPng = "Assets/Art/UI/DifficultySelect/title_banner.png";

        // 设置PNG导入参数
        foreach (var path in new[] { cardPng, bannerPng })
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType          = TextureImporterType.Sprite;
            imp.spriteImportMode     = SpriteImportMode.Single;
            imp.alphaIsTransparency  = true;
            imp.mipmapEnabled        = false;
            imp.filterMode           = FilterMode.Bilinear;
            imp.SaveAndReimport();
        }

        var panel = FindPanel();
        if (panel == null) return;

        var cardSprite   = AssetDatabase.LoadAssetAtPath<Sprite>(cardPng);
        var bannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(bannerPng);

        foreach (var name in new[] { "BtnEasy/Image", "BtnNormal/Image", "BtnHard/Image" })
        {
            var t = panel.transform.Find(name);
            if (t == null) continue;
            var img = t.GetComponent<UnityEngine.UI.Image>();
            if (img != null) { img.sprite = cardSprite; EditorUtility.SetDirty(img); }
        }

        // TitleBg
        var titleBg = panel.transform.Find("Title/TitleBg");
        if (titleBg != null)
        {
            var img = titleBg.GetComponent<UnityEngine.UI.Image>();
            if (img != null) { img.sprite = bannerSprite; img.preserveAspect = false; EditorUtility.SetDirty(img); }
        }

        Debug.Log("[Fix] Sprites reassigned to PNG");
    }

    // ── 3. 标题"选择难度"改为深棕色 ──────────────────────────────────────────
    static void FixTitleColor()
    {
        var panel = FindPanel();
        if (panel == null) return;
        var titleT = panel.transform.Find("Title");
        if (titleT == null) return;
        var tmp = titleT.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;
        tmp.color = new Color(0.15f, 0.08f, 0.02f, 1f); // 深棕
        EditorUtility.SetDirty(tmp);
        Debug.Log("[Fix] Title color → dark brown");
    }

    // ── 4. 卡牌文字：字号调整，副标题缩小，防截断 ────────────────────────────
    static void FixCardText()
    {
        var panel = FindPanel();
        if (panel == null) return;

        var data = new[]
        {
            ("BtnEasy/Text",   "<b>简单</b>\n<size=28>15分钟 · 500m</size>"),
            ("BtnNormal/Text", "<b>困难</b>\n<size=28>30分钟 · 1000m</size>"),
            ("BtnHard/Text",   "<b>极难</b>\n<size=28>60分钟 · 2000m</size>"),
        };

        foreach (var (path, txt) in data)
        {
            var t = panel.transform.Find(path);
            if (t == null) continue;
            var tmp = t.GetComponent<TextMeshProUGUI>();
            if (tmp == null) continue;
            tmp.text                = txt;
            tmp.fontSize            = 52f;
            tmp.color               = new Color(0.15f, 0.08f, 0.02f, 1f);
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment   = VerticalAlignmentOptions.Middle;
            tmp.overflowMode        = TextOverflowModes.Overflow;
            EditorUtility.SetDirty(tmp);
        }
        Debug.Log("[Fix] Card text updated");
    }

    static GameObject FindPanel()
    {
        var go = GameObject.Find("Canvas/DifficultySelectPanel");
        if (go != null) return go;
        foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>())
            if (g.name == "DifficultySelectPanel") return g;
        Debug.LogError("[Fix] DifficultySelectPanel not found");
        return null;
    }
}
