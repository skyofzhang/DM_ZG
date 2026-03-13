using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using CapybaraDuel.Core;

/// <summary>
/// 礼物贡献排行管理器 - 显示本周观众礼物积分 Top10
/// 数据来源：服务端 gift_weekly_ranking 消息（周维度持久化，按自然周重置）
/// </summary>
public class GiftRankingManager : MonoBehaviour
{
    public static GiftRankingManager Instance { get; private set; }

    /// <summary>排行榜变化时触发（已排序的 Top10 列表）</summary>
    public event Action<List<GiftContributor>> OnRankingChanged;

    // 本周排行缓存（服务端推送的权威数据）
    private readonly List<GiftContributor> _weeklyRanking = new List<GiftContributor>();

    [Serializable]
    public class GiftContributor
    {
        public string playerId;
        public string playerName;
        public string avatarUrl;
        public int    totalGifts;   // 总礼物数量（本地估算，不影响排序）
        public float  totalCoins;   // 本周礼物积分（服务端权威值）
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // 订阅服务端周榜消息
        GameManager.OnGiftWeeklyRanking += HandleWeeklyRanking;
    }

    private void OnDestroy()
    {
        GameManager.OnGiftWeeklyRanking -= HandleWeeklyRanking;
        if (Instance == this) Instance = null;
    }

    /// <summary>处理服务端推送的周榜数据（每次礼物后更新）</summary>
    private void HandleWeeklyRanking(GiftWeeklyRankingData data)
    {
        if (data?.entries == null) return;

        _weeklyRanking.Clear();
        foreach (var entry in data.entries)
        {
            _weeklyRanking.Add(new GiftContributor
            {
                playerId   = "",
                playerName = entry.playerName ?? "观众",
                avatarUrl  = entry.avatarUrl  ?? "",
                totalCoins = entry.score,
                totalGifts = 0
            });
        }

        OnRankingChanged?.Invoke(new List<GiftContributor>(_weeklyRanking));
    }

    /// <summary>获取当前周榜缓存 Top N</summary>
    public List<GiftContributor> GetTopN(int n = 10)
    {
        return _weeklyRanking.Take(n).ToList();
    }
}
