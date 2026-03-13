using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class RestoreOldUI
{
    [MenuItem("CapybaraDuel/Restore Old UI Objects")]
    public static void Execute()
    {
        string[] targets = {
            "LeftPlayerList",
            "RightPlayerList",
            "WinStreakLeftBg",
            "WinStreakLeft",
            "WinStreakRightBg",
            "WinStreakRight",
        };

        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogError("[RestoreOldUI] Canvas not found"); return; }
        var gameUIPanel = canvas.transform.Find("GameUIPanel");
        if (gameUIPanel == null) { Debug.LogError("[RestoreOldUI] GameUIPanel not found"); return; }

        int count = 0;
        foreach (var name in targets)
        {
            var t = gameUIPanel.Find(name);
            if (t == null)
            {
                // 包含非激活对象
                foreach (Transform child in gameUIPanel)
                {
                    if (child.name == name) { t = child; break; }
                }
            }
            if (t != null)
            {
                Undo.RecordObject(t.gameObject, "Restore Old UI");
                t.gameObject.SetActive(true);
                Debug.Log($"[RestoreOldUI] 已重新启用: {name}");
                count++;
            }
            else
            {
                Debug.LogWarning($"[RestoreOldUI] 未找到: {name}");
            }
        }

        EditorSceneManager.MarkAllScenesDirty();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"[RestoreOldUI] ✅ 已重新启用 {count} 个对象，场景已保存");
    }
}
