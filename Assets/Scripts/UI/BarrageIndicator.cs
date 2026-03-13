using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 弹幕障碍提示：气泡队列，最多同时 3 条
/// </summary>
public class BarrageIndicator : MonoBehaviour
{
    [SerializeField] private GameObject bubblePrefab;
    [SerializeField] private Transform container;

    private const int MAX_CONCURRENT = 3;
    private Queue<BarrageObstacleData> _waitQueue;
    private int _activeCount;
    private Queue<GameObject> _pool;

    private void Awake()
    {
        _waitQueue = new Queue<BarrageObstacleData>();
        _pool = new Queue<GameObject>();
        for (int i = 0; i < MAX_CONCURRENT; i++)
        {
            if (bubblePrefab != null && container != null)
            {
                var go = Instantiate(bubblePrefab, container);
                go.SetActive(false);
                _pool.Enqueue(go);
            }
        }
    }

    private void Start()
    {
        GameManager.OnBarrageObstacle += AddBarrageNotify;
    }

    private void OnDestroy()
    {
        GameManager.OnBarrageObstacle -= AddBarrageNotify;
    }

    public void AddBarrageNotify(BarrageObstacleData data)
    {
        if (data == null) return;
        _waitQueue.Enqueue(data);
        if (_activeCount < MAX_CONCURRENT)
            StartCoroutine(ShowNextFromQueue());
    }

    private IEnumerator ShowNextFromQueue()
    {
        while (_waitQueue.Count > 0 && _activeCount < MAX_CONCURRENT && _pool.Count > 0)
        {
            var data = _waitQueue.Dequeue();
            GameObject go = _pool.Dequeue();
            if (go == null) continue;
            _activeCount++;
            var tmp = go.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = data.keyword ?? data.playerName ?? "";
            go.SetActive(true);
            StartCoroutine(HideAfterDelay(go, 2f));
            yield return null;
        }
    }

    private IEnumerator HideAfterDelay(GameObject bubble, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (bubble != null)
        {
            bubble.SetActive(false);
            bubble.transform.SetParent(container);
            _pool.Enqueue(bubble);
        }
        _activeCount--;
        if (_waitQueue.Count > 0 && _activeCount < MAX_CONCURRENT)
            StartCoroutine(ShowNextFromQueue());
    }
}
