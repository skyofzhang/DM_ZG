using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 一次性修复跑酷模式所有遗留问题：
/// 1. 所有障碍物 Animator 补加 Hit Trigger
/// 2. Hero Animator 补加 Impact Trigger
/// 3. TopBarUI 新字段连线到场景元素
/// 4. 隐藏旧版拔河 UI 节点
/// </summary>
public class FixParkourAll
{
    [MenuItem("CapybaraDuel/Fix Parkour All Issues")]
    public static void Execute()
    {
        int fixCount = 0;

        // ── 1. Animator 补参数 ─────────────────────────────────────────
        string[] obstacleControllers = new[]
        {
            "Assets/Animations/AC_Kpbl.controller",
            "Assets/Animations/AC_Gift2.controller",
            "Assets/Animations/AC_Gift3.controller",
            "Assets/Animations/AC_Gift4.controller",
            "Assets/Animations/AC_Gift5.controller",
            "Assets/Animations/AC_Gift6.controller",
            "Assets/Animations/AC_201_Sheep.controller",
            "Assets/Animations/AC_BigSheep.controller",
        };

        foreach (var path in obstacleControllers)
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ac == null) { Debug.LogWarning($"[FixParkour] 找不到: {path}"); continue; }

            bool added = EnsureTrigger(ac, "Hit");
            if (added) { Debug.Log($"[FixParkour] ✅ {ac.name} ← Hit Trigger 已加"); fixCount++; }
        }

        // Hero 还需要 Impact
        var kpblAC = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/AC_Kpbl.controller");
        if (kpblAC != null && EnsureTrigger(kpblAC, "Impact"))
        {
            Debug.Log("[FixParkour] ✅ AC_Kpbl ← Impact Trigger 已加");
            fixCount++;
        }

        AssetDatabase.SaveAssets();

        // ── 2. 场景 UI 修复 ─────────────────────────────────────────────
        var topBarGo = GameObject.Find("Canvas/GameUIPanel/TopBar");
        if (topBarGo == null) topBarGo = GameObject.Find("TopBar");

        if (topBarGo != null)
        {
            var topBarUI = topBarGo.GetComponent<TopBarUI>();
            if (topBarUI != null)
            {
                var so = new SerializedObject(topBarUI);

                // 2a. timerText → TimerText（TopBar 直接子节点）
                //     注意：FixParkourAll 之前漏掉了这个字段，导致计时器永远不更新
                var timerNode = topBarGo.transform.Find("TimerText");
                if (timerNode != null)
                {
                    var timerTMP = timerNode.GetComponent<TextMeshProUGUI>();
                    var propTimer = so.FindProperty("timerText");
                    if (propTimer != null && timerTMP != null && propTimer.objectReferenceValue == null)
                    {
                        propTimer.objectReferenceValue = timerTMP;
                        fixCount++;
                        Debug.Log("[FixParkour] ✅ timerText → TimerText");
                    }
                }
                else
                {
                    Debug.LogWarning("[FixParkour] 找不到 TopBar/TimerText 节点");
                }

                // 2b. heroDistanceText → LeftForceText（在 TopBar 内搜索，而非 GameUIPanel）
                WireField(so, "heroDistanceText",
                    FindTMPText(topBarGo.transform, "LeftForceText"),
                    "heroDistanceText", ref fixCount);

                // 2c. distToGoalText → RightForceText
                WireField(so, "distToGoalText",
                    FindTMPText(topBarGo.transform, "RightForceText"),
                    "distToGoalText", ref fixCount);

                // 2d. progressBarLeft → BarLeft
                var barLeft = FindImage(topBarGo.transform, "BarLeft");
                var propLeft = so.FindProperty("progressBarLeft");
                if (propLeft != null && barLeft != null && propLeft.objectReferenceValue == null)
                {
                    propLeft.objectReferenceValue = barLeft;
                    fixCount++;
                    Debug.Log("[FixParkour] ✅ progressBarLeft → BarLeft");
                }

                // 2e. progressBarRight → BarRight
                var barRight = FindImage(topBarGo.transform, "BarRight");
                var propRight = so.FindProperty("progressBarRight");
                if (propRight != null && barRight != null && propRight.objectReferenceValue == null)
                {
                    propRight.objectReferenceValue = barRight;
                    fixCount++;
                    Debug.Log("[FixParkour] ✅ progressBarRight → BarRight");
                }

                so.ApplyModifiedProperties();

                // 2f. 更新 LeftForceText 默认文字（距离起始值）
                UpdateText(topBarGo.transform, "LeftForceText", "0.0m");
                // RightForceText 初始显示目标距离，由 TopBarUI 动态更新，不强制重置
            }
            else
            {
                Debug.LogWarning("[FixParkour] TopBar 上没有 TopBarUI 组件");
            }
        }
        else
        {
            Debug.LogWarning("[FixParkour] 找不到 TopBar GameObject");
        }

        // ── 3. 隐藏旧版拔河 UI 节点 ──────────────────────────────────────
        string[] toHide = new[]
        {
            "Canvas/GameUIPanel/LeftPlayerList",
            "Canvas/GameUIPanel/RightPlayerList",
            "Canvas/GameUIPanel/WinStreakLeftBg",
            "Canvas/GameUIPanel/WinStreakLeft",
            "Canvas/GameUIPanel/WinStreakRightBg",
            "Canvas/GameUIPanel/WinStreakRight",
            "Canvas/GameUIPanel/TopBar/ScorePoolBg",
            "Canvas/GameUIPanel/TopBar/ScorePoolText",
            "Canvas/GameUIPanel/TopBar/TopBarBg/LeftEndMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/CenterMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/RightEndMarker",
            "Canvas/GameUIPanel/TopBar/TopBarBg/PosIndicator",
        };

        foreach (var path in toHide)
        {
            var go = GameObject.Find(path);
            if (go != null && go.activeSelf)
            {
                go.SetActive(false);
                Debug.Log($"[FixParkour] 隐藏: {path}");
                fixCount++;
            }
        }

        // ── 4. 清空 CountdownPanel 子节点的 TMP 占位文字 ─────────────────
        // 用 Resources.FindObjectsOfTypeAll 确保找到非激活对象
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "CountdownPanel" && go.scene.IsValid())
            {
                foreach (var tmp in go.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    if (!string.IsNullOrEmpty(tmp.text))
                    {
                        tmp.text = "";
                        EditorUtility.SetDirty(tmp.gameObject);
                        fixCount++;
                        Debug.Log($"[FixParkour] ✅ CountdownPanel/{tmp.gameObject.name} 占位文字已清空");
                    }
                }
            }
        }

        // ── 5. 标记 Scene 脏 ──────────────────────────────────────────────
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log($"[FixParkour] ✅ 完成，共修复 {fixCount} 项");
    }

    // ── 辅助方法 ──────────────────────────────────────────────────────────

    static bool EnsureTrigger(AnimatorController ac, string paramName)
    {
        foreach (var p in ac.parameters)
            if (p.name == paramName) return false; // 已存在

        ac.AddParameter(paramName, AnimatorControllerParameterType.Trigger);
        EditorUtility.SetDirty(ac);
        return true;
    }

    static TMP_Text FindTMPText(Transform parent, string name)
    {
        if (parent == null) return null;
        var t = parent.Find(name);
        if (t == null)
        {
            // 深度搜索
            foreach (var child in parent.GetComponentsInChildren<TMP_Text>(true))
                if (child.name == name) return child;
            return null;
        }
        return t.GetComponent<TMP_Text>();
    }

    static Image FindImage(Transform root, string name)
    {
        foreach (var img in root.GetComponentsInChildren<Image>(true))
            if (img.name == name) return img;
        return null;
    }

    static void WireField(SerializedObject so, string propName, TMP_Text target, string label, ref int count)
    {
        if (target == null) return;
        var prop = so.FindProperty(propName);
        if (prop == null || prop.objectReferenceValue != null) return;
        prop.objectReferenceValue = target;
        count++;
        Debug.Log($"[FixParkour] ✅ {label} → {target.name}");
    }

    static void UpdateText(Transform parent, string name, string text)
    {
        if (parent == null) return;
        var tmp = FindTMPText(parent, name);
        if (tmp != null && tmp.text != text)
        {
            tmp.text = text;
            EditorUtility.SetDirty(tmp.gameObject);
        }
    }
}
