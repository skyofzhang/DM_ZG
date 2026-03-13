using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

/// <summary>
/// 诊断并修复天空颜色（运行时大红色 → 正常蓝天）
/// </summary>
public static class FixSkyColor
{
    public static string Execute()
    {
        var sb = new System.Text.StringBuilder();

        // 1. 检查当前 RenderSettings
        sb.AppendLine("=== Sky Diagnostics ===");
        sb.AppendLine($"skybox material: {RenderSettings.skybox?.name ?? "NULL"}");
        sb.AppendLine($"ambientMode: {RenderSettings.ambientMode}");
        sb.AppendLine($"ambientLight: {RenderSettings.ambientLight}");
        sb.AppendLine($"ambientSkyColor: {RenderSettings.ambientSkyColor}");
        sb.AppendLine($"ambientEquatorColor: {RenderSettings.ambientEquatorColor}");
        sb.AppendLine($"ambientGroundColor: {RenderSettings.ambientGroundColor}");
        sb.AppendLine($"fog: {RenderSettings.fog}");

        // 检查主摄像机背景颜色
        var cam = Camera.main;
        if (cam != null)
        {
            sb.AppendLine($"Main Camera clearFlags: {cam.clearFlags}");
            sb.AppendLine($"Main Camera backgroundColor: {cam.backgroundColor}");
        }

        // 2. 修复：使用 Unity 内置 Default-Skybox，设置蓝天环境光
        var defaultSkybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/DefaultSkybox.mat");
        if (defaultSkybox == null)
        {
            // 创建一个简单的程序天空盒材质
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                defaultSkybox = new Material(skyShader);
                defaultSkybox.SetFloat("_SunSize", 0.04f);
                defaultSkybox.SetFloat("_SunSizeConvergence", 5f);
                defaultSkybox.SetFloat("_AtmosphereThickness", 1f);
                defaultSkybox.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f, 1f));
                defaultSkybox.SetColor("_GroundColor", new Color(0.37f, 0.35f, 0.35f, 1f));
                defaultSkybox.SetFloat("_Exposure", 1.3f);
                AssetDatabase.CreateAsset(defaultSkybox, "Assets/Art/DefaultSkybox.mat");
                AssetDatabase.SaveAssets();
                sb.AppendLine("✅ 创建了 DefaultSkybox.mat (Procedural)");
            }
        }

        if (defaultSkybox != null)
        {
            RenderSettings.skybox = defaultSkybox;
            sb.AppendLine($"✅ skybox 已设为: {defaultSkybox.name}");
        }

        // 3. 修复环境光（Trilight 蓝天模式）
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor     = new Color(0.52f, 0.70f, 1.00f, 1f);  // 天空蓝
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.85f, 0.90f, 1f);  // 赤道淡蓝白
        RenderSettings.ambientGroundColor  = new Color(0.35f, 0.32f, 0.28f, 1f);  // 地面暖灰
        sb.AppendLine("✅ 环境光已改为蓝天 Trilight 模式");

        // 4. 修复主摄像机背景色
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            sb.AppendLine("✅ 主摄像机 clearFlags → Skybox");
        }

        // 5. 刷新全局光照预览
        DynamicGI.UpdateEnvironment();

        // 6. 标脏保存
        EditorUtility.SetDirty(RenderSettings.skybox);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        sb.AppendLine("请 Ctrl+S 保存场景后生效。");
        Debug.Log(sb.ToString());
        return sb.ToString();
    }
}
