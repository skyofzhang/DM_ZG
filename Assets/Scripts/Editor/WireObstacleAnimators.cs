using UnityEngine;
using UnityEditor;

/// <summary>
/// 批量给6个障碍物预制体上的 ObstacleUnitController._animator 连线 Animator
/// </summary>
public class WireObstacleAnimators
{
    [MenuItem("CapybaraDuel/Wire Obstacle Animators")]
    public static void Execute()
    {
        string[] prefabPaths = new string[]
        {
            "Assets/Prefabs/Units/KpblUnit.prefab",
            "Assets/Prefabs/Units/GiftTiers/Gift2Unit.prefab",
            "Assets/Prefabs/Units/GiftTiers/Gift3Unit.prefab",
            "Assets/Prefabs/Units/GiftTiers/Gift4Unit.prefab",
            "Assets/Prefabs/Units/GiftTiers/Gift5Unit.prefab",
            "Assets/Prefabs/Units/GiftTiers/Gift6Unit.prefab",
        };

        int count = 0;
        foreach (var path in prefabPaths)
        {
            var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefabAsset == null)
            {
                Debug.LogWarning($"[WireAnimators] 找不到预制体: {path}");
                continue;
            }

            using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                var root = scope.prefabContentsRoot;
                var ctrl = root.GetComponent<ObstacleUnitController>();
                var anim = root.GetComponent<Animator>();

                if (ctrl == null)
                {
                    Debug.LogWarning($"[WireAnimators] {path} 上没有 ObstacleUnitController");
                    continue;
                }
                if (anim == null)
                {
                    Debug.LogWarning($"[WireAnimators] {path} 上没有 Animator");
                    continue;
                }

                var so = new SerializedObject(ctrl);
                var animProp = so.FindProperty("_animator");
                if (animProp == null)
                {
                    Debug.LogWarning($"[WireAnimators] {path} 找不到 _animator 属性");
                    continue;
                }

                animProp.objectReferenceValue = anim;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
                Debug.Log($"[WireAnimators] ✅ {System.IO.Path.GetFileNameWithoutExtension(path)} → _animator 已连线");
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[WireAnimators] 完成，共连线 {count} 个预制体");
    }
}
