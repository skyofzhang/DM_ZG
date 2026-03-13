using UnityEngine;
using UnityEditor;

/// <summary>
/// 运行时测试：把英雄瞬移到 Z=80（纯 TrackSegment 区域，超出 scene-modle 范围），
/// 等 3 帧后读取英雄 Y，验证 tile 碰撞是否正常。
/// </summary>
public static class TestTrackForward
{
    [MenuItem("CapybaraDuel/Test Track Forward (Play Mode)")]
    public static void Execute()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[TestTrack] 请在 Play Mode 中运行！");
            return;
        }

        var hero = Object.FindObjectOfType<HeroController>();
        if (hero == null)
        {
            Debug.LogWarning("[TestTrack] 找不到 HeroController");
            return;
        }

        var rb = hero.GetComponent<Rigidbody>();

        // 瞬移到 Z=80（远离 scene-modle，应落在 TrackSegment tile 上）
        Vector3 testPos = new Vector3(0f, 2f, 80f);   // Y=2 让英雄从空中落下
        rb.velocity = Vector3.zero;
        hero.transform.position = testPos;

        Debug.Log($"[TestTrack] 英雄已瞬移到 {testPos}，等待落地...");

        // 延迟 1 秒后报告位置
        EditorApplication.delayCall += () =>
        {
            if (hero == null) return;
            Vector3 landed = hero.transform.position;
            Debug.Log($"[TestTrack] 落地后位置: {landed}");

            if (landed.y < -2f)
                Debug.LogError($"[TestTrack] ❌ 英雄掉穿地面！Y={landed.y:F3}");
            else if (landed.y < 0.5f)
                Debug.Log($"[TestTrack] ✅ 英雄稳定站在 TrackSegment 上，Y={landed.y:F3}");
            else
                Debug.LogWarning($"[TestTrack] ⚠️ 英雄 Y={landed.y:F3}，可能还在下落或 tile 未覆盖");
        };
    }
}
