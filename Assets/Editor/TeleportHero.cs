using UnityEngine;
using UnityEditor;

public static class TeleportHero
{
    public static void Execute()
    {
        var hero = Object.FindObjectOfType<HeroController>();
        if (hero == null) { Debug.LogWarning("No HeroController"); return; }

        var rb = hero.GetComponent<Rigidbody>();
        if (rb != null) rb.velocity = Vector3.zero;

        hero.transform.position = new Vector3(0f, 2f, 80f);
        Debug.Log($"[Teleport] 英雄已移至 (0, 2, 80)，当前位置={hero.transform.position}");
    }
}
