using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using CapybaraDuel.Core;

namespace CapybaraDuel.UI
{
    /// <summary>
    /// VIP入场视频公告
    /// 触发条件：玩家在本局游戏中第一次送礼物时播放
    /// 条件：该玩家为周榜/月榜前20名（来自服务器 player_joined 的 vipRank 字段）
    /// 第1-3名：全屏视频；第4-20名：半屏叠加视频
    /// </summary>
    public class VIPAnnouncementUI : MonoBehaviour
    {
        [Header("Text Overlay")]
        public TextMeshProUGUI announcementText;
        public CanvasGroup canvasGroup;

        [Header("Video Display")]
        [Tooltip("播放入场视频的 RawImage（场景预创建）")]
        public RawImage videoDisplay;
        [Tooltip("视频容器的 CanvasGroup（控制淡入淡出）")]
        public CanvasGroup videoCanvasGroup;

        [Header("VIP Entry Videos - Weekly")]
        [SerializeField] private VideoClip weeklyRank1Clip;
        [SerializeField] private VideoClip weeklyRank2Clip;
        [SerializeField] private VideoClip weeklyRank3Clip;
        [SerializeField] private VideoClip weeklyRank4_10Clip;
        [SerializeField] private VideoClip weeklyRank11_20Clip;

        [Header("VIP Entry Videos - Monthly")]
        [SerializeField] private VideoClip monthlyRank1Clip;
        [SerializeField] private VideoClip monthlyRank2Clip;
        [SerializeField] private VideoClip monthlyRank3Clip;
        [SerializeField] private VideoClip monthlyRank4_10Clip;
        [SerializeField] private VideoClip monthlyRank11_20Clip;

        [Header("Config")]
        public float fadeInDuration  = 0.5f;
        public float fadeOutDuration = 1f;

        // 本局已触发过入场的玩家（防重复）
        private HashSet<string> _triggeredThisSession = new HashSet<string>();
        // 缓存 player_joined 带来的 VIP 信息
        private Dictionary<string, PlayerJoinedData> _vipCache = new Dictionary<string, PlayerJoinedData>();

        private const int MAX_QUEUE = 3;
        private Queue<System.Action> _queue = new Queue<System.Action>();
        private bool _isShowing = false;

        private VideoPlayer _videoPlayer;
        private RenderTexture _renderTexture;
        private bool _isVideoPlaying = false;
        private float _videoMaxDuration = 15f;

        private TMP_FontAsset _chineseFont;
        private static readonly Color COL_GOLD = new Color(1f, 0.84f, 0f);

        // ── 生命周期 ──────────────────────────────────────────────────────────

        private void Start()
        {
            _chineseFont = Resources.Load<TMP_FontAsset>("Fonts/ChineseFont SDF");
            if (canvasGroup)      canvasGroup.alpha = 0;
            if (videoCanvasGroup) videoCanvasGroup.alpha = 0;
            if (videoDisplay)     videoDisplay.enabled = false;

            GameManager.OnPlayerJoined += HandlePlayerJoined;
            GameManager.OnGiftReceived += HandleGiftReceived;
            GameManager.OnRunEnded     += _ => ResetSession();
        }

        private void OnDisable()
        {
            if (_videoPlayer != null) _videoPlayer.targetTexture = null;
            if (videoDisplay  != null) videoDisplay.texture = null;
        }

        private void OnDestroy()
        {
            GameManager.OnPlayerJoined -= HandlePlayerJoined;
            GameManager.OnGiftReceived -= HandleGiftReceived;
            GameManager.OnRunEnded     -= _ => ResetSession();
            CleanupVideo();
        }

        // ── 事件处理 ──────────────────────────────────────────────────────────

        /// <summary>缓存玩家 VIP 信息（player_joined 消息中已含周榜/月榜排名）</summary>
        private void HandlePlayerJoined(PlayerJoinedData data)
        {
            if (data == null || string.IsNullOrEmpty(data.playerId)) return;
            if (data.isVip && data.vipRank >= 1 && data.vipRank <= 20)
                _vipCache[data.playerId] = data;
        }

        /// <summary>玩家本局首次送礼物时触发入场视频</summary>
        private void HandleGiftReceived(GiftReceivedData data)
        {
            if (data == null || string.IsNullOrEmpty(data.playerId)) return;
            if (!gameObject.activeInHierarchy) return;
            if (_triggeredThisSession.Contains(data.playerId)) return;  // 本局已触发过
            if (_queue.Count >= MAX_QUEUE) return;

            _triggeredThisSession.Add(data.playerId);

            // 查 VIP 缓存
            if (!_vipCache.TryGetValue(data.playerId, out var vipData)) return;
            if (vipData.vipRank < 1 || vipData.vipRank > 20) return;

            float playDuration;
            var clip = GetEntryClip(vipData.vipType, vipData.vipRank, out playDuration);
            if (clip == null) return;

            var capturedClip    = clip;
            var capturedDur     = playDuration;
            var capturedVipData = vipData;
            _queue.Enqueue(() => PlayEntryVideo(capturedClip, capturedVipData, capturedDur));

            if (!_isShowing)
                StartCoroutine(ProcessQueue());
        }

