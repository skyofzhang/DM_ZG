using UnityEngine;
using UnityEditor;

/// <summary>
/// 一键创建 TrackSegment prefab 并赋值给场景中的 TrackManager。
/// 菜单：CapybaraDuel → Setup Track Segment
///
/// 生成的 prefab：
///   - Plane（宽 12m × 长 20m，与 TRACK_HALF_WIDTH=5.5 匹配）
///   - MeshCollider（Convex，用于 Rigidbody 落地检测）
///   - Layer = 8（TrackLayer，与 HeroController groundLayer 一致）
///   - 灰色材质
/// </summary>
public static class SetupTrackSegment
{
    private const string PREFAB_PATH = "Assets/Prefabs/Track/TrackSegment.prefab";
    private const float SEGMENT_LENGTH = 20f;   // Z 方向长度
    private const float TRACK_WIDTH   = 12f;    // X 方向宽度（TRACK_HALF_WIDTH×2）
    private const int   TRACK_LAYER   = 8;      // TrackLayer

    [MenuItem("CapybaraDuel/Setup Track Segment")]
    public static void Execute()
    {
        // ── 1. 创建或保证目录存在 ─────────────────────────────────────
        if (!System.IO.Directory.Exists("Assets/Prefabs/Track"))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Track");
            AssetDatabase.Refresh();
        }

        // ── 2. 创建材质（仅一次） ─────────────────────────────────────
        const string MAT_PATH = "Assets/Prefabs/Track/TrackMat.mat";
        if (!System.IO.File.Exists(MAT_PATH))
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.55f, 0.55f, 0.55f); // 混凝土灰
            AssetDatabase.CreateAsset(mat, MAT_PATH);
            Debug.Log("[SetupTrack] ✅ 材质已创建：" + MAT_PATH);
        }
        var trackMat = AssetDatabase.LoadAssetAtPath<Material>(MAT_PATH);

        // ── 3. 在场景中构造 prefab 源对象 ────────────────────────────
        GameObject root = new GameObject("TrackSegment");
        root.layer = TRACK_LAYER;

        // Unity 默认 Plane = 10×10 单位，scale 到 TRACK_WIDTH × SEGMENT_LENGTH
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Ground";
        plane.layer = TRACK_LAYER;
        plane.transform.SetParent(root.transform);
        plane.transform.localPosition = Vector3.zero;
        plane.transform.localScale = new Vector3(TRACK_WIDTH / 10f, 1f, SEGMENT_LENGTH / 10f);

        // 赋材质
        var mr = plane.GetComponent<MeshRenderer>();
        if (mr != null && trackMat != null)
            mr.sharedMaterial = trackMat;

        // MeshCollider（默认 Plane 已带 MeshCollider）
        // 确保 layer 正确
        var mc = plane.GetComponent<MeshCollider>();
        if (mc == null) plane.AddComponent<MeshCollider>();

        // 去掉自动添加的 Plane Collider，改用 BoxCollider（更高效）
        Object.DestroyImmediate(mc);
        var bc = plane.AddComponent<BoxCollider>();
        bc.size   = new Vector3(1f, 0.02f, 1f);   // 在 plane 自身 local space，薄板
        bc.center = new Vector3(0f, 0f, 0f);

        // ── 4. 保存为 prefab ──────────────────────────────────────────
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        Object.DestroyImmediate(root);  // 清理场景中的临时对象
        AssetDatabase.Refresh();
        Debug.Log("[SetupTrack] ✅ Prefab 已保存：" + PREFAB_PATH);

        // ── 5. 把 prefab 赋值给 TrackManager ─────────────────────────
        var trackManagerGo = GameObject.Find("[Managers]/TrackManager");
        if (trackManagerGo == null) trackManagerGo = GameObject.Find("TrackManager");
        if (trackManagerGo != null)
        {
            var tm = trackManagerGo.GetComponent<TrackManager>();
            if (tm != null)
            {
                var so   = new SerializedObject(tm);
                var prop = so.FindProperty("trackSegmentPrefab");
                if (prop != null)
                {
                    prop.objectReferenceValue = prefab;
                    so.ApplyModifiedProperties();
                    Debug.Log("[SetupTrack] ✅ TrackManager.trackSegmentPrefab 已赋值");
                }
            }
            else
            {
                Debug.LogWarning("[SetupTrack] 找不到 TrackManager 组件");
            }
        }
        else
        {
            Debug.LogWarning("[SetupTrack] 找不到 TrackManager GameObject");
        }

        // ── 6. 隐藏旧版静态地形（scene-modle）─────────────────────────
        // 保留整个 [Scene]/scene-modle 的活动状态，仅禁用中间的 Terrain
        // 两端平台（美术标注的起始/终点）由用户决定是否保留
        var terrain = GameObject.Find("[Scene]/Terrain");
        if (terrain != null && terrain.activeSelf)
        {
            terrain.SetActive(false);
            Debug.Log("[SetupTrack] ✅ [Scene]/Terrain 已隐藏（由 TrackManager 动态地块替代）");
        }

        // ── 7. 标记场景脏 ────────────────────────────────────────────
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("[SetupTrack] ✅ 完成！请 Ctrl+S 保存场景后进入 Play Mode 测试。");
        EditorUtility.DisplayDialog("Track Setup 完成",
            "TrackSegment prefab 已创建并赋值给 TrackManager。\n\n" +
            "请 Ctrl+S 保存场景后进入 Play Mode 即可看到动态地块滚动。\n\n" +
            "如需调整地块外观，修改 Assets/Prefabs/Track/TrackSegment.prefab 即可。",
            "确定");
    }
}
