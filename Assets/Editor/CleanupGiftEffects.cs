using UnityEngine;
using UnityEditor;
using CapybaraDuel.VFX;

public class CleanupGiftEffects
{
    [MenuItem("CapybaraDuel/Cleanup Gift Effects")]
    public static void Execute()
    {
        // 1. 删除 Canvas/GiftFlashLayer
        var canvas = GameObject.Find("Canvas");
        if (canvas != null)
        {
            var layer = canvas.transform.Find("GiftFlashLayer")?.gameObject;
            if (layer != null)
            {
                Object.DestroyImmediate(layer);
                Debug.Log("[Cleanup] ✅ 已删除 Canvas/GiftFlashLayer");
            }
        }

        // 2. 删除 [Managers] 上的 GiftEffectController
        var managers = GameObject.Find("[Managers]");
        if (managers != null)
        {
            var ctrl = managers.GetComponent<GiftEffectController>();
            if (ctrl != null)
            {
                Object.DestroyImmediate(ctrl);
                Debug.Log("[Cleanup] ✅ 已删除 [Managers]/GiftEffectController");
            }
        }

        // 3. 删除 Main Camera 上的 CameraShake
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            var shake = mainCam.GetComponent<CameraShake>();
            if (shake != null)
            {
                Object.DestroyImmediate(shake);
                Debug.Log("[Cleanup] ✅ 已删除 MainCamera/CameraShake");
            }
        }

        // 标记场景已修改
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[Cleanup] ✅ 场景清理完成");
    }
}
