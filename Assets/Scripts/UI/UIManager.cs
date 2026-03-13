using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 跑酷 UI 总控：面板切换、重连/断线提示
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [SerializeField] public GameObject mainMenuPanel;
    [SerializeField] private GameObject difficultySelectPanel;
    [SerializeField] private GameObject countdownPanel;
    [SerializeField] public GameObject gameUIPanel;
    [SerializeField] private GameObject goalReachedPanel;
    [SerializeField] private GameObject announcementPanel;
    [SerializeField] public GameObject settlementPanel;
    [SerializeField] private GameObject reconnectingOverlay;
    [SerializeField] private GameObject connectionFailedPanel;
    [SerializeField] public GameObject giftNotificationUI;
    [SerializeField] public GameObject loadingPanel;
    [SerializeField] private GameObject giftInfoPanel;  // 公告面板（礼物说明）
    // 旧场景兼容字段（供 SceneGenerator/SceneUpdater 使用）
    [HideInInspector] public GameObject topBar;
    [HideInInspector] public GameObject leftPlayerList;
    [HideInInspector] public GameObject rightPlayerList;
    [HideInInspector] public GameObject giftNotification;
    [HideInInspector] public GameObject bottomBar;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += HandleStateChanged;

        GameManager.OnRunUpdate += HandleRunUpdate;
        GameManager.OnRunEnded += HandleRunEnded;
        GameManager.OnGoalReached += HandleGoalReached;

        // 自动查找未赋值的面板引用
        AutoWirePanels();
        // 挂接顶部按钮 onClick（防止 persistent listener 未设置时失效）
        WireTopBarButtons();
    }

    private void AutoWirePanels()
    {
        // giftInfoPanel 未在 Inspector 赋值时自动查找
        if (giftInfoPanel == null)
        {
            var go = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
            if (go != null) giftInfoPanel = go;
        }
    }

    private void WireTopBarButtons()
    {
        // BtnEnd（公告）→ 切换礼物说明面板
        var btnEndGo = GameObject.Find("Canvas/GameUIPanel/BtnEnd");
        if (btnEndGo != null)
        {
            var btnEnd = btnEndGo.GetComponent<UnityEngine.UI.Button>();
            if (btnEnd != null && btnEnd.onClick.GetPersistentEventCount() == 0)
            {
                btnEnd.onClick.RemoveAllListeners();
                btnEnd.onClick.AddListener(ToggleGiftInfoPanel);
            }
        }

        // BtnRanking（排行）→ RankingPanelUI.ShowGiftRanking()
        var btnRankingGo = GameObject.Find("Canvas/GameUIPanel/BtnRanking");
        if (btnRankingGo != null)
        {
            var btnRanking = btnRankingGo.GetComponent<UnityEngine.UI.Button>();
            if (btnRanking != null)
            {
                btnRanking.onClick.RemoveAllListeners();
                var rankingUI = FindObjectOfType<CapybaraDuel.UI.RankingPanelUI>(true);
                if (rankingUI != null)
                    btnRanking.onClick.AddListener(rankingUI.ShowGiftRanking);
            }
        }

        // BtnSettings（设置）→ SettingsPanelUI.Toggle()（备用：persistent listener 可能未设）
        var btnSettingsGo = GameObject.Find("Canvas/GameUIPanel/BtnSettings");
        if (btnSettingsGo != null)
        {
            var btn = btnSettingsGo.GetComponent<UnityEngine.UI.Button>();
            if (btn != null)
            {
                // 仅在 persistent listener 数量为0时补加（防止重复）
                if (btn.onClick.GetPersistentEventCount() == 0)
                {
                    var settingsUI = FindObjectOfType<CapybaraDuel.UI.SettingsPanelUI>();
                    if (settingsUI != null)
                        btn.onClick.AddListener(settingsUI.Toggle);
                }
            }
        }

    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
        GameManager.OnRunUpdate -= HandleRunUpdate;
        GameManager.OnRunEnded -= HandleRunEnded;
        GameManager.OnGoalReached -= HandleGoalReached;
        if (Instance == this)
            Instance = null;
    }

    private void HandleStateChanged(GameManager.GameState oldState, GameManager.GameState newState)
    {
        switch (newState)
        {
            case GameManager.GameState.Idle:
                ShowDifficultySelect();
                break;
            case GameManager.GameState.Running:
                ShowGameUI();
                break;
            case GameManager.GameState.Settlement:
                HideGameUI();
                if (settlementPanel != null)
                    settlementPanel.SetActive(true);
                break;
            default:
                break;
        }
    }

    private void HandleRunUpdate(RunUpdateData data)
    {
        // 只在 Running 状态下补全 GameUI，防止结算后被 run_update 把 SettlementPanel 顶掉
        if (data == null || countdownPanel == null) return;
        if (GameManager.Instance?.CurrentState != GameManager.GameState.Running) return;
        if (!gameUIPanel.activeSelf)
            ShowGameUI();
    }

    private void HandleRunEnded(RunEndedData data)
    {
        HideGameUI();
        if (announcementPanel != null)
            announcementPanel.SetActive(true);
        if (settlementPanel != null)
        {
            // 调用 Show() 把结算数据填入 UI，而不只是 SetActive
            var ui = settlementPanel.GetComponent<SettlementUI>();
            if (ui != null)
                ui.Show(data);
            else
                settlementPanel.SetActive(true);
        }
    }

    private void HandleGoalReached(GoalReachedData data)
    {
		if (goalReachedPanel == null) return;
        var panel = goalReachedPanel.GetComponent<GoalReachedPanel>();
        if (panel != null)
            panel.Show(data);
        else
            goalReachedPanel.SetActive(true);
        // 终点通知面板已禁用，不显示
    }

    /// <summary>公告按钮：切换礼物说明面板显示/隐藏</summary>
    public void ToggleGiftInfoPanel()
    {
        if (giftInfoPanel != null)
            giftInfoPanel.SetActive(!giftInfoPanel.activeSelf);
    }

    public void ShowMainMenu()
    {
        HideAll();
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
    }

    public void ShowDifficultySelect()
    {
        HideAll();
        if (difficultySelectPanel != null)
            difficultySelectPanel.SetActive(true);
    }

    public void ShowGameUI()
    {
        HideAll();
        if (gameUIPanel != null)
            gameUIPanel.SetActive(true);
        if (countdownPanel != null)
            countdownPanel.SetActive(true);
    }

    public void HideGameUI()
    {
        if (gameUIPanel != null)
            gameUIPanel.SetActive(false);
        if (countdownPanel != null)
            countdownPanel.SetActive(false);
        if (goalReachedPanel != null)
            goalReachedPanel.SetActive(false);
    }

    public void ShowReconnecting(int attempt, int max)
    {
        if (reconnectingOverlay == null) return;
        reconnectingOverlay.SetActive(true);
        var tmp = reconnectingOverlay.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
            tmp.text = $"重连中 ({attempt}/{max})";
    }

    public void HideReconnecting()
    {
        if (reconnectingOverlay == null) return;
        StartCoroutine(FadeOutThenHide(reconnectingOverlay));
    }

    private IEnumerator FadeOutThenHide(GameObject overlay)
    {
        var cg = overlay.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            float t = 0.5f;
            while (t > 0f)
            {
                t -= Time.deltaTime;
                cg.alpha = Mathf.Clamp01(t / 0.5f);
                yield return null;
            }
        }
        overlay.SetActive(false);
        if (cg != null)
            cg.alpha = 1f;
    }

    public void ShowConnectionFailed()
    {
        HideReconnecting();
        if (connectionFailedPanel != null)
            connectionFailedPanel.SetActive(true);
    }

    public void SwitchToState(GameManager.GameState state)
    {
        switch (state)
        {
            case GameManager.GameState.Connecting:
                HideAll();
                if (loadingPanel != null)
                    loadingPanel.SetActive(true);
                else if (reconnectingOverlay != null)
                    reconnectingOverlay.SetActive(true);
                break;
            case GameManager.GameState.Idle:
                ShowDifficultySelect();
                break;
            case GameManager.GameState.Running:
                ShowGameUI();
                break;
            case GameManager.GameState.Settlement:
                HideGameUI();
                if (settlementPanel != null)
                    settlementPanel.SetActive(true);
                break;
        }
    }

    public void HideAll()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (difficultySelectPanel != null) difficultySelectPanel.SetActive(false);
        if (countdownPanel != null) countdownPanel.SetActive(false);
        if (gameUIPanel != null) gameUIPanel.SetActive(false);
        if (goalReachedPanel != null) goalReachedPanel.SetActive(false);
        if (announcementPanel != null) announcementPanel.SetActive(false);
        if (settlementPanel != null) settlementPanel.SetActive(false);
        if (reconnectingOverlay != null) reconnectingOverlay.SetActive(false);
        if (connectionFailedPanel != null) connectionFailedPanel.SetActive(false);
    }
}
