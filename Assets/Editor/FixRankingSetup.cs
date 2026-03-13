using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>
/// 修复礼物排行榜数据不显示的问题：
/// 1. [Managers] 添加 GiftRankingManager 组件（核心修复）
/// 2. 查找并隐藏旧"积分池"遗留文字节点
/// </summary>
public class FixRankingSetup
{
    public static string Execute()
    {
        var log = new System.Text.StringBuilder();

        // ── 1. [Managers] 加 GiftRankingManager 组件 ──────────────────
        var managers = GameObject.Find("[Managers]");
        if (managers == null)
        {
            managers = new GameObject("[Managers]");
            log.AppendLine("[FixRankingSetup] 已创建 [Managers] 对象");
        }

        if (managers.GetComponent<GiftRankingManager>() == null)
        {
            managers.AddComponent<GiftRankingManager>();
            log.AppendLine("[FixRankingSetup] ✅ GiftRankingManager 已添加到 [Managers]");
        }
        else
        {
            log.AppendLine("[FixRankingSetup] [Managers] 已有 GiftRankingManager，跳过");
        }

        // ── 2. 确保 ScorePoolText 节点处于激活状态 ────────────────────
        // ScorePoolText 是 TopBarUI 下的积分池文字，应常驻显示（TopBarUI.AutoWireFields 动态驱动）
        int shownCount = 0;
        string[] scorePoolNames = { "ScorePoolText", "ScorePool", "ScorePoolLabel", "TxtScorePool" };
        foreach (var name in scorePoolNames)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                // 包含 inactive 的全局搜索
                var allInScene = Object.FindObjectsOfType<GameObject>(true);
                foreach (var obj in allInScene)
                {
                    if (obj.name == name) { go = obj; break; }
                }
            }
            if (go != null && !go.activeSelf)
            {
                go.SetActive(true);
                log.AppendLine($"[FixRankingSetup] ✅ 已激活积分池节点: {name}");
                shownCount++;
            }
        }
        if (shownCount == 0)
            log.AppendLine("[FixRankingSetup] ScorePoolText 节点已处于激活状态（或不存在）");

        // ── 3. 标记场景脏 ──────────────────────────────────────────────
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        log.AppendLine("[FixRankingSetup] ✅ 完成！请 Ctrl+S 保存场景，然后进入 Play Mode 验证");

        Debug.Log(log.ToString());
        return log.ToString();
    }
}
