using UnityEditor;
using UnityEngine;

/// <summary>
/// 将 CameraFollow 的 zOffset 和 fixedY 更新到新值（摄像机后移避免礼物特效遮挡）
/// </summary>
public class OptimizeCamera
{
    public static void Execute()
    {
        // 查找挂有 CameraFollow 的摄像机（兼容不同命名）
        var cf = Object.FindObjectOfType<CameraFollow>();
        if (cf == null)
        {
            Debug.LogError("[OptimizeCamera] ❌ 场景中未找到 CameraFollow 组件");
            return;
        }

        var so = new SerializedObject(cf);
        var propZ = so.FindProperty("zOffset");
        var propY = so.FindProperty("fixedY");

        if (propZ == null || propY == null)
        {
            Debug.LogError("[OptimizeCamera] ❌ 找不到 zOffset 或 fixedY 属性，请检查字段名");
            return;
        }

        float oldZ = propZ.floatValue;
        float oldY = propY.floatValue;

        propZ.floatValue = -16f;
        propY.floatValue = 6f;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(cf.gameObject);
        Debug.Log($"[OptimizeCamera] ✅ CameraFollow 已更新：zOffset {oldZ} → -16，fixedY {oldY} → 6");
    }
}
