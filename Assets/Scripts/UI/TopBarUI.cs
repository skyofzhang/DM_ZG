using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 顶部栏 - 跑酷：主角距离、目标距离、倒计时、进度条、障碍数、达成徽章
/// </summary>
public class TopBarUI : MonoBehaviour
{
    [SerializeField] private TMP_Text startMarkerText;    // 左侧固定显示 "0m"
    [SerializeField] private TMP_Text goalMarkerText;     // 右侧显示目标距离（固定）
    [SerializeField] private TMP_Text currentDistText;    // 中间显示当前米数（动态）
    // 兼容旧字段名（SceneUpdater 等可能引用）
    [SerializeField] private TMP_Text heroDistanceText;
    [SerializeField] private TMP_Text distToGoalText;
    [SerializeField] public TextMeshProUGUI timerText;
    [SerializeField] public Image progressBarLeft;
    [SerializeField] public Image progressBarRight;
    [SerializeField] private TMP_Text obstacleCountText;
    [SerializeField] private GameObject goalReachedBadge;
    // 旧场景兼容字段（供 SceneGenerator/SceneUpdater 使用）
    [HideInInspector] public TextMeshProUGUI leftForceText;
    [HideInInspector] public TextMeshProUGUI rightForceText;
    [HideInInspector] public TextMeshProUGUI scorePoolText;
    [HideInInspector] public TextMeshProUGUI leftEndMarker;
    [HideInInspector] public TextMeshProUGUI rightEndMarker;
    [HideInInspector] public TextMeshProUGUI centerMarker;
    [HideInInspector] public TextMeshProUGUI posIndicatorText;

    private float _heroDistance;
    private float _targetDistance = 500f; // easy 模式默认，首条 run_update 到达前的兜底

    // 本地计时器（防止服务端消息迟来时倒计时卡住）
    private float _localRemainingTime = -1f; // -1 表示尚未从服务端收到时间
    private bool _isRunning = false;

    // 直接引用 Hero，作为事件不触发时的兜底轮询
    private HeroController _hero;

    // BarDivider 滑动指示器
    private RectTransform _progressContainerRect; // ProgressBarContainer 宽度（计算用）
    private RectTransform _barDividerRect;         // BarDivider 随进度横向移动

    private void Awake()
    {
        // Awake 中查找字段（仅一次），确保后续 OnEnable 订阅时字段已就绪
        AutoWireFields();
        _hero = FindObjectOfType<HeroController>();
    }

    private void Start()
    {
        // Start() 保证在所有脚本 Awake() 之后执行，此时 GameManager.Instance 必然已设置
        // 用于修复 OnEnable() 可能在 GameManager.Awake() 之前触发导致订阅失败的问题
        if (GameManager.Instance != null)
        {
            // 先取消（防 OnEnable 已提前订阅时重复），再重新订阅
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
            GameManager.Instance.OnScorePoolUpdated -= HandleScorePoolUpdated;
            GameManager.Instance.OnStateChanged += HandleStateChanged;
            GameManager.Instance.OnScorePoolUpdated += HandleScorePoolUpdated;
        }
    }

    private void OnEnable()
    {
        // 每次激活都重新订阅，配合 OnDisable 保证不丢失事件
        GameManager.OnRunUpdate += HandleRunUpdate;
        HeroController.OnDistanceUpdated += HandleDistanceUpdated;
        GameManager.OnGoalReached += HandleGoalReached;

        // 尝试订阅实例事件（若 GameManager.Instance 此时已可用）
        // 若 null（Start 尚未运行），Start() 会在本帧末补上
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
            GameManager.Instance.OnScorePoolUpdated -= HandleScorePoolUpdated;
            GameManager.Instance.OnStateChanged += HandleStateChanged;
            GameManager.Instance.OnScorePoolUpdated += HandleScorePoolUpdated;
        }

        // 若游戏已在运行，同步当前状态
        if (GameManager.Instance != null && GameManager.Instance.IsRunning)
            _isRunning = true;

