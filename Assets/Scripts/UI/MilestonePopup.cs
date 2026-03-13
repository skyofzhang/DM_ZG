using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// 里程碑弹窗：100m 整倍时触发，500/1000/2000 特殊文案
/// </summary>
public class MilestonePopup : MonoBehaviour
{
    [SerializeField] private TMP_Text milestoneText;
    [SerializeField] private GameObject milestonePanel;

    private Queue<string> _milestoneQueue;
    private bool _isShowing;
    private int _lastMilestone100;

    private void Start()
    {
        _milestoneQueue = new Queue<string>();
        HeroController.OnDistanceUpdated += CheckMilestone;
    }

    private void OnDestroy()
    {
        HeroController.OnDistanceUpdated -= CheckMilestone;
    }

    private void CheckMilestone(float distance)
    {
        if (distance <= 0) return;
        int current100 = Mathf.FloorToInt(distance / 100f);
        if (current100 <= _lastMilestone100) return;
        _lastMilestone100 = current100;

        int meters = current100 * 100;
        string text;
        if (meters == 500) text = "500m 达成！";
        else if (meters == 1000) text = "1000m 达成！";
        else if (meters == 2000) text = "2000m 达成！";
        else text = $"{meters}m 达成！";
        AddMilestone(text);
    }

    public void AddMilestone(string text)
    {
        _milestoneQueue.Enqueue(text);
        if (!_isShowing)
            StartCoroutine(ShowNext());
    }

    private IEnumerator ShowNext()
    {
        _isShowing = true;
        while (_milestoneQueue.Count > 0)
        {
            string text = _milestoneQueue.Dequeue();
            if (milestoneText != null) milestoneText.text = text;
            if (milestonePanel != null) milestonePanel.SetActive(true);

            if (milestonePanel != null && milestonePanel.transform is RectTransform rt)
            {
                Vector3 off = rt.localPosition;
                rt.localPosition = off + new Vector3(0, 80f, 0);
                float duration = 0.2f;
                float elapsed = 0f;
                Vector3 target = off;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    rt.localPosition = Vector3.Lerp(off + new Vector3(0, 80f, 0), target, elapsed / duration);
                    yield return null;
                }
                rt.localPosition = target;
            }

            yield return new WaitForSeconds(1.1f);

            if (milestonePanel != null && milestonePanel.transform is RectTransform r)
            {
                Vector3 start = r.localPosition;
                float duration = 0.2f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    r.localPosition = start + new Vector3(0, -80f * (elapsed / duration), 0);
                    yield return null;
                }
            }
            if (milestonePanel != null)
                milestonePanel.SetActive(false);
            yield return new WaitForSeconds(0.2f);
        }
        _isShowing = false;
    }
}
