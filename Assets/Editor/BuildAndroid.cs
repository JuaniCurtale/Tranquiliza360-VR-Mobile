using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Build por línea de comandos para generar el APK sin abrir el editor.
public static class BuildAndroid
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string OutputPath = "Builds/Tranquiliza360.apk";
    private const string DebugOutputPath = "Builds/Tranquiliza360-debug.apk";

    [MenuItem("Build/Build Android APK")]
    public static void Build()
    {
        BuildInternal(OutputPath, BuildOptions.None);
    }

    [MenuItem("Build/Build Android Debug APK")]
    public static void BuildDebug()
    {
        BuildInternal(DebugOutputPath, BuildOptions.Development);
    }

    static void BuildInternal(string outputPath, BuildOptions options)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = options
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"BUILD_OK {summary.outputPath} size={summary.totalSize}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }
        else
        {
            Debug.LogError($"BUILD_FAILED {summary.result} errors={summary.totalErrors}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
