using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

public class BuildGame
{
    [MenuItem("CapybaraDuel/Build ZGMX (Windows64)", false, 10)]
    public static void BuildZGMX()
    {
        string buildName = "ZGMX";
        string outputDir = "E:/AIProject/DM_ZG/Builds/" + buildName;
        string outputPath = outputDir + "/" + buildName + ".exe";

        if (!Directory.Exists(outputDir))
            Directory.CreateDirectory(outputDir);

        string prevProductName = PlayerSettings.productName;
        PlayerSettings.productName = buildName;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Main.unity" },
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        Debug.Log($"[Build] 开始打包 → {outputPath}");
        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        PlayerSettings.productName = prevProductName;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[Build] ✅ 打包成功！路径：{outputDir}  大小：{summary.totalSize / 1024 / 1024} MB");
            EditorUtility.DisplayDialog("打包成功", $"✅ ZGMX 打包完成\n\n输出目录：\n{outputDir}\n\n大小：{summary.totalSize / 1024 / 1024} MB", "OK");
            EditorUtility.RevealInFinder(outputDir);
        }
        else
        {
            Debug.LogError($"[Build] ❌ 打包失败：{summary.result}  错误数：{summary.totalErrors}");
            EditorUtility.DisplayDialog("打包失败", $"❌ 打包失败\n\n结果：{summary.result}\n错误数：{summary.totalErrors}\n\n请查看 Console 获取详细信息。", "OK");
        }
    }

    // Coplay MCP 调用入口：通过 delayCall 绕过 PlayerLoop 递归限制
    public static string Execute()
    {
        EditorApplication.delayCall += BuildZGMX;
        return "Build scheduled - check Console and dialog for result";
    }
}
