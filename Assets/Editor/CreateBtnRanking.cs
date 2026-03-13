using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;

/// <summary>
/// 在 GameUIPanel 的 BtnSettings 左侧新建 BtnRanking 排行按钮
/// </summary>
public static class CreateBtnRanking
{
    public static string Execute()
    {
        var gameUIPanel = GameObject.Find("Canvas/GameUIPanel");
        if (gameUIPanel == null) return "❌ Canvas/GameUIPanel not found";

        // 已存在则直接重新连线
        var existing = gameUIPanel.transform.Find("BtnRanking");
        GameObject btnGo;
        if (existing != null)
        {
            btnGo = existing.gameObject;
            Debug.Log("[CreateBtnRanking] BtnRanking 已存在，重新连线");
        }
        else
        {
            // 1. 创建按钮对象
            btnGo = new GameObject("BtnRanking");
            btnGo.transform.SetParent(gameUIPanel.transform, false);

            // 2. RectTransform：与 BtnSettings 对称，紧靠其左侧（间隔10px）
            //    BtnSettings: anchor(1,1), pivot(1,1), anchoredPos(-15,-50), size(110,110)
            //    BtnRanking 放在 BtnSettings 左边 10px 处
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin        = new Vector2(1f, 1f);
            rt.anchorMax        = new Vector2(1f, 1f);
            rt.pivot            = new Vector2(1f, 1f);
            rt.sizeDelta        = new Vector2(110f, 110f);
            rt.anchoredPosition = new Vector2(-135f, -50f);  // -15 - 110 - 10

            // 3. 背景图（复用 btn_settings_bg.png）
            var img = btnGo.AddComponent<Image>();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/BattleUI/btn_settings_bg.png");
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
            }
            img.raycastTarget = true;

            // 4. Button 组件
            btnGo.AddComponent<Button>();

            // 5. 文字标签"排行"
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(btnGo.transform, false);
            var lrt = labelGo.AddComponent<RectTransform>();
            lrt.anchorMin        = Vector2.zero;
            lrt.anchorMax        = Vector2.one;
            lrt.offsetMin        = Vector2.zero;
            lrt.offsetMax        = Vector2.zero;
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text      = "排行";
            tmp.fontSize  = 24f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            // 加载中文字体，避免方块乱码
            var chFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Resources/Fonts/ChineseFont SDF.asset");
            if (chFont != null) tmp.font = chFont;

            // 6. 调整兄弟顺序紧靠 BtnSettings 前
            var btnSettings = gameUIPanel.transform.Find("BtnSettings");
            if (btnSettings != null)
                btnGo.transform.SetSiblingIndex(btnSettings.GetSiblingIndex());
        }

        // 7. 运行时连线：Wire onClick → RankingPanelUI.ShowGiftRanking()
        //    (运行时由 UIManager.WireTopBarButtons 处理，此处在编辑器模式下无法绑定 instance 方法)
        //    只确保按钮存在且 active，Runtime 时由代码自动绑定。
        btnGo.SetActive(true);

        EditorUtility.SetDirty(gameUIPanel);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return $"✅ BtnRanking 已创建/更新，位于 BtnSettings 左侧 → Ctrl+S 保存场景\n" +
               $"   onClick 在 Play Mode 由 UIManager.WireTopBarButtons() 自动绑定 → RankingPanelUI.ShowGiftRanking()";
    }
}
