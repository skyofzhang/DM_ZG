using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class DiagnosePanels
{
    [MenuItem("CapybaraDuel/Diagnose Panels")]
    public static void Execute()
    {
        // 1. 找 UIManager 并诊断 countdownPanel 引用
        var uiMgr = Object.FindObjectOfType<UIManager>(true);
        if (uiMgr == null) { Debug.LogError("[Diag] UIManager not found"); return; }

        var so = new SerializedObject(uiMgr);
        var cpProp = so.FindProperty("countdownPanel");
        if (cpProp != null && cpProp.objectReferenceValue != null)
        {
            var cpObj = cpProp.objectReferenceValue as GameObject;
            Debug.Log($"[Diag] UIManager.countdownPanel → {cpObj.name} @ path: {GetPath(cpObj.transform)}");

            // 枚举所有子组件
            foreach (var comp in cpObj.GetComponentsInChildren<Component>(true))
                Debug.Log($"[Diag]   Component: {comp.GetType().FullName} on {comp.gameObject.name}");
        }

        // 2. 场景中所有 CountdownPanel 名称的对象
        var allGos = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (var go in allGos)
        {
            if (go.name == "CountdownPanel" && go.scene.IsValid())
            {
                Debug.Log($"[Diag] Found CountdownPanel at: {GetPath(go.transform)}, active={go.activeSelf}");
                foreach (var c in go.GetComponents<Component>())
                    Debug.Log($"[Diag]   └ {c.GetType().FullName}");
                Debug.Log($"[Diag]   childCount={go.transform.childCount}");
            }
        }

        // 3. Managers 父节点 → DontDestroyOnLoad 原因
        var gm = Object.FindObjectOfType<GameManager>(true);
        if (gm) Debug.Log($"[Diag] GameManager.parent={( gm.transform.parent ? gm.transform.parent.name : "ROOT")}");

        var allMBs = Object.FindObjectsOfType<MonoBehaviour>(true);
        foreach (var m in allMBs)
        {
            var t = m.GetType().Name;
            if (t == "NetworkManager" || t == "AudioManager")
                Debug.Log($"[Diag] {t}.parent={(m.transform.parent ? m.transform.parent.name : "ROOT")}");
        }
    }

    static string GetPath(Transform t)
    {
        if (t.parent == null) return t.name;
        return GetPath(t.parent) + "/" + t.name;
    }
}
