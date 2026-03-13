using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// 更新 GiftInfoPanel 内容：激活 GiftRow1-6，写明跑酷玩法各礼物效果
/// </summary>
public static class UpdateGiftRows
{
    public static string Execute()
    {
        var panel = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (panel == null) return "❌ GiftInfoPanel NOT FOUND";

        // 礼物效果数据（对应CLAUDE.md礼物配置）
        // 格式：障碍名 × 数量  减速 Xm/s
        var rowData = new[]
        {
            new { name = "GiftRow1", text = "小猪 × 1      减速 1.5 m/s" },
            new { name = "GiftRow2", text = "小熊 × 3      减速 3.0 m/s" },
            new { name = "GiftRow3", text = "牛群 × 5      减速 5.0 m/s" },
            new { name = "GiftRow4", text = "大象 × 3      减速 8.0 m/s" },
            new { name = "GiftRow5", text = "暴力水豚 × 5  减速 15 m/s"  },
            new { name = "GiftRow6", text = "宇宙豚王 × 2  减速 30 m/s"  },
        };

        int updated = 0;
        foreach (var data in rowData)
        {
            var rowT = panel.transform.Find(data.name);
            if (rowT == null) { Debug.LogWarning($"[UpdateGiftRows] {data.name} not found"); continue; }

            // 激活
            rowT.gameObject.SetActive(true);

            // 更新 Text 内容
            var txt = rowT.GetComponent<Text>();
            if (txt != null)
            {
                txt.text  = data.text;
                txt.color = new Color(1f, 0.95f, 0.7f, 1f);   // 暖白/浅黄，易读
                txt.fontSize = 16;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleLeft;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow   = VerticalWrapMode.Overflow;
            }

            updated++;
            Debug.Log($"[UpdateGiftRows] ✅ {data.name} → '{data.text}'");
        }

        // GiftTitle 激活（可选：显示面板标题）
        var titleT = panel.transform.Find("GiftTitle");
        if (titleT != null)
        {
            titleT.gameObject.SetActive(true);
            var ttxt = titleT.GetComponent<Text>();
            if (ttxt != null)
            {
                ttxt.text = "礼物效果";
                ttxt.color = new Color(1f, 0.84f, 0f, 1f);   // 金色标题
                ttxt.fontSize = 18;
                ttxt.fontStyle = FontStyle.Bold;
                ttxt.alignment = TextAnchor.MiddleCenter;
                ttxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                ttxt.verticalOverflow   = VerticalWrapMode.Overflow;
            }
        }

        // GiftRow7 保持关闭（旧内容）
        var row7 = panel.transform.Find("GiftRow7");
        if (row7 != null) row7.gameObject.SetActive(false);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(panel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
#endif

        return $"✅ 已更新 {updated} 个 GiftRow，GiftTitle 已更新，GiftRow7 已隐藏。保存场景后生效。";
    }
}
