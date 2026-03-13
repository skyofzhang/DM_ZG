using UnityEngine;

public class TempActivateSettlement
{
    public static void Execute()
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "SettlementPanel" && go.scene.isLoaded)
            {
                go.SetActive(true);
                Debug.Log("[Temp] SettlementPanel activated for preview");
                return;
            }
        }
        Debug.LogError("[Temp] SettlementPanel not found");
    }
}
