using UnityEngine;
using UnityEditor;

public class CheckSkybox
{
    public static string Execute()
    {
        // 查找或创建程序化天空盒材质
        string matPath = "Assets/Materials/Mat_Sky_Procedural.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);

        Material mat;
        if (existing != null)
        {
            mat = existing;
        }
        else
        {
            var shader = Shader.Find("Skybox/Procedural");
            if (shader == null)
                return "ERROR: 找不到 Skybox/Procedural shader";

            mat = new Material(shader);
            mat.name = "Mat_Sky_Procedural";

            // 白天蓝天效果
            mat.SetFloat("_SunDisk", 2f);          // Sun: High Quality
            mat.SetFloat("_SunSize", 0.04f);        // 太阳大小
            mat.SetFloat("_SunSizeConvergence", 5f);
            mat.SetFloat("_AtmosphereThickness", 1.0f);
            mat.SetColor("_SkyTint", new Color(0.53f, 0.80f, 0.92f, 1f));  // 浅蓝
            mat.SetColor("_GroundColor", new Color(0.37f, 0.33f, 0.29f, 1f));
            mat.SetFloat("_Exposure", 1.3f);

            AssetDatabase.CreateAsset(mat, matPath);
            AssetDatabase.SaveAssets();
        }

        // 应用到场景
        RenderSettings.skybox = mat;

        // 更新反射探头（让光照也随之更新）
        DynamicGI.UpdateEnvironment();

        // 保存场景
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        return $"✅ 天空盒已替换为程序化蓝天\n材质路径: {matPath}\n当前 skybox: {RenderSettings.skybox?.name}";
    }
}
