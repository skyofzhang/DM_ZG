using UnityEngine;
using UnityEditor;

public static class DiagnoseTrack
{
    [MenuItem("CapybaraDuel/Diagnose Track (Runtime)")]
    public static void Execute()
    {
        // 找到所有 TrackSegment(Clone)
        var allSeg = Object.FindObjectsOfType<Transform>();
        int found = 0;
        foreach (var t in allSeg)
        {
            if (!t.gameObject.name.StartsWith("TrackSegment")) continue;
            found++;
            if (found > 3) break; // 只看前3个

            Debug.Log($"=== TrackSegment: pos={t.position}, layer={t.gameObject.layer} ===");

            // 遍历所有子对象
            var children = t.GetComponentsInChildren<Transform>(true);
            foreach (var child in children)
            {
                var bc = child.GetComponent<BoxCollider>();
                var mc = child.GetComponent<MeshCollider>();
                var mr = child.GetComponent<MeshRenderer>();

                string info = $"  [{child.gameObject.name}] layer={child.gameObject.layer}";
                if (mr != null)
                    info += $" | MeshRenderer mat={(mr.sharedMaterial == null ? "NULL/Default" : mr.sharedMaterial.name)}";
                if (bc != null)
                    info += $" | BoxCollider size={bc.size} center={bc.center} worldTopY={child.position.y + (bc.center.y + bc.size.y * 0.5f) * child.lossyScale.y}";
                if (mc != null)
                    info += $" | MeshCollider convex={mc.convex}";

                Debug.Log(info);
            }
        }

        if (found == 0)
        {
            Debug.LogWarning("[Diagnose] 没找到 TrackSegment(Clone)，请在 Play Mode 中运行！");
        }

        // 也检查 Hero 的位置和速度
        var hero = Object.FindObjectOfType<HeroController>();
        if (hero != null)
        {
            var rb = hero.GetComponent<Rigidbody>();
            Debug.Log($"[Hero] pos={hero.transform.position}  vel={rb?.velocity}  isGrounded via Raycast={CheckGround(hero)}");
        }
    }

    private static bool CheckGround(HeroController hero)
    {
        return Physics.Raycast(
            hero.transform.position + Vector3.up * 0.05f,
            Vector3.down, 0.15f,
            LayerMask.GetMask("Default"));
    }
}
