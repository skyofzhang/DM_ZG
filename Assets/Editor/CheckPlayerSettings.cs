using UnityEditor;
using UnityEngine;

public class CheckPlayerSettings
{
    public static void Execute()
    {
        Debug.Log($"[PlayerSettings] companyName={PlayerSettings.companyName}");
        Debug.Log($"[PlayerSettings] productName={PlayerSettings.productName}");
    }
}
