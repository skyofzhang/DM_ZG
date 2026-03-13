using UnityEngine;
using UnityEngine.UI;

public class ClickConnect
{
    public static string Execute()
    {
        var btn = GameObject.Find("BtnConnect");
        if (btn == null) return "BtnConnect not found";

        var button = btn.GetComponent<Button>();
        if (button == null) return "No Button component on BtnConnect";

        button.onClick.Invoke();
        return "BtnConnect.onClick.Invoke() called";
    }
}
