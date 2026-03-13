using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// 修复 TrackSegment Prefab 的两个问题：
///   1. 地形显示为粉色/紫色（自定义材质 shader 失效）
///   2. 英雄穿透地面（碰撞器设置或物理层矩阵问题）
/// 菜单：CapybaraDuel → Fix Track Prefab
/// </summary>
public static class FixTrackPrefab
{
    private const string PREFAB_PATH = "Assets/Prefabs/Track/TrackSegment.prefab";
    // ⚠️ 使用 Layer 0 (Default)，彻底绕过 Layer8↔Layer0 物理碰撞矩阵问题
    // Hero 在 Layer 0，Tile 也在 Layer 0 → 必然可碰撞
    // groundLayer Raycast 只需包含 Layer 0 即可检测落地
    private const int    TRACK_LAYER  = 0;
    private const float  TRACK_WIDTH  = 12f;
    private const float  SEGMENT_LEN  = 20f;

    [MenuItem("CapybaraDuel/Fix Track Prefab")]
    public static void Execute()
    {
        // ── 1. 确保目录 ───────────────────────────────────────────────
        if (!Directory.Exists("Assets/Prefabs/Track"))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Track");
            AssetDatabase.Refresh();
        }

        // ── 2. 重建 Prefab ────────────────────────────────────────────
        // 不赋值自定义材质：保留 Plane 默认材质，彻底解决粉色/紫色问题
        GameObject root = new GameObject("TrackSegment");
        root.layer = TRACK_LAYER;

        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Ground";
        plane.layer = TRACK_LAYER;
        plane.transform.SetParent(root.transform, false);
        plane.transform.localPosition = Vector3.zero;
        // Unity Plane 默认 10×10 单位 → 缩放到 12m × 20m
        plane.transform.localScale = new Vector3(TRACK_WIDTH / 10f, 1f, SEGMENT_LEN / 10f);

        // 移除 MeshCollider，改用更可靠的 BoxCollider
        var mc = plane.GetComponent<MeshCollider>();
        if (mc != null) Object.DestroyImmediate(mc);

        var bc = plane.AddComponent<BoxCollider>();
        // Unity Plane 网格在 local space 是 10×10 单位（-5 到 +5）
        // plane scale = (1.2, 1, 2) → world size = 12m × 20m
        // BoxCollider size 必须用 local space 的 10×10，不能用 1×1！
        // world: X = 10 * 1.2 = 12m，Z = 10 * 2 = 20m ✓
        // Unity Plane local space = 10×10 单位（-5到+5）
        // 英雄从 Y=0.5 落下，CapsuleCollider 底部在 hero.Y + 0 = hero.Y
        // 落地后 hero.Y ≈ 0（capsule 底部碰到 tile 顶面停下）
        // BoxCollider: 顶面 Y=0（对齐视觉地面），厚 0.5m 向下伸（防高速穿透）
        // center=(0, -0.25, 0) → top=0, bottom=-0.5
        bc.size   = new Vector3(10f, 0.5f, 10f);
        bc.center = new Vector3(0f, -0.25f, 0f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);
        AssetDatabase.Refresh();
        Debug.Log("[FixTrack] ✅ Prefab 已重建：默认材质（解决紫色），BoxCollider 厚度 0.1m，顶面 Y=0");

        // ── 3. 赋值给 TrackManager ─────────────────────────────────────
        var tmGo = GameObject.Find("[Managers]/TrackManager") ?? GameObject.Find("TrackManager");
        if (tmGo != null)
        {
            var tm = tmGo.GetComponent<TrackManager>();
            if (tm != null)
            {
                var so   = new SerializedObject(tm);
                var prop = so.FindProperty("trackSegmentPrefab");
                if (prop != null)
                {
                    prop.objectReferenceValue = prefab;
                    so.ApplyModifiedProperties();
                    Debug.Log("[FixTrack] ✅ TrackManager.trackSegmentPrefab 已赋值");
                }
            }
            else { Debug.LogWarning("[FixTrack] ⚠️ TrackManager 组件未找到"); }
        }
        else { Debug.LogWarning("[FixTrack] ⚠️ TrackManager GameObject 未找到，请手动赋值 prefab"); }

