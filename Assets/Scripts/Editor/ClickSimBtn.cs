using UnityEngine;
using UnityEngine.UI;

public class ClickSimBtn
{
    public static string Execute()
    {
        var go = GameObject.Find("BtnSimulate");
        if (go == null)
        {
            // 也尝试全路径
            var canvas = GameObject.Find("Canvas");
            if (canvas != null)
            {
                var t = canvas.transform.Find("BottomBar/BtnSimulate");
                if (t != null) go = t.gameObject;
            }
        }
        if (go == null) return "BtnSimulate not found";

        var btn = go.GetComponent<Button>();
        if (btn == null) return "Button component not found";

        btn.onClick.Invoke();
        return $"BtnSimulate clicked, active={go.activeSelf}";
    }
}
