using UnityEngine;

public class DiagHero
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();

        GameObject hero = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == "Hero" && go.scene.IsValid()) { hero = go; break; }

        if (hero == null) { return "Hero not found"; }

        var rb = hero.GetComponent<Rigidbody>();
        if (rb != null)
        {
            sb.AppendLine($"Rigidbody constraints: {rb.constraints}");
            sb.AppendLine($"  FreezePositionX={rb.constraints.HasFlag(RigidbodyConstraints.FreezePositionX)}");
            sb.AppendLine($"  FreezePositionY={rb.constraints.HasFlag(RigidbodyConstraints.FreezePositionY)}");
            sb.AppendLine($"  FreezePositionZ={rb.constraints.HasFlag(RigidbodyConstraints.FreezePositionZ)}");
            sb.AppendLine($"  FreezeRotationX={rb.constraints.HasFlag(RigidbodyConstraints.FreezeRotationX)}");
            sb.AppendLine($"  FreezeRotationY={rb.constraints.HasFlag(RigidbodyConstraints.FreezeRotationY)}");
            sb.AppendLine($"  FreezeRotationZ={rb.constraints.HasFlag(RigidbodyConstraints.FreezeRotationZ)}");
            sb.AppendLine($"isKinematic={rb.isKinematic}, drag={rb.drag}");
        }

        // Check GameManager
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm != null)
            sb.AppendLine($"GameManager.CurrentState={gm.CurrentState}, IsRunning={gm.IsRunning}");
        else
            sb.AppendLine("GameManager not found (Edit Mode, expected)");

        // Check if HeroController is enabled
        var hc = hero.GetComponent<HeroController>();
        sb.AppendLine($"HeroController enabled={hc?.enabled}, hero active={hero.activeSelf}");

        // Check TrackManager
        var tm = Object.FindObjectOfType<TrackManager>();
        sb.AppendLine($"TrackManager found={tm != null}, enabled={tm?.enabled}");

        Debug.Log("[DiagHero] " + sb);
        return sb.ToString();
    }
}
