using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

/// <summary>
/// 激活场景中被误隐藏的 ScorePoolText 节点
/// </summary>
public class UnhideScorePool
{
    public static string Execute()
    {
        var log = new System.Text.StringBuilder();
        int count = 0;

        // 全局搜索（包含 inactive 对象）
        var all = Object.FindObjectsOfType<GameObject>(true);
        foreach (var go in all)
        {
            if (go.name == "ScorePoolText" || go.name == "ScorePool" ||
                go.name == "ScorePoolLabel" || go.name == "TxtScorePool")
            {
                if (!go.activeSelf)
                {
                    go.SetActive(true);
                    log.AppendLine($"[UnhideScorePool] ✅ 已激活: {go.name} (parent={go.transform.parent?.name})");
                    count++;
                }
                else
                {
                    log.AppendLine($"[UnhideScorePool] 已是激活状态: {go.name}");
                }
            }
        }

        // 也搜索 TMPro 文字内容含"积分池"的节点
        var allTmp = Object.FindObjectsOfType<TMPro.TMP_Text>(true);
        foreach (var t in allTmp)
        {
            if (t.text != null && t.text.Contains("积分池") && !t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(true);
                log.AppendLine($"[UnhideScorePool] ✅ 已激活含'积分池'文字节点: {t.gameObject.name}");
                count++;
            }
        }

        if (count == 0)
            log.AppendLine("[UnhideScorePool] 未找到需要激活的积分池节点（可能已是激活状态）");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        log.AppendLine("[UnhideScorePool] ✅ 完成，请 Ctrl+S 保存场景");
        Debug.Log(log.ToString());
        return log.ToString();
    }
}