        // ── 4. 修复 HeroController.groundLayer 包含 Layer 8 ───────────
        var hero = Object.FindObjectOfType<HeroController>();
        if (hero != null)
        {
            var so   = new SerializedObject(hero);
            var prop = so.FindProperty("groundLayer");
            if (prop != null)
            {
                int old  = prop.intValue;
                int mask = 1; // 只需 Layer 0 (Default)，Tile 也在 Layer 0
                prop.intValue = mask;
                so.ApplyModifiedProperties();
                Debug.Log($"[FixTrack] ✅ HeroController.groundLayer: {old} → {mask}（Layer 0 Only，与 Tile 同层）");
            }
        }

        // ── 5. 诊断并修复 Hero 碰撞器 ─────────────────────────────────
        DiagnoseAndFixHeroCollider(hero);

        // ── 6. 物理层说明 ─────────────────────────────────────────────
        Debug.Log("[FixTrack] ℹ️  Tile 已改为 Layer 0 (Default)，与 Hero 同层，无需物理碰撞矩阵配置");

        // ── 7. 标记场景脏 ─────────────────────────────────────────────
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[FixTrack] ✅✅✅ 全部修复完成！Ctrl+S 保存场景后 ▶ Play Mode 测试。");
    }

    private static void DiagnoseAndFixHeroCollider(HeroController hero)
    {
        if (hero == null)
        {
            Debug.LogWarning("[FixTrack] 找不到 HeroController，跳过碰撞器诊断");
            return;
        }

        var rb   = hero.GetComponent<Rigidbody>();
        var cols = hero.GetComponents<Collider>();

        Debug.Log($"[FixTrack] 🔍 Hero GameObject: {hero.gameObject.name}  Layer={hero.gameObject.layer}");
        Debug.Log($"[FixTrack] 🔍 Rigidbody: isKinematic={rb?.isKinematic}  useGravity={rb?.useGravity}");
        Debug.Log($"[FixTrack] 🔍 Collider 共 {cols.Length} 个:");

        bool hasPhysical = false;
        foreach (var c in cols)
        {
            Debug.Log($"[FixTrack]    {c.GetType().Name}: isTrigger={c.isTrigger}  enabled={c.enabled}");
            if (!c.isTrigger && c.enabled) hasPhysical = true;
        }

        if (!hasPhysical)
        {
            Debug.LogWarning(
                "[FixTrack] ⚠️ Hero 所有 Collider 均为 Trigger 或已禁用！\n" +
                "           Rigidbody 无法与地面产生物理接触，英雄会穿透地面。\n" +
                "           正在自动添加 CapsuleCollider（非 Trigger）...");

            var cap = hero.gameObject.AddComponent<CapsuleCollider>();
            cap.height    = 1.8f;
            cap.radius    = 0.3f;
            cap.center    = new Vector3(0f, 0.9f, 0f);
            cap.isTrigger = false;
            Debug.Log("[FixTrack] ✅ 已添加 CapsuleCollider：height=1.8, radius=0.3, center=(0,0.9,0)");
        }
        else
        {
            Debug.Log("[FixTrack] ✅ Hero 有物理碰撞器，碰撞器设置正常");

            // 额外检查：Rigidbody 是否 kinematic
            if (rb != null && rb.isKinematic)
            {
                Debug.LogWarning("[FixTrack] ⚠️ Rigidbody.isKinematic=true！动力学刚体不受重力影响，" +
                                 "请在 Inspector 中取消勾选 Is Kinematic。");
            }
            if (rb != null && !rb.useGravity)
            {
                Debug.LogWarning("[FixTrack] ⚠️ Rigidbody.useGravity=false！重力未启用，" +
                                 "请在 Inspector 中勾选 Use Gravity。");
            }
        }
    }
}
