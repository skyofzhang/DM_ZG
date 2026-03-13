using System.Collections.Generic;
using UnityEngine;
using CapybaraDuel.Core;

/// <summary>
/// 无限跑道地块管理：
/// 地块固定在世界空间，英雄向前跑时将身后的地块搬到前方，
/// 实现无缝无限地面。
///
/// 终点地块 (trackSegmentEndPrefab) 单独管理，不参与回收池，
/// 在收到第一个 run_update 后定位到目标距离处。
/// </summary>
public class TrackManager : MonoBehaviour
{
    public static TrackManager Instance { get; private set; }

    [Header("地块配置")]
    [SerializeField] private GameObject trackSegmentPrefab;    // 普通无限地块
    [SerializeField] private GameObject trackSegmentEndPrefab; // 终点专用地块
    [SerializeField] private float segmentLength = 20f;
    [SerializeField] private int segmentsAhead = 8;            // 英雄前方保留地块数
    [SerializeField] private int segmentsBehind = 2;           // 英雄后方缓冲地块数

    private List<GameObject> _segments = new List<GameObject>();
    private GameObject _endSegment;       // 终点地块实例（不加入回收池）
    private float _endWorldZ = float.MaxValue; // 终点地块的世界 Z 坐标
    private bool _endSegmentPlaced = false;    // 本局是否已放置终点地块

    private HeroController _hero;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _hero = FindObjectOfType<HeroController>();
        SpawnInitialSegments();

        GameManager.OnRunUpdate += HandleRunUpdate;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += HandleStateChanged;
    }

    private void OnDestroy()
    {
        GameManager.OnRunUpdate -= HandleRunUpdate;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
        Instance = null;
    }

    // ==================== 初始化 ====================

    private void SpawnInitialSegments()
    {
        if (trackSegmentPrefab == null)
        {
            Debug.LogWarning("[TrackManager] trackSegmentPrefab 未赋值！");
            return;
        }

        float heroZ = _hero != null ? _hero.transform.position.z : 0f;

        for (int i = -segmentsBehind; i < segmentsAhead; i++)
        {
            float z = heroZ + i * segmentLength;
            var seg = Instantiate(trackSegmentPrefab, transform);
            seg.transform.position = new Vector3(0f, 0f, z);
            _segments.Add(seg);
        }

        // 预实例化终点地块（初始隐藏，等 run_update 给出目标距离后激活）
        if (trackSegmentEndPrefab != null)
        {
            _endSegment = Instantiate(trackSegmentEndPrefab, transform);
            _endSegment.SetActive(false);
        }

        Debug.Log($"[TrackManager] 初始化 {_segments.Count} 块普通地面，segmentLength={segmentLength}，终点地块: {(trackSegmentEndPrefab != null ? "✓" : "未赋值")}");
    }

    // ==================== 事件处理 ====================

    /// <summary>
    /// 收到 run_update 时定位终点地块（每局只执行一次）。
    /// 位置 = 出生点Z + 目标距离（固定基准，不受物理延迟影响）
    /// </summary>
    private void HandleRunUpdate(RunUpdateData data)
    {
        if (data == null || data.targetDistance <= 0f) return;
        if (_endSegment == null || _endSegmentPlaced) return;

        // 用出生点Z作为基准，避免 MovePosition 物理延迟导致读到旧位置
        float spawnZ = _hero != null ? _hero.SpawnPositionZ : 0f;

        // 终点地块世界 Z = 出生点Z + 目标距离
        float rawEndZ = spawnZ + data.targetDistance;

        // 对齐到最近的地块边界（避免缝隙）
        _endWorldZ = Mathf.Round(rawEndZ / segmentLength) * segmentLength;

        _endSegment.transform.position = new Vector3(0f, 0f, _endWorldZ);
        _endSegment.SetActive(true);
        _endSegmentPlaced = true;

        // 将已在终点位置的普通地块移走，防止重叠
        PushOverlappingSegments();

        Debug.Log($"[TrackManager] 终点地块定位 Z={_endWorldZ:F1}m (target={data.targetDistance:F0}m, spawnZ={spawnZ:F1})");
    }

    /// <summary>
    /// 状态变化时管理终点地块生命周期
    /// </summary>
    private void HandleStateChanged(GameManager.GameState oldState, GameManager.GameState newState)
    {
        switch (newState)
        {
            case GameManager.GameState.Running:
                // 新局开始，重置标志等待 run_update 定位
                _endSegmentPlaced = false;
                _endWorldZ = float.MaxValue;
                if (_endSegment != null) _endSegment.SetActive(false);
                break;

            case GameManager.GameState.Idle:
            case GameManager.GameState.Settlement:
                // 结算/重置时隐藏终点地块
                if (_endSegment != null) _endSegment.SetActive(false);
                _endSegmentPlaced = false;
                _endWorldZ = float.MaxValue;
                break;
        }
    }

    // ==================== 地块回收 ====================

    private void Update()
    {
        if (_hero == null || _segments.Count == 0) return;
        RecycleSegments();
    }

    /// <summary>
    /// 双向回收：太靠后的地块搬到最前方，太靠前的地块搬到最后方。
    /// 跳过会与终点地块重叠的位置。
    /// </summary>
    private void RecycleSegments()
    {
        float heroZ        = _hero.transform.position.z;
        float backThreshold  = heroZ - segmentsBehind * segmentLength;
        float frontThreshold = heroZ + segmentsAhead  * segmentLength;

        float maxZ = float.MinValue;
        float minZ = float.MaxValue;
        foreach (var seg in _segments)
        {
            if (seg == null) continue;
            float z = seg.transform.position.z;
            if (z > maxZ) maxZ = z;
            if (z < minZ) minZ = z;
        }

        foreach (var seg in _segments)
        {
            if (seg == null) continue;
            float z = seg.transform.position.z;

            if (z < backThreshold)
            {
                // 向前回收
                maxZ += segmentLength;

                // 若新位置与终点地块重叠，再跳一格
                if (IsEndSegmentActive() && Mathf.Abs(maxZ - _endWorldZ) < segmentLength * 0.5f)
                    maxZ += segmentLength;

                seg.transform.position = new Vector3(0f, 0f, maxZ);
            }
            else if (z > frontThreshold)
            {
                // 向后回收（退步时）
                minZ -= segmentLength;
                seg.transform.position = new Vector3(0f, 0f, minZ);
            }
        }
    }

    /// <summary>
    /// 将终点位置处已有的普通地块推移到更前方，防止初始重叠。
    /// </summary>
    private void PushOverlappingSegments()
    {
        float maxZ = float.MinValue;
        foreach (var seg in _segments)
        {
            if (seg != null) maxZ = Mathf.Max(maxZ, seg.transform.position.z);
        }

        foreach (var seg in _segments)
        {
            if (seg == null) continue;
            if (Mathf.Abs(seg.transform.position.z - _endWorldZ) < segmentLength * 0.5f)
            {
                maxZ += segmentLength;
                seg.transform.position = new Vector3(0f, 0f, maxZ);
                Debug.Log($"[TrackManager] 普通地块与终点重叠，推移到 Z={maxZ:F1}");
            }
        }
    }

    private bool IsEndSegmentActive()
    {
        return _endSegment != null && _endSegment.activeSelf && _endWorldZ < float.MaxValue;
    }

    // ==================== 公开接口（SceneUpdater 等外部调用）====================

    public void Reset()
    {
        _endSegmentPlaced = false;
        _endWorldZ = float.MaxValue;
        if (_endSegment != null) _endSegment.SetActive(false);
    }
}
