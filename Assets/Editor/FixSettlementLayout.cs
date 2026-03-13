using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public class FixSettlementLayout
{
    public static void Execute()
    {
        // GameObject.Find 无法找到非激活对象，改用全场景搜索
        GameObject panel = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "SettlementPanel" && go.scene.isLoaded)
            { panel = go; break; }
        }
        if (panel == null) { Debug.LogError("[Settlement] SettlementPanel not found"); return; }

        var ui = panel.GetComponent<SettlementUI>();
        if (ui == null) { Debug.LogError("[Settlement] SettlementUI not found"); return; }

        // 1. 隐藏右列 + 积分区
        SetActive(panel, "RightRankColumn", false);
        SetActive(panel, "ScoreDistArea",   false);

        // 2. 左列居中扩宽
        var leftCol = panel.transform.Find("LeftRankColumn");
        if (leftCol != null)
        {
            var rt = leftCol.GetComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0.04f, rt.anchorMin.y);
            rt.anchorMax        = new Vector2(0.96f, rt.anchorMax.y);
            rt.anchoredPosition = new Vector2(0, rt.anchoredPosition.y);
            rt.sizeDelta        = new Vector2(0, rt.sizeDelta.y);

            var titleGo = leftCol.Find("LeftRankTitle");
            if (titleGo != null)
            {
                var tmp = titleGo.GetComponent<TextMeshProUGUI>();
                if (tmp != null) { tmp.text = "礼物贡献榜"; ui.leftRankTitle = tmp; }
            }
        }

        // 3. 创建 StatsBar（复用或新建）
        var oldBar = panel.transform.Find("StatsBar");
        if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);

        var bar = new GameObject("StatsBar");
        bar.transform.SetParent(panel.transform, false);
        var barRT = bar.AddComponent<RectTransform>();
        barRT.anchorMin        = new Vector2(0f, 0.62f);
        barRT.anchorMax        = new Vector2(1f, 0.72f);
        barRT.offsetMin        = new Vector2(20, 0);
        barRT.offsetMax        = new Vector2(-20, 0);
        barRT.anchoredPosition = Vector2.zero;
        var hg = bar.AddComponent<HorizontalLayoutGroup>();
        hg.spacing              = 10;
        hg.childAlignment       = TextAnchor.MiddleCenter;
        hg.childForceExpandWidth = true;
        hg.padding              = new RectOffset(8, 8, 4, 4);

        var distTMP = MakeLabel(bar.transform, "FinalDistanceText", "0 m");
        var diffTMP = MakeLabel(bar.transform, "DifficultyText",    "困难");
        var collTMP = MakeLabel(bar.transform, "CollisionsText",    "碰撞 0 次");

        // 4. 连线 SettlementUI 字段
        var so = new SerializedObject(ui);
        so.FindProperty("finalDistanceText") .objectReferenceValue = distTMP;
        so.FindProperty("difficultyText")    .objectReferenceValue = diffTMP;
        so.FindProperty("totalCollisionsText").objectReferenceValue = collTMP;

        // MVP
        var mvp = panel.transform.Find("MVPArea");
        if (mvp != null)
        {
            Bind(so, "mvpNameText",         mvp.Find("MVPNameBar/MVPName"),        typeof(TMP_Text));
            Bind(so, "mvpContributionText", mvp.Find("MVPContribution"),            typeof(TMP_Text));
            Bind(so, "mvpAvatarImage",      mvp.Find("MVPAvatarFrame/MVPAvatar"),   typeof(Image));
        }

        // WinnerText → resultTitleText
        var winnerGo = panel.transform.Find("WinnerText");
        if (winnerGo != null)
        {
            var tmp = winnerGo.GetComponent<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text       = "游戏结束！";
                ui.winnerText  = tmp;
                so.FindProperty("resultTitleText").objectReferenceValue = tmp;
            }
        }

        // BtnRestart
        var btn = panel.transform.Find("BtnRestart");
        if (btn != null) so.FindProperty("restartButton").objectReferenceValue = btn.GetComponent<Button>();

        so.ApplyModifiedProperties();

        // 5. 标记场景已更改（需手动 Ctrl+S 保存）
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("[Settlement] ✅ 布局改造完成 — 右列隐藏 / 左列居中 / StatsBar 创建 / 字段全部连线");
    }

    static void SetActive(GameObject parent, string name, bool active)
    {
        var t = parent.transform.Find(name);
        if (t != null) t.gameObject.SetActive(active);
    }

    static void Bind(SerializedObject so, string prop, Transform t, System.Type type)
    {
        if (t == null) return;
        var comp = t.GetComponent(type);
        if (comp != null) so.FindProperty(prop).objectReferenceValue = comp;
    }

    static TMP_Text MakeLabel(Transform parent, string name, string text)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 44);
        go.AddComponent<Image>().color = new Color(0, 0, 0, 0.4f);

        var child = new GameObject("T");
        child.transform.SetParent(go.transform, false);
        var crt = child.AddComponent<RectTransform>();
        crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(6, 0); crt.offsetMax = new Vector2(-6, 0);
        var tmp = child.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = 30;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        return tmp;
    }
}