        /// <summary>每局游戏开始时重置已触发记录</summary>
        private void ResetSession()
        {
            _triggeredThisSession.Clear();
        }

        // ── 队列处理 ──────────────────────────────────────────────────────────

        private IEnumerator ProcessQueue()
        {
            _isShowing = true;
            while (_queue.Count > 0)
            {
                _queue.Dequeue()?.Invoke();
                if (_isVideoPlaying)
                    yield return VideoPlaySequence();
                yield return new WaitForSeconds(0.3f);
            }
            _isShowing = false;
        }

        // ── 视频播放 ──────────────────────────────────────────────────────────

        private VideoClip GetEntryClip(string vipType, int vipRank, out float playDuration)
        {
            playDuration = 15f;
            bool monthly = vipType == "monthly";

            if (vipRank == 1)
            {
                playDuration = monthly ? 11f : 14f;
                return monthly ? monthlyRank1Clip : monthlyRank1Clip;
            }
            if (vipRank == 2)
            {
                playDuration = 13f;
                return monthly ? monthlyRank2Clip : monthlyRank2Clip;
            }
            if (vipRank == 3)
            {
                playDuration = monthly ? 9f : 11f;
                return monthly ? monthlyRank3Clip : monthlyRank3Clip;
            }
            if (vipRank <= 10)
            {
                playDuration = 6f;
                return monthly ? monthlyRank4_10Clip : monthlyRank4_10Clip;
            }
            // 11-20
            playDuration = monthly ? 5f : 7f;
            return monthly ? monthlyRank11_20Clip : monthlyRank11_20Clip;
        }

        private void PlayEntryVideo(VideoClip clip, PlayerJoinedData vipData, float maxDuration)
        {
            _videoMaxDuration = maxDuration;
            if (videoDisplay == null) return;

            CleanupVideo();

            int w = clip.width  > 0 ? (int)clip.width  : 1080;
            int h = clip.height > 0 ? (int)clip.height : 1920;
            _renderTexture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            _renderTexture.Create();

            // 清为透明
            var prev = RenderTexture.active;
            RenderTexture.active = _renderTexture;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = prev;

            videoDisplay.texture = _renderTexture;
            videoDisplay.color   = Color.white;
            videoDisplay.enabled = true;

            if (_videoPlayer == null)
                _videoPlayer = gameObject.AddComponent<VideoPlayer>();

            _videoPlayer.clip           = clip;
            _videoPlayer.renderMode     = VideoRenderMode.RenderTexture;
            _videoPlayer.targetTexture  = _renderTexture;
            _videoPlayer.isLooping      = false;
            _videoPlayer.playOnAwake    = false;
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            _videoPlayer.skipOnDrop     = true;
            _videoPlayer.Play();
            _isVideoPlaying = true;

            // 文字叠加
            if (announcementText != null)
            {
                string title = !string.IsNullOrEmpty(vipData.vipTitle) ? vipData.vipTitle : $"第{vipData.vipRank}名";
                announcementText.text = $"<size=32>{title}</size>\n<size=48>{vipData.playerName}</size>\n<size=36>驾到!</size>";
                announcementText.color = COL_GOLD;
                if (_chineseFont != null) announcementText.font = _chineseFont;
            }

            Debug.Log($"[VIP] 入场视频: {vipData.playerName} ({vipData.vipType} #{vipData.vipRank}) clip={clip.name} dur={maxDuration}s");
        }

        private IEnumerator VideoPlaySequence()
        {
            // 淡入
            if (videoCanvasGroup) StartCoroutine(FadeGroup(videoCanvasGroup, 0, 1, fadeInDuration));
            yield return FadeCanvasGroup(0, 1, fadeInDuration);

            // 等视频播完或达到时长上限
            float waited = 0f;
            while (_videoPlayer != null && _videoPlayer.isPlaying && waited < _videoMaxDuration)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            // 淡出
            if (videoCanvasGroup) StartCoroutine(FadeGroup(videoCanvasGroup, 1, 0, fadeOutDuration));
            yield return FadeCanvasGroup(1, 0, fadeOutDuration);

            CleanupVideo();
        }

        private void CleanupVideo()
        {
            _isVideoPlaying = false;
            if (_videoPlayer != null)
            {
                _videoPlayer.Stop();
                _videoPlayer.clip          = null;
                _videoPlayer.targetTexture = null;
            }
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
                _renderTexture = null;
            }
            if (videoDisplay != null)
            {
                videoDisplay.texture = null;
                videoDisplay.enabled = false;
            }
            if (videoCanvasGroup != null) videoCanvasGroup.alpha = 0;
        }

        /// <summary>强制停止（游戏结束/重置时由外部调用）</summary>
        public void ForceCleanup()
        {
            StopAllCoroutines();
            _queue.Clear();
            CleanupVideo();
            if (canvasGroup)      canvasGroup.alpha = 0;
            if (videoCanvasGroup) videoCanvasGroup.alpha = 0;
            _isShowing      = false;
            _isVideoPlaying = false;
        }

        // ── 工具 ─────────────────────────────────────────────────────────────

        private IEnumerator FadeCanvasGroup(float from, float to, float duration)
        {
            if (canvasGroup == null) yield break;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            canvasGroup.alpha = to;
        }

        private IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float elapsed = 0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(from, to, elapsed / duration);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
