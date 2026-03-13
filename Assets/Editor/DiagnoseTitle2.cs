using UnityEngine;
using TMPro;
using UnityEditor;

public class DiagnoseTitle2
{
    public static void Execute()
    {
        var go = FindGO("Canvas/SettlementPanel/LeftRankColumn/LeftRankTitle");
        if (go == null) { Debug.LogError("[D2] LeftRankTitle not found"); return; }

        Debug.Log($"[D2] activeSelf={go.activeSelf} activeInHierarchy={go.activeInHierarchy}");
        Debug.Log($"[D2] localScale={go.transform.localScale}");

        // CanvasGroup 链条检查
        var t = go.transform;
        while (t != null)
        {
            var cg = t.GetComponent<CanvasGroup>();
            if (cg != null)
                Debug.Log($"[D2] CanvasGroup on {t.name}: alpha={cg.alpha} interactable={cg.interactable} blocksRaycasts={cg.blocksRaycasts}");
            t = t.parent;
        }

        // TMP 详细信息
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            Debug.Log($"[D2] TMP found: text='{tmp.text}' color={tmp.color} fontSize={tmp.fontSize} enabled={tmp.enabled}");
            Debug.Log($"[D2] TMP material={tmp.fontMaterial?.name} alpha={tmp.alpha}");
        }
        else
        {
            Debug.LogError("[D2] NO TMP component on LeftRankTitle!");
            // 列出所有组件
            foreach (var c in go.GetComponents<Component>())
                Debug.Log($"[D2]   component: {c.GetType().FullName}");
        }

        // CanvasRenderer
        var cr = go.GetComponent<CanvasRenderer>();
        if (cr != null)
            Debug.Log($"[D2] CanvasRenderer cull={cr.cull} hasRectClipping={cr.hasRectClipping}");
    }

    static GameObject FindGO(string path)
    {
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.scene.isLoaded && GetPath(go.transform) == path)
                return go;
        return null;
    }

    static string GetPath(Transform t)
    {
        return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
