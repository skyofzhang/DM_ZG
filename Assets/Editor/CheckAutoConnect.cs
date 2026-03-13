using UnityEngine;
using UnityEditor;

public class CheckAutoConnect
{
    public static void Execute()
    {
        // Check GameControlUI.autoConnectOnStart in scene
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.isLoaded) continue;
            var gcui = go.GetComponent<CapybaraDuel.UI.GameControlUI>();
            if (gcui != null)
            {
                Debug.Log($"[Check] GameControlUI on '{go.name}': autoConnectOnStart={gcui.autoConnectOnStart}, autoStartDifficulty='{gcui.autoStartDifficulty}'");
                if (gcui.autoConnectOnStart)
                {
                    gcui.autoConnectOnStart = false;
                    EditorUtility.SetDirty(go);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
                    Debug.Log($"[Check] ✅ 已将 autoConnectOnStart 设为 false 并保存");
                }
                else
                {
                    Debug.Log($"[Check] ✅ autoConnectOnStart 已经是 false，无需修改");
                }
            }
        }

        // Check LoadingScreenUI active state in scene
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.isLoaded) continue;
            var lsui = go.GetComponent<CapybaraDuel.UI.LoadingScreenUI>();
            if (lsui != null)
            {
                Debug.Log($"[Check] LoadingScreenUI on '{go.name}': activeSelf={go.activeSelf}, activeInHierarchy={go.activeInHierarchy}");
            }
        }

        // Check NetworkManager.douyinToken in scene
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!go.scene.isLoaded) continue;
            var nm = go.GetComponent<CapybaraDuel.Core.NetworkManager>();
            if (nm != null)
            {
                Debug.Log($"[Check] NetworkManager on '{go.name}': serverUrl={nm.serverUrl}, douyinToken='{nm.douyinToken}'");
            }
        }
    }
}
