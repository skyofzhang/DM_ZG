using System.Collections;
using UnityEngine;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 达成终点面板：已跑距离 + 剩余时间 + 彩带
/// </summary>
public class GoalReachedPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private ParticleSystem confettiParticle;
    [SerializeField] private CanvasGroup canvasGroup;

    private void Awake()
    {
        // Inspector 未连线时自动查找
        if (distanceText == null)
            distanceText = GetComponentInChildren<TMP_Text>(true);
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Show(GoalReachedData data)
    {
        if (data == null) return;
        gameObject.SetActive(true);
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        if (distanceText != null)
            distanceText.text = $"已跑 {data.distance:F1}m · 还剩 {Mathf.RoundToInt(data.remainingTime)}s";
        if (confettiParticle != null) confettiParticle.Play();
        StartCoroutine(AnimateInThenOut());
    }

    private IEnumerator AnimateInThenOut()
    {
        if (transform is RectTransform rt)
        {
            rt.localScale = Vector3.zero;
            float duration = 0.3f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = 1f - (1f - t) * (1f - t);
                rt.localScale = Vector3.one * t;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        yield return new WaitForSeconds(3f);

        if (canvasGroup != null)
        {
            float fadeDuration = 0.3f;
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - fadeElapsed / fadeDuration;
                yield return null;
            }
        }
        gameObject.SetActive(false);
    }
}
