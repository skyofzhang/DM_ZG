using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Video;
using CapybaraDuel.UI;

/// <summary>
/// 将 Assets/Art/GiftGifs/ 中的六个 WebM VideoClip
/// 自动赋给场景中 GiftAnimationUI.tierVideoClips[0..5]
/// </summary>
public class AssignVideoClips
{
    private static readonly string[] CLIP_PATHS = new string[]
    {
        "Assets/Art/GiftGifs/tier1-sp.webm",
        "Assets/Art/GiftGifs/tier2-sp.webm",
        "Assets/Art/GiftGifs/tier3-sp.webm",
        "Assets/Art/GiftGifs/tier4-sp.webm",
        "Assets/Art/GiftGifs/tier5-sp.webm",
        "Assets/Art/GiftGifs/tier6-sp.webm",
    };

    public static void Execute()
    {
        // ---- 1. 加载所有 VideoClip ----
        VideoClip[] clips = new VideoClip[CLIP_PATHS.Length];
        bool allOk = true;
        for (int i = 0; i < CLIP_PATHS.Length; i++)
        {
            clips[i] = AssetDatabase.LoadAssetAtPath<VideoClip>(CLIP_PATHS[i]);
            if (clips[i] == null)
            {
                Debug.LogError($"[AssignVideoClips] 找不到: {CLIP_PATHS[i]}");
                allOk = false;
            }
            else
            {
                Debug.Log($"[AssignVideoClips] ✅ tier{i + 1}: {clips[i].name}");
            }
        }
        if (!allOk) { Debug.LogError("[AssignVideoClips] ❌ 有文件缺失，请检查路径"); return; }

        // ---- 2. 查找场景中的 GiftAnimationUI ----
        GiftAnimationUI ui = Object.FindObjectOfType<GiftAnimationUI>(true);
        if (ui == null)
        {
            Debug.LogError("[AssignVideoClips] ❌ 找不到 GiftAnimationUI 组件");
            return;
        }
        Debug.Log($"[AssignVideoClips] 找到 GiftAnimationUI @ {ui.gameObject.name}");

        // ---- 3. SerializedObject 赋值 ----
        SerializedObject so = new SerializedObject(ui);
        SerializedProperty arr = so.FindProperty("tierVideoClips");
        if (arr == null)
        {
            Debug.LogError("[AssignVideoClips] ❌ 找不到属性 tierVideoClips");
            return;
        }

        arr.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        so.ApplyModifiedProperties();

        // ---- 4. 保存场景 ----
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[AssignVideoClips] ✅ 全部完成！6个 VideoClip 已赋值，场景已保存");
    }
}
