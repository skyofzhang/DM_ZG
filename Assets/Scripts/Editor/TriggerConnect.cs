using UnityEngine;
using UnityEngine.UI;

public class TriggerConnect
{
    public static void Execute()
    {
        // 直接调用 GameManager.ConnectToServer()
        var gm = GameManager.Instance;
        if (gm == null) { Debug.LogError("[TriggerConnect] GameManager.Instance is null!"); return; }

        gm.ConnectToServer();
        Debug.Log("[TriggerConnect] ConnectToServer() called");
    }
}
