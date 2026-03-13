using UnityEngine;
using UnityEngine.UI;

public class FixDifficultyPanel
{
    public static void Execute()
    {
        // 找到所有名为 DifficultySelectPanel 的 GameObject（包括 inactive）
        var allGOs = Resources.FindObjectsOfTypeAll<GameObject>();
        GameObject correctPanel = null;
        GameObject duplicatePanel = null;

        foreach (var go in allGOs)
        {
            if (go.name == "DifficultySelectPanel" && go.scene.IsValid())
            {
                if (go.GetComponent<DifficultySelectPanel>() != null)
                    correctPanel = go;
                else
                    duplicatePanel = go;
            }
        }

        if (duplicatePanel != null)
        {
            Object.DestroyImmediate(duplicatePanel);
            Debug.Log("[Fix] 已删除没有脚本的重复 DifficultySelectPanel");
        }
        else
        {
            Debug.Log("[Fix] 无重复 DifficultySelectPanel 需要删除");
        }

        if (correctPanel != null)
        {
            // 设为 inactive（等待连接后再显示）
            correctPanel.SetActive(false);
            Debug.Log($"[Fix] DifficultySelectPanel 已设为 inactive，按钮子对象数: {correctPanel.transform.childCount}");

            // 确认 UIManager 已连接
            var uiMgr = Object.FindObjectOfType<UIManager>();
            if (uiMgr != null)
                Debug.Log($"[Fix] UIManager.difficultySelectPanel = {uiMgr.GetType().GetField("difficultySelectPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(uiMgr)}");
        }
        else
        {
            Debug.LogWarning("[Fix] 未找到带 DifficultySelectPanel 脚本的面板！");
        }
    }
}
