using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapybaraDuel.Core;
using CapybaraDuel.Utils;

/// <summary>
/// 跑酷结算面板 - 单阵营版
/// 顶部：游戏结束 / 完美通关
/// 中部：距离 / 难度 / 碰撞次数统计
/// 下部：MVP + 单列互动积分榜（复用旧场景 LeftRankColumn 节点）
/// </summary>
public class SettlementUI : MonoBehaviour
{
    public static SettlementUI Instance { get; private set; }

    // ── 顶部结果标题 ──────────────────────────────────────────────────
    [SerializeField] private TMP_Text resultTitleText;   // 新节点（若为 null 则回退到 winnerText）

    // ── 统计数据 ──────────────────────────────────────────────────────
    [SerializeField] private TMP_Text finalDistanceText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private TMP_Text totalCollisionsText;

    // ── MVP ────────────────────────────────────────────────────────────
    [SerializeField] public TMP_Text mvpNameText;
    [SerializeField] public TMP_Text mvpContributionText;
    [SerializeField] public Image    mvpAvatarImage;

    // ── 单列排行榜（复用 LeftRankColumn 的静态节点）────────────────────
    [SerializeField] private TMP_Text   rankTitleText;       // "互动积分榜"
    [SerializeField] private TMP_Text[] rankNameTexts;       // 最多 10 条
    [SerializeField] private TMP_Text[] rankValueTexts;
    [SerializeField] private GameObject[] rankRows;          // 整行 go，控制显隐

    // ── 按钮 ──────────────────────────────────────────────────────────
    [SerializeField] public Button restartButton;

    // ── 旧场景兼容字段（SceneUpdater / Editor 脚本连线用）──────────────
    [HideInInspector] public TextMeshProUGUI winnerText;
    [HideInInspector] public TextMeshProUGUI mvpLabelText;
    [HideInInspector] public TextMeshProUGUI leftRankTitle;
    [HideInInspector] public TextMeshProUGUI[] leftRankNames;
    [HideInInspector] public TextMeshProUGUI[] leftRankValues;
    // 右列 / 积分分配（保留字段，不再使用）
    [HideInInspector] public TextMeshProUGUI rightRankTitle;
    [HideInInspector] public TextMeshProUGUI[] rightRankNames;
    [HideInInspector] public TextMeshProUGUI[] rightRankValues;
    [HideInInspector] public TextMeshProUGUI scorePoolLabel;
    [HideInInspector] public TextMeshProUGUI[] scoreDistNames;
    [HideInInspector] public TextMeshProUGUI[] scoreDistValues;

    // ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ─────────────────────────────────────────────────────────────────
    public void Show(RunEndedData data)
    {
        if (data == null) return;
        gameObject.SetActive(true);

        // 1. 结果标题
        string title = (data.reason == "goal_reached") ? "完美通关！" : "游戏结束！";
        SetText(resultTitleText, title);
        if (winnerText != null) winnerText.text = title;   // 旧节点兼容

        // 2. 统计数据
        SetText(finalDistanceText, $"{data.finalDistance:F0} m");
        SetText(difficultyText,    GetDifficultyLabel(data.difficulty));
        SetText(totalCollisionsText, $"碰撞 {data.totalCollisions} 次");

        // 3. MVP
        bool hasMvp = data.mvp != null && !string.IsNullOrEmpty(data.mvp.playerName);
        if (mvpNameText != null)         mvpNameText.text         = hasMvp ? data.mvp.playerName : "--";
        if (mvpContributionText != null) mvpContributionText.text = hasMvp ? $"{data.mvp.contribution:F0}" : "";
        if (mvpAvatarImage != null)
        {
            mvpAvatarImage.gameObject.SetActive(hasMvp);
            if (hasMvp && AvatarLoader.Instance != null && !string.IsNullOrEmpty(data.mvp.avatarUrl))
            {
                AvatarLoader.Instance.Load(data.mvp.avatarUrl, tex =>
                {
                    if (mvpAvatarImage != null && tex != null)
                    {
                        mvpAvatarImage.sprite = AvatarLoader.TextureToSprite(tex);
                        mvpAvatarImage.color  = Color.white;
                    }
                });
            }
        }

        // 4. 单列排行榜
        //    优先使用 Inspector 绑定的 rankNameTexts；若为空则回退到 leftRankNames
        TMP_Text[] names  = (rankNameTexts  != null && rankNameTexts.Length  > 0) ? rankNameTexts  : ToTMP(leftRankNames);
        TMP_Text[] values = (rankValueTexts != null && rankValueTexts.Length > 0) ? rankValueTexts : ToTMP(leftRankValues);

        // 积分池标题行：显示总池 → 瓜分额 / 结转额
        string poolTitle = "互动积分榜";
        if (data.poolInfo != null && data.poolInfo.totalPool > 0)
        {
            string outcome = (data.reason == "goal_reached") ? "整蛊失败" : "整蛊胜利";
            int pct = Mathf.RoundToInt(data.poolInfo.distributeRatio * 100);
            poolTitle = $"互动积分榜  [积分池 {data.poolInfo.totalPool} → 瓜分{pct}% / 结转 {data.poolInfo.carryOverOut}]";
        }
        if (rankTitleText != null) rankTitleText.text = poolTitle;
        if (leftRankTitle != null) leftRankTitle.text = poolTitle;

        // 建立 playerName → share 映射（用于排行行显示分红）
        var shareMap = new System.Collections.Generic.Dictionary<string, int>();
        if (data.poolDistribution != null)
        {
            foreach (var entry in data.poolDistribution)
                if (!string.IsNullOrEmpty(entry.playerName))
                    shareMap[entry.playerName] = entry.share;
        }

        int rankCount = (data.rankings != null) ? data.rankings.Length : 0;
        int rowMax    = (names != null) ? names.Length : 0;
        for (int i = 0; i < rowMax; i++)
        {
            bool active = i < rankCount;
            if (rankRows != null && i < rankRows.Length && rankRows[i] != null)
                rankRows[i].SetActive(active);

            if (names[i] != null) names[i].text = active ? $"{i + 1}. {data.rankings[i].playerName}" : "";
            if (values != null && i < values.Length && values[i] != null)
            {
                if (!active) { values[i].text = ""; continue; }
                string name = data.rankings[i].playerName;
                int contrib = Mathf.RoundToInt(data.rankings[i].contribution);
                if (shareMap.TryGetValue(name, out int share) && share > 0)
                    values[i].text = $"{contrib} → +{share}";
                else
                    values[i].text = $"{contrib}";
            }
        }

        // 5. 按钮
        if (restartButton != null)
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(OnRestartClicked);
        }
    }

    // ─────────────────────────────────────────────────────────────────
    private void OnRestartClicked()
    {
        NetworkManager.Instance?.SendResetGame();
        gameObject.SetActive(false);
    }

    private static string GetDifficultyLabel(string d)
    {
        if (string.IsNullOrEmpty(d)) return "";
        switch (d.ToLowerInvariant())
        {
            case "easy":   return "简单";
            case "normal": return "困难";
            case "hard":   return "极难";
            default:       return d;
        }
    }

    private static void SetText(TMP_Text t, string s) { if (t != null) t.text = s; }

    private static TMP_Text[] ToTMP(TextMeshProUGUI[] arr)
    {
        if (arr == null) return null;
        var result = new TMP_Text[arr.Length];
        for (int i = 0; i < arr.Length; i++) result[i] = arr[i];
        return result;
    }
}
