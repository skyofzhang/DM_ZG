using System.Collections;
using UnityEngine;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 跑酷结算公告：最终距离滚动 + 难度 + 全屏彩带，然后打开结算面板
/// </summary>
public class AnnouncementPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text difficultyText;
    [SerializeField] private ParticleSystem fullscreenConfetti;

    private void Start()
    {
        GameManager.OnRunEnded += Show;
    }

    private void OnDestroy()
    {
        GameManager.OnRunEnded -= Show;
    }

    public void Show(RunEndedData data)
    {
        if (data == null) return;
        gameObject.SetActive(true);
        fullscreenConfetti?.Play();
        if (difficultyText != null)
            difficultyText.text = GetDifficultyLabel(data.difficulty);
        StartCoroutine(RollDistanceThenClose(data));
    }

    private IEnumerator RollDistanceThenClose(RunEndedData data)
    {
        float duration = 1.5f;
        float elapsed = 0f;
        float targetDist = data.finalDistance;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            float current = Mathf.Lerp(0f, targetDist, t);
            if (distanceText != null)
                distanceText.text = $"{current:F0}m";
            yield return null;
        }
        if (distanceText != null)
            distanceText.text = $"{targetDist:F0}m";

        yield return new WaitForSeconds(2.5f);
        gameObject.SetActive(false);
        if (SettlementUI.Instance != null)
            SettlementUI.Instance.Show(data);
    }

    private static string GetDifficultyLabel(string d)
    {
        if (string.IsNullOrEmpty(d)) return "";
        switch (d.ToLowerInvariant())
        {
            case "easy": return "简单";
            case "normal": return "困难";
            case "hard": return "极难";
            default: return d;
        }
    }
}
