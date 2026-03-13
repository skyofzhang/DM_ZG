using UnityEngine;

/// <summary>
/// 屏幕自适应组件
/// 以屏幕高度为基准，动态将窗口调整为 1080:1920 (9:16) 竖屏比例
/// 适用于抖音直播小玩法：主播 PC 横屏显示器上展示竖屏游戏
/// </summary>
public class ScreenAdjustment : MonoBehaviour
{
    private const float REF_WIDTH  = 1080f;
    private const float REF_HEIGHT = 1920f;
    private const int   TASKBAR_OFFSET = 80; // 为任务栏预留高度

    private float _lastScreenHeight = -1f;

    void Awake()
    {
        AdjustScreen();
    }

    void Update()
    {
        // 监听屏幕高度变化（窗口缩放 / 切换分辨率）
        float h = Screen.currentResolution.height;
        if (_lastScreenHeight > 0 && !Mathf.Approximately(_lastScreenHeight, h))
        {
            AdjustScreen();
        }
    }

    private void AdjustScreen()
    {
        float screenWidth  = Screen.currentResolution.width;
        float screenHeight = Screen.currentResolution.height - TASKBAR_OFFSET;
        _lastScreenHeight  = Screen.currentResolution.height;

        // 以高度为基准，等比计算宽度，保持 9:16 竖屏比例
        float heightRatio   = screenHeight / REF_HEIGHT;
        float targetWidth   = REF_WIDTH * heightRatio;

        int w = Mathf.Clamp((int)targetWidth,  270, (int)screenWidth);
        int h = Mathf.Clamp((int)screenHeight, 480, (int)(screenWidth * REF_HEIGHT / REF_WIDTH));

        Screen.SetResolution(w, h, FullScreenMode.Windowed);
        Debug.Log($"[Screen] 分辨率调整 → {w}×{h}（显示器：{Screen.currentResolution.width}×{Screen.currentResolution.height}）");
    }
}