        // 初始显示积分池：0
        if (scorePoolText != null)
            scorePoolText.text = "积分池：0";
    }

    private void OnDisable()
    {
        GameManager.OnRunUpdate -= HandleRunUpdate;
        HeroController.OnDistanceUpdated -= HandleDistanceUpdated;
        GameManager.OnGoalReached -= HandleGoalReached;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
            GameManager.Instance.OnScorePoolUpdated -= HandleScorePoolUpdated;
        }
    }

    /// <summary>
    /// 运行时自动查找场景中的 UI 节点，无需全靠 Inspector 手动连线
    /// 节点路径参考：TopBar/TimerText, TopBar/LeftForceText, TopBar/RightForceText,
    ///              TopBar/TopBarBg/ProgressBarContainer/BarLeft, .../BarRight
    /// </summary>
    private void AutoWireFields()
    {
        // timerText：TopBar 的直接子节点 "TimerText"
        if (timerText == null)
        {
            var t = transform.Find("TimerText");
            if (t != null) timerText = t.GetComponent<TextMeshProUGUI>();
        }

        // startMarkerText → LeftForceText（固定显示 "0m"，起点标记）
        if (startMarkerText == null)
        {
            var t = transform.Find("LeftForceText");
            if (t != null) startMarkerText = t.GetComponent<TMP_Text>();
        }
        if (startMarkerText != null) startMarkerText.text = "0m";

        // goalMarkerText → RightForceText（显示目标距离，终点标记）
        if (goalMarkerText == null)
        {
            var t = transform.Find("RightForceText");
            if (t != null) goalMarkerText = t.GetComponent<TMP_Text>();
        }

        // currentDistText → 优先找 "CurrentDistText"，fallback 到 "PosIndicator" 或 "CenterMarker"
        if (currentDistText == null)
        {
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name == "CurrentDistText") { currentDistText = t; break; }
            }
        }
        if (currentDistText == null)
        {
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name == "PosIndicator" || t.name == "CenterMarker")
                { currentDistText = t; break; }
            }
        }
        // 最终兜底：使用 Inspector 已连线的 posIndicatorText
        if (currentDistText == null && posIndicatorText != null)
            currentDistText = posIndicatorText;

        if (currentDistText != null) currentDistText.text = "0.0m";

        // scorePoolText → 找名为 "ScorePoolText" 的子节点
        if (scorePoolText == null)
        {
            foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (t.name == "ScorePoolText") { scorePoolText = t; break; }
            }
        }
        if (scorePoolText != null)
        {
            scorePoolText.gameObject.SetActive(true);
            scorePoolText.text = "积分池：0";
        }

        // 兼容旧字段（保留引用，不影响已有逻辑）
        if (heroDistanceText == null) heroDistanceText = startMarkerText;
        if (distToGoalText == null)   distToGoalText   = goalMarkerText;

        // progressBar：在 TopBar 所有 Image 子节点里按名称找
        if (progressBarLeft == null || progressBarRight == null)
        {
            foreach (var img in GetComponentsInChildren<Image>(true))
            {
                if (progressBarLeft == null && img.name == "BarLeft")   progressBarLeft  = img;
                if (progressBarRight == null && img.name == "BarRight") progressBarRight = img;
            }
        }

        // 进度条初始设置：
        // BarLeft（后层，橙红色）= 底色，占满容器，不做任何修改
        // BarRight（前层，绿色）= 进度，用锚点宽度控制（anchorMax.x = progress），
        //   自定义 Shader 不理会 fillAmount，必须改 RectTransform 才有效
        if (progressBarRight != null)
        {
            var rt = progressBarRight.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f); // 初始宽度为0
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // BarDivider RectTransform（跟随进度横向滑动）
        if (_barDividerRect == null)
        {
            foreach (var rt in GetComponentsInChildren<RectTransform>(true))
            {
                if (rt.name == "BarDivider") { _barDividerRect = rt; break; }
            }
        }

        // 宽度参考必须用 BarDivider 的直接父节点（与 BarRight 同父），确保坐标系一致
        // BarDivider 在 ProgressBarContainer/GameObject 下，其宽度(≈603)≠ProgressBarContainer 宽度(660)
        if (_progressContainerRect == null && _barDividerRect != null)
            _progressContainerRect = _barDividerRect.parent?.GetComponent<RectTransform>();

        Debug.Log($"[TopBarUI] 字段状态: timer={timerText?.name ?? "null"}, " +
                  $"barL={progressBarLeft?.name ?? "null"}, " +
                  $"barR={progressBarRight?.name ?? "null"}, " +
                  $"divider={_barDividerRect?.name ?? "null"}, " +
                  $"container={_progressContainerRect?.name ?? "null"}, " +
                  $"currentDist={currentDistText?.name ?? "null"}, " +
                  $"goal={goalMarkerText?.name ?? "null"}, start={startMarkerText?.name ?? "null"}");
    }

    private void HandleStateChanged(GameManager.GameState oldState, GameManager.GameState newState)
    {
        _isRunning = (newState == GameManager.GameState.Running);
        if (!_isRunning) _localRemainingTime = -1f;
        // 游戏开始时重置积分池显示
        if (newState == GameManager.GameState.Running && scorePoolText != null)
            scorePoolText.text = "积分池：0";
    }

    private void HandleScorePoolUpdated(float total)
    {
        Debug.Log($"[TopBarUI] HandleScorePoolUpdated: total={total} scorePoolText={scorePoolText?.name ?? "null"}");
        if (scorePoolText != null)
            scorePoolText.text = $"积分池：{total:F0}";
    }

    private void Update()
    {
        // 本地倒计时：当服务端消息来时 _localRemainingTime 会被重置；
        // 若消息延迟，本地自行倒计时保持显示流畅
        if (_isRunning && _localRemainingTime > 0f)
        {
            _localRemainingTime -= Time.deltaTime;
            if (_localRemainingTime < 0f) _localRemainingTime = 0f;
            RefreshTimerText(_localRemainingTime);
        }

        // 兜底轮询：直接从 HeroController 读取距离，不依赖事件/游戏状态
        if (currentDistText != null)
        {
            if (_hero == null) _hero = FindObjectOfType<HeroController>();
            if (_hero != null)
            {
                float d = _hero.TotalDistance;
                if (!Mathf.Approximately(d, _heroDistance))
                {
                    _heroDistance = d;
                    currentDistText.text = $"{d:F1}m";
                    UpdateBars();
                }
            }
        }
    }

    private void HandleRunUpdate(RunUpdateData data)
    {
        if (data == null) return;

        // 用服务端时间校正本地倒计时（每次收到都同步一次，误差自动修正）
        if (data.remainingTime > 0f)
        {
            _localRemainingTime = data.remainingTime;
            _isRunning = true;
            RefreshTimerText(_localRemainingTime);
        }

        if (data.targetDistance > 0f)
            _targetDistance = data.targetDistance;

        UpdateBars();
    }

    private void RefreshTimerText(float remaining)
    {
        if (timerText == null) return;
        int min = Mathf.FloorToInt(remaining / 60f);
        int sec = Mathf.FloorToInt(remaining % 60f);
        timerText.text = $"{min:00}:{sec:00}";
        timerText.color = remaining <= 60f ? Color.red : Color.white;
    }

    private void HandleDistanceUpdated(float distance)
    {
        _heroDistance = distance;
        // 中间：动态显示当前跑的米数
        if (currentDistText != null)
            currentDistText.text = $"{distance:F1}m";
        UpdateBars();
    }

    private void UpdateBars()
    {
        // 右侧：显示目标距离（固定终点）
        if (goalMarkerText != null)
            goalMarkerText.text = $"{_targetDistance:F0}m";

        float progress = _targetDistance > 0f ? Mathf.Clamp01(_heroDistance / _targetDistance) : 0f;

        // BarRight（绿色，进度）：用锚点宽度控制，anchorMax.x = progress
        // 自定义 Shader 不响应 fillAmount，必须修改 RectTransform 才有效
        if (progressBarRight != null)
        {
            var rt = progressBarRight.rectTransform;
            rt.anchorMax = new Vector2(progress, rt.anchorMax.y);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // BarDivider 跟随进度横向滑动（anchor 已设为中心对齐）
        // anchoredPosition.x = (progress - 0.5) * barWidth，限制不超出两端
        if (_barDividerRect != null && _progressContainerRect != null)
        {
            float barWidth = _progressContainerRect.rect.width;
            if (barWidth > 1f)
            {
                float halfBar  = barWidth * 0.5f;
                float halfSelf = _barDividerRect.rect.width * 0.5f;
                float minX = -halfBar + halfSelf;
                float maxX =  halfBar - halfSelf;
                float xPos = Mathf.Clamp((progress - 0.5f) * barWidth, minX, maxX);
                _barDividerRect.anchoredPosition = new Vector2(xPos, _barDividerRect.anchoredPosition.y);
            }
        }
    }

    private void HandleGoalReached(GoalReachedData data)
    {
        if (goalReachedBadge != null)
            goalReachedBadge.SetActive(true);
    }
}
