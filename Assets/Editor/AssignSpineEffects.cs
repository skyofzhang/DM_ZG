using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using CapybaraDuel.UI;
using Spine.Unity;

/// <summary>
/// 将 Assets/Art/SpineEffects/ 中的六个 SkeletonDataAsset
/// 自动赋给场景中 GiftAnimationUI.tierSkeletonData[0..5]
/// </summary>
public class AssignSpineEffects
{
    // Tier 1~6 对应的 SkeletonDataAsset 路径
    private static readonly string[] ASSET_PATHS = new string[]
    {
        "Assets/Art/SpineEffects/40001_SkeletonData.asset",           // tier1 星光彩色粒子
        "Assets/Art/SpineEffects/10051_os_SkeletonData.asset",        // tier2 光圈
        "Assets/Art/SpineEffects/10035_os_SkeletonData.asset",        // tier3 水晶发光速线
        "Assets/Art/SpineEffects/1010100101_os_SkeletonData.asset",   // tier4 冰刃地裂
        "Assets/Art/SpineEffects/4050300101_os_SkeletonData.asset",   // tier5 火焰爆炸气浪
        "Assets/Art/SpineEffects/10056_os_SkeletonData.asset",        // tier6 抽卡召唤
    };

    public static void Execute()
    {
        // ---- 1. 加载所有 SkeletonDataAsset ----
        SkeletonDataAsset[] assets = new SkeletonDataAsset[ASSET_PATHS.Length];
        bool allOk = true;
        for (int i = 0; i < ASSET_PATHS.Length; i++)
        {
            assets[i] = AssetDatabase.LoadAssetAtPath<SkeletonDataAsset>(ASSET_PATHS[i]);
            if (assets[i] == null)
            {
                Debug.LogError($"[AssignSpineEffects] 找不到资产: {ASSET_PATHS[i]}");
                allOk = false;
            }
            else
            {
                Debug.Log($"[AssignSpineEffects] ✅ tier{i + 1}: {assets[i].name}");
            }
        }
        if (!allOk)
        {
            Debug.LogError("[AssignSpineEffects] ❌ 有资产缺失，请检查路径后重试");
            return;
        }

        // ---- 2. 查找场景中的 GiftAnimationUI ----
        GiftAnimationUI ui = Object.FindObjectOfType<GiftAnimationUI>(true);
        if (ui == null)
        {
            Debug.LogError("[AssignSpineEffects] ❌ 场景中找不到 GiftAnimationUI 组件，请先激活包含该组件的 GameObject");
            return;
        }
        Debug.Log($"[AssignSpineEffects] 找到 GiftAnimationUI @ {ui.gameObject.name}");

        // ---- 3. 通过 SerializedObject 赋值（确保 Undo/Dirty 正确） ----
        SerializedObject so = new SerializedObject(ui);
        SerializedProperty arrProp = so.FindProperty("tierSkeletonData");
        if (arrProp == null)
        {
            Debug.LogError("[AssignSpineEffects] ❌ 找不到属性 tierSkeletonData，请确认字段名拼写正确");
            return;
        }

        arrProp.arraySize = assets.Length;
        for (int i = 0; i < assets.Length; i++)
        {
            arrProp.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
        }
        so.ApplyModifiedProperties();

        // ---- 4. 标记场景已修改并保存 ----
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[AssignSpineEffects] ✅ 全部完成！tier1~tier6 SkeletonDataAsset 已赋值，场景已保存");
    }
}
