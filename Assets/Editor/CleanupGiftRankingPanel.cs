using UnityEditor;
using UnityEngine;

/// <summary>
/// 删除多余的 GiftRankingPanel（已被原有 RankingPanel 替代）
/// </summary>
public class CleanupGiftRankingPanel
{
    public static void Execute()
    {
        int removed = 0;

        // 删除 Canvas/GameUIPanel/GiftRankingPanel
        var panel = GameObject.Find("Canvas/GameUIPanel/GiftRankingPanel");
        if (panel != null)
        {
            Object.DestroyImmediate(panel);
            removed++;
            Debug.Log("[Cleanup] 已删除 Canvas/GameUIPanel/GiftRankingPanel");
        }
        else
        {
            Debug.Log("[Cleanup] GiftRankingPanel 不存在，无需删除");
        }

        // 确认 RankingPanel 存在且有 RankingPanelUI 组件
        var rankingPanel = GameObject.Find("Canvas/RankingPanel");
        if (rankingPanel != null)
        {
            var ui = rankingPanel.GetComponent<CapybaraDuel.UI.RankingPanelUI>();
            Debug.Log(ui != null
                ? "[Cleanup] ✅ Canvas/RankingPanel 已就绪（有 RankingPanelUI 组件）"
                : "[Cleanup] ⚠️ Canvas/RankingPanel 找到但缺少 RankingPanelUI 组件");
        }
        else
        {
            Debug.LogWarning("[Cleanup] ⚠️ 未找到 Canvas/RankingPanel");
        }

        if (removed > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[Cleanup] ✅ 完成！请 Ctrl+S 保存场景，然后重新打包");
        }
        else
        {
            Debug.Log("[Cleanup] 无需修改");
        }
    }
}
