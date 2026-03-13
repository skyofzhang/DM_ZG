using UnityEngine;
using UnityEditor;
using CapybaraDuel.Core;

public class UpdateHttpUrl
{
    public static void Execute()
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.isLoaded) continue;
            var nm = go.GetComponent<NetworkManager>();
            if (nm != null)
            {
                string oldHttp = nm.httpUrl;
                nm.httpUrl = "https://kpbl2.jiuqian2025.com";
                EditorUtility.SetDirty(go);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
                Debug.Log($"[UpdateHttpUrl] NetworkManager.httpUrl: '{oldHttp}' → 'https://kpbl2.jiuqian2025.com'");
                return;
            }
        }
        Debug.LogWarning("[UpdateHttpUrl] NetworkManager not found in scene");
    }
}
