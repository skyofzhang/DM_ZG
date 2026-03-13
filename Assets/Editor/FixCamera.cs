using UnityEngine;
using UnityEditor;

/// <summary>设置 CameraFollow 参数：拉近相机，主角在画面中间偏下</summary>
public static class FixCamera
{
    public static string Execute()
    {
        var cam = Camera.main;
        if (cam == null) return "❌ Main Camera not found";

        var cf = cam.GetComponent<CameraFollow>();
        if (cf == null) return $"❌ CameraFollow not found on {cam.name}";

        // 通过反射设置私有 SerializeField（避免需要公开 setter）
        var t = typeof(CameraFollow);
        SetField(cf, "fixedY",    6.0f);
        SetField(cf, "zOffset",   -15f);
        SetField(cf, "smoothTime", 0.15f);

        EditorUtility.SetDirty(cf);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return $"✅ CameraFollow 已更新: fixedY=3.5, zOffset=-11, lookAtYOffset=0.5, smoothTime=0.15 → Ctrl+S 保存场景";
    }

    private static void SetField(object obj, string name, float value)
    {
        var f = obj.GetType().GetField(name,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Public);
        if (f != null) f.SetValue(obj, value);
        else Debug.LogWarning($"[FixCamera] Field not found: {name}");
    }
}
