using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.Text;

public static class CheckGiftRows
{
    public static string Execute()
    {
        var sb = new StringBuilder();
        var panel = GameObject.Find("Canvas/GameUIPanel/GiftInfoPanel");
        if (panel == null) return "GiftInfoPanel NOT FOUND";

        sb.AppendLine($"GiftInfoPanel active={panel.activeSelf}, childCount={panel.transform.childCount}");
        for (int i = 0; i < panel.transform.childCount; i++)
        {
            var child = panel.transform.GetChild(i);
            sb.AppendLine($"  [{i}] {child.name} active={child.gameObject.activeSelf} childCount={child.childCount}");
            // 检查Text内容
            var txt = child.GetComponent<Text>();
            if (txt != null) sb.AppendLine($"      Text='{txt.text}' fontSize={txt.fontSize}");
            var tmp = child.GetComponent<TMPro.TextMeshProUGUI>();
            if (tmp != null) sb.AppendLine($"      TMP='{tmp.text}' fontSize={tmp.fontSize}");
            // 检查子节点
            for (int j = 0; j < child.childCount; j++)
            {
                var gc = child.GetChild(j);
                sb.AppendLine($"    子[{j}] {gc.name} active={gc.gameObject.activeSelf}");
                var gtxt = gc.GetComponent<Text>();
                if (gtxt != null) sb.AppendLine($"           Text='{gtxt.text}'");
                var img = gc.GetComponent<Image>();
                if (img != null) sb.AppendLine($"           Image sprite={img.sprite?.name}");
            }
        }
        return sb.ToString();
    }
}
