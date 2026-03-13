using UnityEngine;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 障碍数量警告：≤2 不显示，3~5 黄色，≥6 红色闪烁
/// </summary>
public class ObstacleWarning : MonoBehaviour
{
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Color normalColor;
    [SerializeField] private Color warningColor;
    [SerializeField] private Color dangerColor;

    private int _activeCount;

    private void Start()
    {
        GameManager.OnRunUpdate += UpdateFromRunUpdate;
    }

    private void OnDestroy()
    {
        GameManager.OnRunUpdate -= UpdateFromRunUpdate;
    }

    private void UpdateFromRunUpdate(RunUpdateData data)
    {
        if (data == null) return;
        _activeCount = data.obstacleCount;

        if (countText == null) return;
        if (_activeCount <= 2)
        {
            countText.gameObject.SetActive(false);
            return;
        }
        countText.gameObject.SetActive(true);
        countText.text = $"⚠ 障碍 ×{_activeCount}";
        if (_activeCount >= 6)
        {
            float blink = Mathf.PingPong(Time.time * 3f, 1f);
            countText.color = Color.Lerp(dangerColor, new Color(dangerColor.r, dangerColor.g, dangerColor.b, 0.5f), blink);
        }
        else
        {
            countText.color = warningColor;
        }
    }
}
