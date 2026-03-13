using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CapybaraDuel.UI
{
    /// <summary>
    /// 礼物贡献排行面板 - 实时显示本周观众礼物贡献 Top10（服务端周维度）
    /// 每次收到礼物后自动刷新，点击排行按钮切换显示/隐藏
    /// </summary>
    public class GiftRankingPanelUI : MonoBehaviour
    {
        [Header("子节点引用（由 Editor 脚本自动填入）")]
        public Transform rowContainer;   // 行列表父节点
        public GameObject rowTemplate;   // 模板行（运行时隐藏）

        private readonly List<GameObject> _rowPool = new List<GameObject>();

        // 降级：rowContainer/rowTemplate 为 null 时的文字占位
        private TextMeshProUGUI _noDataText;

        private void Start()
        {
            // 隐藏模板（仅需执行一次）
            if (rowTemplate != null) rowTemplate.SetActive(false);
        }

        private void OnEnable()
        {
            EnsureReferences();
            // 每次打开时重新订阅，确保不错过数据更新
            if (GiftRankingManager.Instance != null)
            {
                GiftRankingManager.Instance.OnRankingChanged -= Refresh; // 防止重复订阅
                GiftRankingManager.Instance.OnRankingChanged += Refresh;
                Refresh(GiftRankingManager.Instance.GetTopN(10));
            }
        }

        private void OnDisable()
        {
            if (GiftRankingManager.Instance != null)
                GiftRankingManager.Instance.OnRankingChanged -= Refresh;
        }

        private void OnDestroy()
        {
            if (GiftRankingManager.Instance != null)
                GiftRankingManager.Instance.OnRankingChanged -= Refresh;
        }

        /// <summary>切换显示/隐藏</summary>
        public void Toggle()
        {
            gameObject.SetActive(!gameObject.activeSelf);
        }

        /// <summary>运行时自动查找 rowContainer 和 rowTemplate（Inspector 未赋值时的保底）</summary>
        private void EnsureReferences()
        {
            if (rowContainer == null)
            {
                rowContainer = transform.Find("RowContainer")
                    ?? transform.Find("Content")
                    ?? transform.Find("Viewport/Content")
                    ?? transform.Find("ScrollView/Viewport/Content")
                    ?? transform.Find("Rows")
                    ?? transform.Find("List");
                if (rowContainer != null)
                    Debug.Log($"[GiftRankingPanelUI] rowContainer auto-found: {rowContainer.name}");
            }

            if (rowTemplate == null)
            {
                Transform found = transform.Find("RowTemplate")
                    ?? transform.Find("Row_Template")
                    ?? transform.Find("ItemTemplate")
                    ?? transform.Find("GiftRow_Template")
                    ?? transform.Find("Row");
                if (found != null)
                {
                    rowTemplate = found.gameObject;
                    Debug.Log($"[GiftRankingPanelUI] rowTemplate auto-found: {rowTemplate.name}");
                }
                else
                {
                    // 找第一个已隐藏的子节点当模板（Inspector 里通常会隐藏模板行）
                    for (int i = 0; i < transform.childCount; i++)
                    {
                        var child = transform.GetChild(i);
                        string n = child.name.ToLower();
                        if (!child.gameObject.activeSelf &&
                            (n.Contains("row") || n.Contains("item") || n.Contains("template")))
                        {
                            rowTemplate = child.gameObject;
                            Debug.Log($"[GiftRankingPanelUI] rowTemplate found by scan: {rowTemplate.name}");
                            break;
                        }
                    }
                }
            }
        }

        private void Refresh(List<GiftRankingManager.GiftContributor> list)
        {

            // rowContainer/rowTemplate 仍为 null → 降级为纯文字
            if (rowContainer == null || rowTemplate == null)
            {
                string msg = list.Count == 0
                    ? "暂无贡献数据"
                    : string.Join("\n", list.Take(10).Select((c, i) =>
                    {
                        string coins = c.totalCoins >= 10000
                            ? $"{c.totalCoins / 10000f:F1}万积分"
                            : $"{c.totalCoins:F0}积分";
                        return $"{i + 1}. {c.playerName}  {coins}";
                    }));
                ShowFallbackText(msg);
                return;
            }

            HideFallbackText();

            // 先全部隐藏池内行
            foreach (var r in _rowPool) r.SetActive(false);

            if (list.Count == 0)
            {
                // 显示"暂无数据"占位行
                var row = GetOrCreateRow(0);
                SetRowData(row, "-", "暂无贡献数据", "");
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                var c   = list[i];
                var row = GetOrCreateRow(i);
                string coinsStr = c.totalCoins >= 10000
                    ? $"{c.totalCoins / 10000f:F1}万积分"
                    : $"{c.totalCoins:F0}积分";
                SetRowData(row, $"{i + 1}", c.playerName, coinsStr);
            }
        }

        private void ShowFallbackText(string text)
        {
            if (_noDataText == null)
            {
                var go = new GameObject("_FallbackText");
                go.transform.SetParent(transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin        = new Vector2(0.5f, 0.5f);
                rt.anchorMax        = new Vector2(0.5f, 0.5f);
                rt.pivot            = new Vector2(0.5f, 0.5f);
                rt.sizeDelta        = new Vector2(500f, 400f);
                rt.anchoredPosition = new Vector2(0f, -60f);

                _noDataText = go.AddComponent<TextMeshProUGUI>();
                _noDataText.alignment          = TextAlignmentOptions.TopLeft;
                _noDataText.fontSize           = 26f;
                _noDataText.color              = new Color(1f, 0.9f, 0.7f);
                _noDataText.enableWordWrapping  = false;
                _noDataText.overflowMode       = TextOverflowModes.Overflow;
                _noDataText.lineSpacing        = 8f;
            }
            _noDataText.text = text;
            _noDataText.gameObject.SetActive(true);
        }

        private void HideFallbackText()
        {
            if (_noDataText != null)
                _noDataText.gameObject.SetActive(false);
        }

        private GameObject GetOrCreateRow(int index)
        {
            if (index < _rowPool.Count)
            {
                _rowPool[index].SetActive(true);
                return _rowPool[index];
            }
            var newRow = Instantiate(rowTemplate, rowContainer);
            newRow.SetActive(true);
            _rowPool.Add(newRow);
            return newRow;
        }

        private void SetRowData(GameObject row, string rank, string name, string coins)
        {
            var rankTmp = row.transform.Find("RankNum")?.GetComponent<TMP_Text>();
            var nameTmp = row.transform.Find("Name")?.GetComponent<TMP_Text>();
            var coinTmp = row.transform.Find("Coins")?.GetComponent<TMP_Text>();

            if (rankTmp != null) rankTmp.text = rank;
            if (nameTmp != null) nameTmp.text = name;
            if (coinTmp != null) coinTmp.text = coins;
        }
    }
}
