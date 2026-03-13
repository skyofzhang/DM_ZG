using UnityEngine;
using UnityEditor;

public class CheckObstacleManager
{
    [MenuItem("CapybaraDuel/Check ObstacleManager Prefabs")]
    public static void Execute()
    {
        // 找场景中的 ObstacleManager
        var om = Object.FindObjectOfType<ObstacleManager>();
        if (om == null)
        {
            Debug.Log("[Check] ObstacleManager not found in scene");
            return;
        }

        var so = new SerializedObject(om);
        var tierPrefabsProp = so.FindProperty("tierPrefabs");

        if (tierPrefabsProp == null)
        {
            Debug.Log("[Check] tierPrefabs property not found");
            return;
        }

        int size = tierPrefabsProp.arraySize;
        Debug.Log($"[Check] tierPrefabs.Length = {size}");
        for (int i = 0; i < size; i++)
        {
            var elem = tierPrefabsProp.GetArrayElementAtIndex(i);
            var go = elem.objectReferenceValue;
            Debug.Log($"[Check]   tierPrefabs[{i}] (tier{i+1}) = {(go != null ? go.name : "NULL")}");
        }

        // 同时检查 trackRoot
        var trackRootProp = so.FindProperty("trackRoot");
        var trackRoot = trackRootProp?.objectReferenceValue;
        Debug.Log($"[Check] trackRoot = {(trackRoot != null ? trackRoot.name : "NULL")}");

        // 检查 GiftTiers 目录下有哪些 prefab
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Units/GiftTiers" });
        Debug.Log($"[Check] GiftTiers prefabs found: {guids.Length}");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            Debug.Log($"[Check]   {path}");
        }
    }
}
