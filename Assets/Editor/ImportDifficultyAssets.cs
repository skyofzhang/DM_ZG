using UnityEngine;
using UnityEditor;

public class ImportDifficultyAssets
{
    public static void Execute()
    {
        // Refresh to import new files
        AssetDatabase.Refresh();

        string[] paths = new[]
        {
            "Assets/Art/UI/DifficultySelect/title_banner.jpeg",
            "Assets/Art/UI/DifficultySelect/card_panel.jpeg"
        };

        foreach (var path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError($"[Import] Cannot find importer: {path}"); continue; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log($"[Import] ✅ {path}");
        }
    }
}
