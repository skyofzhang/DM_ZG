using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class DisableGoalReachedPanel
{
    public static void Execute()
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.scene.isLoaded && go.name == "GoalReachedPanel")
            {
                go.SetActive(false);
                EditorUtility.SetDirty(go);
                EditorSceneManager.MarkSceneDirty(go.scene);
                Debug.Log("[Disable] ✅ GoalReachedPanel 已禁用并保存");
                return;
            }
        }
        Debug.LogError("[Disable] GoalReachedPanel 未找到");
    }
}
