using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CapybaraDuel.VFX
{
    /// <summary>
    /// 礼物全屏冲击波特效 - 按 tier 播放对应颜色/强度的全屏闪光动画
    /// 挂在 Canvas 下的一个全屏 Image + 子节点环形 Image 上
    /// </summary>
    public class GiftFlashUI : MonoBehaviour
    {
        public static GiftFlashUI Instance { get; private set; }

        [Header("UI 组件")]
        [SerializeField] private Image _vignetteImage;   // 全屏边缘光晕
        [SerializeField] private Image _ringImage;        // 中央扩散环

        // ── 每个 tier 的视觉参数 ──────────────────────────────────────
        private static readonly Color[] VIGNETTE_COLORS = {
            Color.clear,                                      // [0] 占位
            new Color(1.00f, 0.60f, 0.85f, 0.55f),          // tier1  粉紫 仙女棒
            new Color(0.40f, 0.60f, 1.00f, 0.60f),          // tier2  蓝紫 能力药丸
            new Color(1.00f, 0.55f, 0.10f, 0.65f),          // tier3  橙黄 甜甜圈
            new Color(0.20f, 0.90f, 1.00f, 0.70f),          // tier4  电青 能量电池
            new Color(1.00f, 0.18f, 0.10f, 0.80f),          // tier5  烈红 爱的爆炸
            new Color(1.00f, 0.85f, 0.10f, 0.90f),          // tier6  帝金 神秘空投
        };

        private static readonly Color[] RING_COLORS = {
            Color.clear,
            new Color(1.00f, 0.85f, 1.00f, 0.90f),          // tier1  白粉环
            new Color(0.70f, 0.85f, 1.00f, 0.90f),          // tier2  冰蓝环
            new Color(1.00f, 0.80f, 0.20f, 0.95f),          // tier3  金橙环
            new Color(0.50f, 1.00f, 1.00f, 1.00f),          // tier4  青白环
            new Color(1.00f, 0.45f, 0.10f, 1.00f),          // tier5  火橙环
            new Color(1.00f, 0.96f, 0.60f, 1.00f),          // tier6  彩金环
        };

        // tier → (光晕持续, 环扩散倍率, 震动方法)
        private static readonly float[] DURATION   = { 0, 0.30f, 0.35f, 0.40f, 0.45f, 0.55f, 0.70f };
        private static readonly float[] RING_SCALE = { 0, 1.8f,  2.2f,  2.8f,  3.4f,  4.2f,  5.5f  };

        private Coroutine _currentAnim;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // 初始隐藏
            if (_vignetteImage != null) _vignetteImage.color = Color.clear;
            if (_ringImage     != null) { _ringImage.color = Color.clear; _ringImage.transform.localScale = Vector3.one; }
        }

        /// <summary>
        /// 播放指定 tier 的全屏冲击波特效（tier 1~6）
        /// </summary>
        public void PlayFlash(int tier)
        {
            int t = Mathf.Clamp(tier, 1, 6);
            if (_currentAnim != null) StopCoroutine(_currentAnim);
            _currentAnim = StartCoroutine(FlashCoroutine(t));
        }

        private IEnumerator FlashCoroutine(int tier)
        {
            float dur      = DURATION[tier];
            float halfDur  = dur * 0.5f;
            Color vCol     = VIGNETTE_COLORS[tier];
            Color rCol     = RING_COLORS[tier];
            float ringMax  = RING_SCALE[tier];

            // ── 阶段1：冲入（0 → halfDur）────────────────────────────
            float t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / halfDur);
                float ease = 1f - (1f - p) * (1f - p); // ease-out

                if (_vignetteImage != null)
                    _vignetteImage.color = new Color(vCol.r, vCol.g, vCol.b, vCol.a * ease);

                if (_ringImage != null)
                {
                    float s = Mathf.Lerp(0.3f, ringMax, ease);
                    _ringImage.transform.localScale = new Vector3(s, s, 1f);
                    _ringImage.color = new Color(rCol.r, rCol.g, rCol.b, rCol.a * (1f - ease * 0.3f));
                }
                yield return null;
            }

            // ── 阶段2：消退（halfDur → dur）──────────────────────────
            t = 0f;
            while (t < halfDur)
            {
                t += Time.deltaTime;
                float p    = Mathf.Clamp01(t / halfDur);
                float ease = p * p; // ease-in

                if (_vignetteImage != null)
                    _vignetteImage.color = new Color(vCol.r, vCol.g, vCol.b, vCol.a * (1f - ease));

                if (_ringImage != null)
                {
                    float s = Mathf.Lerp(ringMax, ringMax * 1.3f, ease);
                    _ringImage.transform.localScale = new Vector3(s, s, 1f);
                    _ringImage.color = new Color(rCol.r, rCol.g, rCol.b, rCol.a * (1f - ease));
                }
                yield return null;
            }

            // 清干净
            if (_vignetteImage != null) _vignetteImage.color = Color.clear;
            if (_ringImage     != null) { _ringImage.color = Color.clear; _ringImage.transform.localScale = Vector3.one; }
            _currentAnim = null;
        }
    }
}
