using UnityEngine;
using UnityEditor;
using CapybaraDuel.VFX;

public class AddCameraShake
{
    public static void Execute()
    {
        var mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogError("[AddCameraShake] 找不到 Main Camera（确认相机 Tag=MainCamera）");
            return;
        }

        if (mainCam.GetComponent<CameraShake>() == null)
        {
            mainCam.gameObject.AddComponent<CameraShake>();
            Debug.Log("[AddCameraShake] ✅ CameraShake 已添加到 Main Camera: " + mainCam.gameObject.name);
        }
        else
        {
            Debug.Log("[AddCameraShake] CameraShake 已存在，无需重复添加");
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[AddCameraShake] ✅ 完成，请 Ctrl+S 保存场景");
    }
}
