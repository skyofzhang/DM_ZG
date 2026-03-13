using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using CapybaraDuel.VFX;

/// <summary>
/// 一键搭建礼物特效所需的场景节点：
///   Canvas/GiftFlashLayer/Vignette  (Image, 全屏边缘光晕)
///   Canvas/GiftFlashLayer/Ring      (Image, 中央扩散环)
///   [Managers]/GiftEffectController (挂 GiftEffectController)
///   MainCamera/CameraShake          (已存在则跳过)
/// </summary>
public class SetupGiftEffects
{
    [MenuItem("CapybaraDuel/Setup Gift Effects")]
    public static void Execute()
    {
        // ── 1. 找 Canvas ─────────────────────────────────────────────
        var canvasGo = GameObject.Find("Canvas");
        if (canvasGo == null)
        {
            Debug.LogError("[GiftEffects] 找不到 Canvas，请先确保场景中有 Canvas");
            return;
        }
        var canvas = canvasGo.GetComponent<Canvas>();

        // ── 2. 创建 GiftFlashLayer（先销毁旧的再重建，保证是 RectTransform）
        var oldLayer = canvasGo.transform.Find("GiftFlashLayer")?.gameObject;
        if (oldLayer != null) Object.DestroyImmediate(oldLayer);

        var layerGo = new GameObject("GiftFlashLayer", typeof(RectTransform));
        layerGo.transform.SetParent(canvasGo.transform, false);

        // RectTransform 全屏
        var layerRect = (RectTransform)layerGo.transform;
        layerRect.anchorMin    = Vector2.zero;
        layerRect.anchorMax    = Vector2.one;
        layerRect.offsetMin    = Vector2.zero;
        layerRect.offsetMax    = Vector2.zero;

        // 确保层级在最上方（不挡 UI 交互，只做视觉）
        layerGo.transform.SetAsLastSibling();

        // CanvasGroup 设 blocksRaycasts=false，不拦截点击
        var cg = layerGo.GetComponent<CanvasGroup>();
        if (cg == null) cg = layerGo.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable   = false;

        // ── 3. Vignette Image（全屏边缘光晕）────────────────────────
        var vigGo = new GameObject("Vignette", typeof(RectTransform));
        vigGo.transform.SetParent(layerGo.transform, false);
        var vigRect = (RectTransform)vigGo.transform;
        vigRect.anchorMin  = Vector2.zero;
        vigRect.anchorMax  = Vector2.one;
        vigRect.offsetMin  = Vector2.zero;
        vigRect.offsetMax  = Vector2.zero;
        var vigImg = vigGo.GetComponent<Image>();
        if (vigImg == null) vigImg = vigGo.AddComponent<Image>();
        vigImg.color       = Color.clear;
        vigImg.raycastTarget = false;

        // 用 Radial 渐变精灵（若没有内置精灵则用白色 Image，代码控颜色）
        // 找 Unity 内置圆形精灵 UISprite
        var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (uiSprite != null)
        {
            vigImg.sprite = uiSprite;
            vigImg.type   = Image.Type.Sliced;
        }

        // ── 4. Ring Image（中央扩散环）──────────────────────────────
        var ringGo = new GameObject("Ring", typeof(RectTransform));
        ringGo.transform.SetParent(layerGo.transform, false);
        var ringRect = (RectTransform)ringGo.transform;
        ringRect.anchorMin   = new Vector2(0.5f, 0.5f);
        ringRect.anchorMax   = new Vector2(0.5f, 0.5f);
        ringRect.pivot       = new Vector2(0.5f, 0.5f);
        ringRect.sizeDelta   = new Vector2(400f, 400f);
        ringRect.anchoredPosition = Vector2.zero;
        var ringImg = ringGo.GetComponent<Image>();
        if (ringImg == null) ringImg = ringGo.AddComponent<Image>();
        ringImg.color        = Color.clear;
        ringImg.raycastTarget = false;
        if (uiSprite != null)
        {
            ringImg.sprite = uiSprite;
            ringImg.type   = Image.Type.Sliced;
        }

        // ── 5. 挂 GiftFlashUI 并赋值 ─────────────────────────────────
        var flashUI = layerGo.GetComponent<GiftFlashUI>();
        if (flashUI == null) flashUI = layerGo.AddComponent<GiftFlashUI>();
        // 用 SerializedObject 赋值私有字段
        var so = new SerializedObject(flashUI);
        so.FindProperty("_vignetteImage").objectReferenceValue = vigImg;
        so.FindProperty("_ringImage").objectReferenceValue     = ringImg;
        so.ApplyModifiedProperties();

        // ── 6. GiftEffectController（挂在 Managers 节点）────────────
        var managersGo = GameObject.Find("[Managers]") ?? new GameObject("[Managers]");
        if (managersGo.GetComponent<GiftEffectController>() == null)
            managersGo.AddComponent<GiftEffectController>();

        // ── 7. CameraShake（挂在主摄像机）──────────────────────────
        var mainCam = Camera.main;
        if (mainCam != null && mainCam.GetComponent<CameraShake>() == null)
        {
            mainCam.gameObject.AddComponent<CameraShake>();
            Debug.Log("[GiftEffects] ✅ CameraShake 已添加到 Main Camera");
        }

        // ── 8. 标记场景已修改 ────────────────────────────────────────
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[GiftEffects] ✅ 礼物特效节点搭建完成！\n" +
                  "  Canvas/GiftFlashLayer (GiftFlashUI)\n" +
                  "    ├─ Vignette\n" +
                  "    └─ Ring\n" +
                  "  [Managers]/GiftEffectController\n" +
                  "  MainCamera/CameraShake\n" +
                  "请 Ctrl+S 保存场景后进入 Play Mode 测试");
    }
}
