using UnityEditor;
using UnityEngine;
using TMPro;

/// <summary>
/// 诊断积分池和排行榜的运行时状态
/// </summary>
public class DiagnoseScoreAndRanking
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== 积分池 & 排行榜诊断 ===\n");

        // ── 1. 查找 ScorePoolText ──
        sb.AppendLine("── ScorePoolText ──");
        var allTmp = Object.FindObjectsOfType<TMP_Text>(true);
        bool foundScore = false;
        foreach (var t in allTmp)
        {
            if (t.name == "ScorePoolText" || t.name == "ScorePoolLabel")
            {
                sb.AppendLine($"  [{(t.gameObject.activeSelf ? "✅激活" : "❌禁用")}] {t.name}  parent={t.transform.parent?.name}  text='{t.text}'");
                foundScore = true;
            }
        }
        if (!foundScore) sb.AppendLine("  ❌ 未找到 ScorePoolText 节点！");

        // ── 2. TopBarUI 状态 ──
        sb.AppendLine("\n── TopBarUI ──");
        var topBarUI = Object.FindObjectOfType<TopBarUI>(true);
        if (topBarUI == null)
        {
            sb.AppendLine("  ❌ 未找到 TopBarUI 组件！");
        }
        else
        {
            sb.AppendLine($"  ✅ TopBarUI 存在于: {topBarUI.gameObject.name}  active={topBarUI.gameObject.activeSelf}");
            // 通过反射检查 scorePoolText 字段
            var field = typeof(TopBarUI).GetField("scorePoolText",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                var val = field.GetValue(topBarUI) as TextMeshProUGUI;
                sb.AppendLine($"  scorePoolText = {(val == null ? "❌ null（未连线！）" : $"✅ {val.name}  active={val.gameObject.activeSelf}  text='{val.text}'")}");
            }
        }

        // ── 3. GiftRankingManager ──
        sb.AppendLine("\n── GiftRankingManager ──");
        var grm = Object.FindObjectOfType<GiftRankingManager>(true);
        if (grm == null)
        {
            sb.AppendLine("  ❌ GiftRankingManager 不在场景中！排行榜无法工作。");
            sb.AppendLine("     修复：执行 FixRankingSetup.Execute()");
        }
        else
        {
            sb.AppendLine($"  ✅ GiftRankingManager 存在于: {grm.gameObject.name}  active={grm.gameObject.activeSelf}");
            sb.AppendLine($"  GiftRankingManager.Instance = {(GiftRankingManager.Instance == null ? "❌ null（Awake未运行？）" : "✅ 已设置")}");
            var cache = GiftRankingManager.Instance?.GetTopN(10);
            sb.AppendLine($"  当前缓存排行数量: {cache?.Count ?? 0}");
            if (cache != null && cache.Count > 0)
            {
                foreach (var c in cache)
                    sb.AppendLine($"    - {c.playerName}: {c.totalCoins:F0}积分");
            }
        }

        // ── 4. GiftRankingPanelUI ──
        sb.AppendLine("\n── GiftRankingPanelUI ──");
        var panels = Object.FindObjectsOfType<CapybaraDuel.UI.GiftRankingPanelUI>(true);
        if (panels.Length == 0)
        {
            sb.AppendLine("  ❌ GiftRankingPanelUI 不在场景中！");
        }
        else
        {
            foreach (var p in panels)
            {
                sb.AppendLine($"  [{(p.gameObject.activeSelf ? "✅激活" : "⬜禁用")}] GiftRankingPanelUI on: {p.gameObject.name}");
                sb.AppendLine($"    rowContainer = {(p.rowContainer == null ? "❌ null" : $"✅ {p.rowContainer.name}")}");
                sb.AppendLine($"    rowTemplate  = {(p.rowTemplate == null ? "❌ null" : $"✅ {p.rowTemplate.name}")}");
            }
        }

        // ── 5. GameManager.Instance ──
        sb.AppendLine("\n── GameManager.Instance ──");
        if (GameManager.Instance == null)
            sb.AppendLine("  ❌ GameManager.Instance = null（仅在 Editor Play Mode 中有效）");
        else
            sb.AppendLine($"  ✅ GameManager.Instance 存在  state={GameManager.Instance.CurrentState}  scorePool={GameManager.Instance.TrackedScorePool}");

        // ── 6. 所有 TMP_Text 含 "积分池" 字样 ──
        sb.AppendLine("\n── 包含'积分池'文字的 TMP_Text 节点 ──");
        bool found = false;
        foreach (var t in allTmp)
        {
            if (t.text?.Contains("积分池") == true || t.name?.ToLower().Contains("scorepool") == true)
            {
                sb.AppendLine($"  [{(t.gameObject.activeSelf ? "✅" : "❌")}] {t.name}  text='{t.text}'  parent={t.transform.parent?.name}");
                found = true;
            }
        }
        if (!found) sb.AppendLine("  未找到（可能尚未初始化文字）");

        Debug.Log(sb.ToString());
        return sb.ToString();
    }
}
