using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// 编辑器脚本：为 BtnEnd（公告）添加运行时 onClick → 切换 GiftInfoPanel 显示
/// BtnSettings 的 onClick 已通过 add_persistent_listener 挂接 SettingsPanelUI.Toggle()
/// </summary>
public static class WireTopButtons
{
    [MenuItem("CapybaraDuel/Wire Top Buttons")]
    public static void Execute()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogError("[WireTopButtons] Canvas not found"); return; }

        // --- BtnEnd（公告）→ 运行时 lambda：切换 GiftInfoPanel ---
        var btnEndGo = GameObject.Find("Canvas/GameUIPanel/BtnEnd");
        if (btnEndGo == null) { Debug.LogError("[WireTopButtons] BtnEnd not found"); return; }

        var giftInfoPanel = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (giftInfoPanel == null) { Debug.LogError("[WireTopButtons] GiftInfoPanel not found"); return; }

        var btnEnd = btnEndGo.GetComponent<Button>();
        if (btnEnd == null) { Debug.LogError("[WireTopButtons] BtnEnd has no Button component"); return; }

        // 移除旧监听（防止重复），添加 Toggle lambda
        btnEnd.onClick.RemoveAllListeners();
        btnEnd.onClick.AddListener(() =>
        {
            bool nowActive = !giftInfoPanel.activeSelf;
            giftInfoPanel.SetActive(nowActive);
            Debug.Log($"[WireTopButtons] 公告面板 → {(nowActive ? "显示" : "隐藏")}");
        });

        Debug.Log("[WireTopButtons] ✅ BtnEnd（公告）→ GiftInfoPanel Toggle 挂载成功");
        Debug.Log("[WireTopButtons] ℹ BtnSettings → SettingsPanelUI.Toggle() 已通过 persistent listener 挂载");
    }
}
