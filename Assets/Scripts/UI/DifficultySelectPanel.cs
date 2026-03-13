using UnityEngine;
using UnityEngine.UI;
using CapybaraDuel.Core;

/// <summary>
/// 难度选择面板：简单/困难/极难 + 开始游戏
/// </summary>
public class DifficultySelectPanel : MonoBehaviour
{
    [SerializeField] private Button easyBtn;
    [SerializeField] private Button normalBtn;
    [SerializeField] private Button hardBtn;
    [SerializeField] private Button startBtn;   // 开始游戏按钮（由 SceneUpdater 自动连线）

    private string _selectedDifficulty = "normal";

    private void Start()
    {
        // SerializedField 未连线时，按子节点名称自动查找（兼容旧场景）
        if (easyBtn   == null) easyBtn   = FindBtn("BtnEasy");
        if (normalBtn == null) normalBtn = FindBtn("BtnNormal");
        if (hardBtn   == null) hardBtn   = FindBtn("BtnHard");
        if (startBtn  == null) startBtn  = FindBtn("BtnStart");

        string last = PlayerPrefs.GetString("LastDifficulty", "normal");
        _selectedDifficulty = last;
        UpdateSelectionHighlight();

        if (easyBtn   != null) easyBtn.onClick.AddListener(OnClickEasy);
        if (normalBtn != null) normalBtn.onClick.AddListener(OnClickNormal);
        if (hardBtn   != null) hardBtn.onClick.AddListener(OnClickHard);
        if (startBtn  != null) startBtn.onClick.AddListener(OnClickStart);

        Debug.Log($"[DifficultySelectPanel] 按钮连线: easy={easyBtn}, normal={normalBtn}, hard={hardBtn}, start={startBtn}");
    }

    private Button FindBtn(string childName)
    {
        var t = transform.Find(childName);
        return t != null ? t.GetComponent<Button>() : null;
    }

    private void UpdateSelectionHighlight()
    {
        SetSelectIndicator(easyBtn,   _selectedDifficulty == "easy");
        SetSelectIndicator(normalBtn, _selectedDifficulty == "normal");
        SetSelectIndicator(hardBtn,   _selectedDifficulty == "hard");
    }

    private void SetSelectIndicator(Button btn, bool selected)
    {
        if (btn == null) return;
        var indicator = btn.transform.Find("Select");
        if (indicator != null)
            indicator.gameObject.SetActive(selected);
    }

    public void OnClickEasy()
    {
        _selectedDifficulty = "easy";
        PlayerPrefs.SetString("LastDifficulty", _selectedDifficulty);
        UpdateSelectionHighlight();
    }

    public void OnClickNormal()
    {
        _selectedDifficulty = "normal";
        PlayerPrefs.SetString("LastDifficulty", _selectedDifficulty);
        UpdateSelectionHighlight();
    }

    public void OnClickHard()
    {
        _selectedDifficulty = "hard";
        PlayerPrefs.SetString("LastDifficulty", _selectedDifficulty);
        UpdateSelectionHighlight();
    }

    public void OnClickStart()
    {
        // 先重置旧房间状态，再以选定难度开始新局
        GameManager.Instance?.ResetGame();
        GameManager.Instance?.RequestResetGame();
        if (GameManager.Instance != null)
            GameManager.Instance.RequestStartGame(_selectedDifficulty);
    }
}
