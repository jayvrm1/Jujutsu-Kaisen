using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    private const string ReportPath = "C:/Users/USER/.gemini/antigravity/brain/8f863e76-0711-4dbc-b5f2-3d74b96e12e1/scratch/windows_build_report.txt";

    [MenuItem("Build/Build Windows Release")]
    public static void BuildWindows()
    {
        Directory.CreateDirectory("Builds/Windows");
        string[] scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/CharacterSelect.unity",
            "Assets/Scenes/BattleArena.unity"
        };

        PlayerSettings.productName = "JujutsuKaisen";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Builds/Windows/JujutsuKaisen.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        string line = $"Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, SizeBytes={summary.totalSize}, Time={summary.totalTime.TotalSeconds:F1}s, Output={summary.outputPath}";
        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, line);
        Debug.Log("[BuildScript] " + line);
    }
}
