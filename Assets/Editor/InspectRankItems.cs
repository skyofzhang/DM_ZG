using UnityEngine;
using UnityEditor;

public class InspectRankItems
{
    [MenuItem("CapybaraDuel/Inspect RankItems")]
    public static void Execute()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null) { Debug.LogError("Canvas not found"); return; }

        var rankingPanel = canvas.transform.Find("RankingPanel");
        if (rankingPanel == null) { Debug.LogError("RankingPanel not found"); return; }

        var listArea = rankingPanel.Find("ListArea");
        if (listArea == null) { Debug.LogError("ListArea not found"); return; }

        for (int i = 0; i < listArea.childCount; i++)
        {
            var item = listArea.GetChild(i);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"=== {item.name} (children: {item.childCount}) ===");
            for (int j = 0; j < item.childCount; j++)
            {
                var child = item.GetChild(j);
                var comps = string.Join(", ", System.Array.ConvertAll(child.GetComponents<Component>(), c => c.GetType().Name));
                sb.AppendLine($"  [{j}] {child.name}  ({comps})");
            }
            Debug.Log(sb.ToString());
        }
    }
}
