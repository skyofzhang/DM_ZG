using UnityEditor;
using UnityEngine;

public class CheckResolution
{
    public static void Execute()
    {
        Debug.Log($"[Resolution] defaultScreenWidth={PlayerSettings.defaultScreenWidth}  defaultScreenHeight={PlayerSettings.defaultScreenHeight}");
        Debug.Log($"[Resolution] fullscreen={PlayerSettings.fullScreenMode}  resizable={PlayerSettings.resizableWindow}");
        Debug.Log($"[Resolution] runInBackground={PlayerSettings.runInBackground}");
    }
}
