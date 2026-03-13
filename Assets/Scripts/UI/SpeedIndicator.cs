using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 速度条：根据 Hero.SpeedRatio 显示绿/橙/红，低速度时闪烁
/// </summary>
public class SpeedIndicator : MonoBehaviour
{
    [SerializeField] private Image speedBar;
    [SerializeField] private Color greenColor;
    [SerializeField] private Color orangeColor;
    [SerializeField] private Color redColor;

    private void Update()
    {
        if (GameManager.Instance?.Hero == null) return;

        float ratio = Mathf.Clamp01(GameManager.Instance.Hero.SpeedRatio);
        if (speedBar != null)
            speedBar.fillAmount = ratio;

        if (speedBar == null) return;
        if (ratio > 0.7f)
        {
            speedBar.color = greenColor;
        }
        else if (ratio >= 0.4f)
        {
            speedBar.color = orangeColor;
        }
        else
        {
            float blink = Mathf.PingPong(Time.time * 2f, 1f);
            Color c = redColor;
            c.a = 0.6f + 0.4f * blink;
            speedBar.color = c;
        }
    }
}
