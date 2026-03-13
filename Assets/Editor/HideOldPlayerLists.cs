using UnityEngine;
using UnityEditor;

/// <summary>
/// 禁用旧版拔河游戏遗留的左右玩家列表（LeftPlayerList / RightPlayerList）
/// 这两个是旧拔河设计的 UI，新版跑酷不需要，禁用掉以免遮挡游戏视图
/// </summary>
public class HideOldPlayerLists
{
    [MenuItem("CapybaraDuel/Hide Old Player Lists")]
    public static void Execute()
    {
        int count = 0;

        string[] targets = {
            "Canvas/GameUIPanel/LeftPlayerList",
            "Canvas/GameUIPanel/RightPlayerList",
        };

        foreach (var path in targets)
        {
            var go = GameObject.Find(path);
            if (go == null)
            {
                // 用 Transform.Find 方式搜索
                var canvas = GameObject.Find("Canvas");
                if (canvas != null)
                {
                    var t = canvas.transform.Find("GameUIPanel/" + System.IO.Path.GetFileName(path));
                    if (t != null) go = t.gameObject;
                }
            }

            if (go != null)
            {
                Undo.RecordObject(go, "Hide Old Player List");
                go.SetActive(false);
                Debug.Log($"[HideOldPlayerLists] 已禁用: {go.name}");
                count++;
            }
            else
            {
                Debug.LogWarning($"[HideOldPlayerLists] 未找到: {path}");
            }
        }

        // 同时禁用 WinStreakLeft/Right（拔河连胜显示，跑酷无用）
        string[] winStreaks = {
            "Canvas/GameUIPanel/WinStreakLeftBg",
            "Canvas/GameUIPanel/WinStreakLeft",
            "Canvas/GameUIPanel/WinStreakRightBg",
            "Canvas/GameUIPanel/WinStreakRight",
        };
        foreach (var path in winStreaks)
        {
            var canvas = GameObject.Find("Canvas");
            if (canvas == null) break;
            var name = path.Replace("Canvas/GameUIPanel/", "");
            var t = canvas.transform.Find("GameUIPanel/" + name);
            if (t != null)
            {
                Undo.RecordObject(t.gameObject, "Hide WinStreak");
                t.gameObject.SetActive(false);
                Debug.Log($"[HideOldPlayerLists] 已禁用: {t.name}");
                count++;
            }
        }

        if (count > 0)
        {
            EditorUtility.SetDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()
                .GetRootGameObjects()[0].transform.root.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[HideOldPlayerLists] ✅ 共禁用 {count} 个旧UI对象，场景已保存");
        }
        else
        {
            Debug.LogWarning("[HideOldPlayerLists] 未找到任何目标对象");
        }
    }
}
