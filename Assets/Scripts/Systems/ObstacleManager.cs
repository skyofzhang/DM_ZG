using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CapybaraDuel.Core;

/// <summary>
/// 障碍物生成与对象池管理
/// </summary>
public class ObstacleManager : MonoBehaviour
{
    public static ObstacleManager Instance { get; private set; }

    [SerializeField] private GameObject[] tierPrefabs;
    [SerializeField] private Transform trackRoot;
    [SerializeField] private float spawnAheadDistance = 18f;

    private Transform _heroTransform;
    private Dictionary<int, Queue<GameObject>> _pools;

    // 同屏激活数量上限：超过此值时跳过派遣，防止大量弹幕/礼物堆满屏导致卡顿
    // 分析：tier6最大5波×8只=40，加弹幕约15，峰值55；设为50给buffer
    private const int MAX_ACTIVE_UNITS = 50;
    private int _activeUnits = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _pools = new Dictionary<int, Queue<GameObject>>();
        for (int t = 1; t <= 6; t++)
            _pools[t] = new Queue<GameObject>();

        // 预热数量：覆盖该 tier 单次礼物最大同屏峰值，避免运行期 Instantiate 卡顿
        // tier1:弹幕≤15同屏  tier4:3×6=18  tier5:5×6=30  tier6:5×8=40
        int[] warmup = { 0, 15, 8, 10, 18, 30, 40 };
        for (int tier = 1; tier <= 6; tier++)
        {
            int n = warmup[tier];
            for (int i = 0; i < n; i++)
            {
                GameObject go = InstantiateTier(tier);
                if (go == null) continue;
                go.transform.SetParent(null);
                go.SetActive(false);
                _pools[tier].Enqueue(go);
            }
        }

        GameManager.OnObstacleSpawned += SpawnObstacles;
    }

    private void OnDestroy()
    {
        GameManager.OnObstacleSpawned -= SpawnObstacles;
        if (Instance == this)
            Instance = null;
    }

    public void Initialize(Transform heroTransform)
    {
        _heroTransform = heroTransform;
    }

    private const float WAVE_INTERVAL = 2f; // 波次间隔（秒）
    private const int   SPAWN_PER_FRAME = 3; // 每帧最多激活3个，避免单帧卡顿

    public void SpawnObstacles(ObstacleSpawnedData data)
    {
        if (data == null) return;
        int waves = data.waveCount > 1 ? data.waveCount : 1;
        StartCoroutine(SpawnWavesCoroutine(data, waves));
    }

    private IEnumerator SpawnWavesCoroutine(ObstacleSpawnedData data, int totalWaves)
    {
        for (int w = 0; w < totalWaves; w++)
        {
            yield return StartCoroutine(SpawnWaveCoroutine(data));
            if (w < totalWaves - 1)
                yield return new WaitForSeconds(WAVE_INTERVAL);
        }
    }

    private IEnumerator SpawnWaveCoroutine(ObstacleSpawnedData data)
    {
        float[] xPositions = GetXPositions(data.tier, data.count);
        for (int i = 0; i < xPositions.Length; i++)
        {
            float zStagger = Random.Range(0f, 8f);
            SpawnOne(data, i, xPositions[i], zStagger);
            // 每 SPAWN_PER_FRAME 个让出一帧，将激活开销分散到多帧
            if ((i + 1) % SPAWN_PER_FRAME == 0)
                yield return null;
        }
    }

    public void SpawnOne(ObstacleSpawnedData data, int spawnIndex, float offsetX, float extraZ = 0f)
    {
        // 同屏上限保护：超过最大激活数量时直接跳过，不浪费 Pool 取用
        if (_activeUnits >= MAX_ACTIVE_UNITS) return;

        GameObject go = GetFromPool(data.tier);
        if (go == null) return;

        go.transform.SetParent(trackRoot, false);

        Vector3 spawnPos;
        if (_heroTransform != null)
            spawnPos = _heroTransform.position + Vector3.forward * (spawnAheadDistance + extraZ) + Vector3.right * offsetX;
        else
            spawnPos = Vector3.right * offsetX + Vector3.forward * (spawnAheadDistance + extraZ);
        spawnPos.y = 0f;    // 始终在地面生成，忽略英雄跳跃时的 Y 坐标
        go.transform.position = spawnPos;

        go.SetActive(true);
        _activeUnits++;

        if (go.TryGetComponent(out ObstacleUnitController ctrl))
        {
            Vector3 heroPos = _heroTransform != null ? _heroTransform.position : spawnPos;
            heroPos.y = 0f; // 目标点固定在地面，障碍物不会朝斜上方飞去
            // 从数组中取对应索引的ID（服务端每波派遣数量个ID）
            int obstacleId = (data.obstacleIds != null && spawnIndex < data.obstacleIds.Length)
                ? data.obstacleIds[spawnIndex] : 0;
            ctrl.Initialize(
                obstacleId.ToString(),
                data.tier,
                data.collisionPenalty,
                data.sponsorName ?? "",
                data.sponsorAvatar ?? "",
                heroPos
            );
        }
    }

    public float[] GetXPositions(int tier, int count)
    {
        int n = Mathf.Max(1, count);
        float[] positions = new float[n];

        // 抖动网格采样：将跑道 ±5.5m 均分为 n 段，每段内随机取点
        // 保证障碍物均匀分布在跑道宽度上，不会全堆一侧
        const float halfWidth = 5.5f;
        float segW = halfWidth * 2f / n;
        for (int i = 0; i < n; i++)
        {
            float lo = -halfWidth + i * segW + 0.25f;
            float hi = lo + segW - 0.5f;
            positions[i] = Random.Range(lo, hi);
        }
        return positions;
    }

    public GameObject GetFromPool(int tier)
    {
        int t = Mathf.Clamp(tier, 1, 6);
        if (!_pools.ContainsKey(t))
            _pools[t] = new Queue<GameObject>();

        if (_pools[t].Count > 0)
            return _pools[t].Dequeue();

        return InstantiateTier(t);
    }

    public void ReturnToPool(int tier, GameObject go)
    {
        if (go == null) return;
        if (go.activeSelf) _activeUnits = Mathf.Max(0, _activeUnits - 1);
        go.SetActive(false);
        go.transform.SetParent(null);
        int t = Mathf.Clamp(tier, 1, 6);
        if (!_pools.ContainsKey(t))
            _pools[t] = new Queue<GameObject>();
        _pools[t].Enqueue(go);
    }

    private GameObject InstantiateTier(int tier)
    {
        int index = Mathf.Clamp(tier, 1, 6) - 1;
        if (tierPrefabs == null || index >= tierPrefabs.Length || tierPrefabs[index] == null)
            return null;
        return Instantiate(tierPrefabs[index]);
    }
}
