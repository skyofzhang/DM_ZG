using UnityEngine;
using UnityEditor;
using TMPro;
using UnityEngine.UI;

public class DiagnoseScene
{
    [MenuItem("CapybaraDuel/Diagnose Scene State")]
    public static void Execute()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== SCENE DIAGNOSIS ===\n");

        // 1. TopBar elements
        string[] topBarElements = {
            "Canvas/GameUIPanel/TopBar/LeftForceText",
            "Canvas/GameUIPanel/TopBar/RightForceText",
            "Canvas/GameUIPanel/TopBar/ScorePoolText",
            "Canvas/GameUIPanel/TopBar/ScorePoolBg",
            "Canvas/GameUIPanel/TopBar/TopBarBg/LeftEndMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/RightEndMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/CenterMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/PosIndicator",
        };
        sb.AppendLine("--- TopBar Elements ---");
        foreach (var path in topBarElements)
        {
            var go = GameObject.Find(path);
            if (go == null) { sb.AppendLine($"  [NOT FOUND] {path}"); continue; }
            var tmp = go.GetComponent<TMP_Text>();
            var img = go.GetComponent<Image>();
            string active = go.activeSelf ? "ACTIVE" : "HIDDEN";
            string text   = tmp != null ? $"\"{tmp.text}\"" : (img != null ? $"[Image sprite={img.sprite?.name ?? "null"}]" : "[no TMP/Image]");
            sb.AppendLine($"  [{active}] {System.IO.Path.GetFileName(path)}: {text}");
        }

        // 2. GameUIPanel old elements
        string[] oldPanels = {
            "Canvas/GameUIPanel/LeftPlayerList",
            "Canvas/GameUIPanel/RightPlayerList",
            "Canvas/GameUIPanel/WinStreakLeftBg",
            "Canvas/GameUIPanel/WinStreakLeft",
            "Canvas/GameUIPanel/WinStreakRightBg",
            "Canvas/GameUIPanel/WinStreakRight",
        };
        sb.AppendLine("\n--- Old UI Elements ---");
        foreach (var path in oldPanels)
        {
            var go = GameObject.Find(path);
            if (go == null)
            {
                // try includeInactive
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var g in all)
                    if (g.name == System.IO.Path.GetFileName(path)) { go = g; break; }
            }
            if (go == null) { sb.AppendLine($"  [NOT FOUND] {path}"); continue; }
            sb.AppendLine($"  [{(go.activeSelf?"ACTIVE":"HIDDEN")}] {System.IO.Path.GetFileName(path)}");
        }

        // 3. BtnSticker
        sb.AppendLine("\n--- BtnSticker ---");
        var sticker = GameObject.Find("Canvas/GameUIPanel/BtnSticker");
        if (sticker != null)
        {
            var img = sticker.GetComponent<Image>();
            sb.AppendLine($"  Sprite: {img?.sprite?.name ?? "null"}  Path: {(img?.sprite != null ? UnityEditor.AssetDatabase.GetAssetPath(img.sprite) : "N/A")}");
        }

        // 4. BtnRanking
        sb.AppendLine("\n--- BtnRanking ---");
        var btnRanking = GameObject.Find("Canvas/GameUIPanel/BtnRanking");
        sb.AppendLine(btnRanking != null ? $"  FOUND, active={btnRanking.activeSelf}" : "  NOT FOUND");

        // 5. Art/BattleUI sticker images
        sb.AppendLine("\n--- Art/BattleUI images ---");
        var guids = AssetDatabase.FindAssets("t:Sprite", new[]{"Assets/Art/BattleUI"});
        foreach (var g in guids)
            sb.AppendLine("  " + AssetDatabase.GUIDToAssetPath(g));

        // 6. GiftAnimationUI
        sb.AppendLine("\n--- GiftAnimationUI ---");
        var gifGo = GameObject.Find("Canvas/GameUIPanel/GiftAnimation");
        if (gifGo != null)
        {
            var giftUI = gifGo.GetComponent<CapybaraDuel.UI.GiftAnimationUI>();
            sb.AppendLine($"  Component found: {giftUI != null}");
        }

        Debug.Log(sb.ToString());
        EditorUtility.DisplayDialog("Scene Diagnosis", sb.ToString(), "OK");
    }
}
