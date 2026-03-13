using UnityEngine;
using UnityEditor;

/// <summary>诊断 Hero 移动状态（Play Mode 下运行）</summary>
public class DiagHeroMovement
{
    public static void Execute()
    {
        var hero = GameObject.Find("Hero");
        if (hero == null) { Debug.Log("[DiagHero] Hero not found"); return; }

        var hc   = hero.GetComponent<HeroController>();
        var rb   = hero.GetComponent<Rigidbody>();
        var gm   = GameManager.Instance;

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Hero Movement Diag ===");
        sb.AppendLine($"Hero world pos: {hero.transform.position}");
        sb.AppendLine($"Hero layer: {hero.layer} ({LayerMask.LayerToName(hero.layer)})");

        if (rb != null)
        {
            sb.AppendLine($"Rigidbody velocity: {rb.velocity}  (speed={rb.velocity.magnitude:F2})");
            sb.AppendLine($"Rigidbody isKinematic: {rb.isKinematic}  useGravity: {rb.useGravity}");
            sb.AppendLine($"Rigidbody constraints: {rb.constraints}");
        }
        else sb.AppendLine("Rigidbody: NULL");

        if (hc != null)
        {
            sb.AppendLine($"HeroController enabled: {hc.enabled}");
            sb.AppendLine($"TotalDistance: {hc.TotalDistance:F2}m");
            sb.AppendLine($"ForwardSpeedPositive: {hc.ForwardSpeedPositive:F2}");
        }
        else sb.AppendLine("HeroController: NULL");

        if (gm != null)
        {
            sb.AppendLine($"GameManager state: {gm.CurrentState}");
            sb.AppendLine($"GameManager.IsRunning: {gm.IsRunning}");
        }
        else sb.AppendLine("GameManager: NULL");

        // 检查 groundLayer（通过反射，因为是私有字段）
        if (hc != null)
        {
            var field = typeof(HeroController).GetField("groundLayer",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null)
            {
                var groundLayer = (LayerMask)field.GetValue(hc);
                sb.AppendLine($"groundLayer mask: {groundLayer.value} (binary: {System.Convert.ToString(groundLayer.value, 2)})");
            }

            // 检查 _spawnPosition
            var spawnField = typeof(HeroController).GetField("_spawnPosition",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (spawnField != null)
                sb.AppendLine($"_spawnPosition: {spawnField.GetValue(hc)}");
        }

        // 检查地面碰撞器
        var cols = hero.GetComponents<Collider>();
        sb.AppendLine($"Colliders on Hero: {cols.Length}");
        foreach (var c in cols)
            sb.AppendLine($"  {c.GetType().Name} isTrigger={c.isTrigger} enabled={c.enabled}");

        // Raycast 向下检测地面
        if (rb != null)
        {
            bool hit = Physics.Raycast(hero.transform.position + Vector3.up * 0.05f, Vector3.down, out var hitInfo, 2f);
            sb.AppendLine($"Raycast down 2m: hit={hit} {(hit ? $"obj={hitInfo.collider.gameObject.name} layer={hitInfo.collider.gameObject.layer} dist={hitInfo.distance:F3}" : "")}");
        }

        Debug.Log(sb.ToString());
    }
}
