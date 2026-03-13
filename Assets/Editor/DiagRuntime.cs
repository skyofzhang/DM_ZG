using UnityEngine;
using System.Reflection;
using CapybaraDuel.Core;

/// <summary>运行时诊断距离计数器（Play Mode 可用，不依赖 EditorAPI）</summary>
public static class DiagRuntime
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Runtime Distance Diag ===");

        // 1. GameManager
        var gm = GameManager.Instance;
        if (gm != null)
        {
            sb.AppendLine($"GM state={gm.CurrentState}, IsRunning={gm.IsRunning}");
            var hero = gm.Hero;
            sb.AppendLine($"GM.Hero={( hero == null ? "NULL" : $"{hero.name} dist={hero.TotalDistance:F2}m pos={hero.transform.position}")}");
        }
        else sb.AppendLine("GM: NULL");

        // 2. HeroController (直接查找，不依赖 GM.Hero)
        var hc = Object.FindObjectOfType<HeroController>();
        if (hc != null)
        {
            var rb = hc.GetComponent<Rigidbody>();
            sb.AppendLine($"HC found: dist={hc.TotalDistance:F2}m, pos={hc.transform.position}");
            sb.AppendLine($"  enabled={hc.enabled}, GO active={hc.gameObject.activeInHierarchy}");
            if (rb != null)
            {
                sb.AppendLine($"  RB vel={rb.velocity} speed={rb.velocity.magnitude:F2}");
                sb.AppendLine($"  RB constraints={rb.constraints}");
                sb.AppendLine($"  RB isKinematic={rb.isKinematic}");
            }
            // 读私有字段
            sb.AppendLine($"  _spawnPosition={GetF<Vector3>(hc,"_spawnPosition")}");
            sb.AppendLine($"  _moveV={GetF<float>(hc,"_moveV"):F2}");
            sb.AppendLine($"  _goalReached={GetF<bool>(hc,"_goalReached")}");
        }
        else sb.AppendLine("HC: NULL");

        // 3. TopBarUI
        var tbu = Object.FindObjectOfType<TopBarUI>();
        if (tbu != null)
        {
            sb.AppendLine($"TopBarUI: enabled={tbu.enabled}, active={tbu.gameObject.activeInHierarchy}");
            var cdt = GetF<TMPro.TMP_Text>(tbu, "currentDistText");
            var pit = GetF<TMPro.TextMeshProUGUI>(tbu, "posIndicatorText");
            var heroRef = GetF<HeroController>(tbu, "_hero");
            var isRunning = GetF<bool>(tbu, "_isRunning");
            sb.AppendLine($"  currentDistText={( cdt == null ? "NULL" : $"'{cdt.name}' text='{cdt.text}'")}");
            sb.AppendLine($"  posIndicatorText={( pit == null ? "NULL" : $"'{pit.name}'")}");
            sb.AppendLine($"  _hero={( heroRef == null ? "NULL" : heroRef.name)}");
            sb.AppendLine($"  _isRunning={isRunning}");
        }
        else sb.AppendLine("TopBarUI: NULL");

        // 4. NetworkManager
        var nm = NetworkManager.Instance;
        if (nm != null)
        {
            var connected = GetF<bool>(nm, "_isConnected");
            sb.AppendLine($"NetworkManager: _isConnected={connected}");
        }

        Debug.Log(sb.ToString());
        return sb.ToString();
    }

    private static T GetF<T>(object obj, string name)
    {
        var f = obj.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f == null) return default;
        try { return (T)f.GetValue(obj); } catch { return default; }
    }
}
