using System;
using System.Collections;
using UnityEngine;
using TMPro;
using CapybaraDuel.Core;

/// <summary>
/// 倒计时面板：3、2、1、GO!
/// </summary>
public class CountdownPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text countText;
    [SerializeField] private CanvasGroup canvasGroup;

    public event Action OnCountdownComplete;

    private void Start()
    {
        GameManager.OnCountdown += OnCountdownReceived;
    }

    private void OnDestroy()
    {
        GameManager.OnCountdown -= OnCountdownReceived;
    }

    private void OnCountdownReceived(CountdownData data)
    {
        if (data != null && data.remainingTime > 0)
            StartCountdown();
    }

    public void StartCountdown()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        StartCoroutine(ShowCount(3));
    }

    private IEnumerator ShowCount(int number)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        if (countText != null)
        {
            countText.text = number > 0 ? number.ToString() : "GO!";
            countText.color = number > 0 ? Color.white : Color.yellow;
        }
        if (transform is RectTransform rt)
            rt.localScale = Vector3.one * 2f;

        float duration = 0.3f;
        float elapsed = 0f;
        Vector3 startScale = Vector3.one * 2f;
        Vector3 endScale = Vector3.one;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = 1f - (1f - t) * (1f - t) * (2.5f * t + 1f);
            if (transform is RectTransform r)
                r.localScale = Vector3.Lerp(startScale, endScale, t);
            yield return null;
        }
        if (transform is RectTransform rect)
            rect.localScale = endScale;

        yield return new WaitForSeconds(0.5f);

        if (canvasGroup != null)
        {
            float fadeDuration = 0.2f;
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - fadeElapsed / fadeDuration;
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }

        if (number > 0)
            StartCoroutine(ShowCount(number - 1));
        else
            OnCountdownComplete?.Invoke();
    }
}
