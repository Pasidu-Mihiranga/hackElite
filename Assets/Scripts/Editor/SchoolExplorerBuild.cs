using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SchoolExplorerBuild
{
    const string ScenePath = "Assets/Scenes/SchoolOpenWorld.unity";

    [MenuItem("Tools/School Explorer/Build Android APK")]
    public static void BuildAndroid()
    {
        BuildPlayer(BuildTarget.Android, "Builds/Android/SchoolExplorer.apk");
    }

    [MenuItem("Tools/School Explorer/Build Windows (Test)")]
    public static void BuildWindowsTest()
    {
        BuildPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/SchoolExplorer.exe");
    }

    public static void BuildAndroidBatch()
    {
        BuildAndroid();
        EditorApplication.Exit(0);
    }

    public static void BuildWindowsTestBatch()
    {
        BuildWindowsTest();
        EditorApplication.Exit(0);
    }

    static void BuildPlayer(BuildTarget target, string location)
    {
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = location,
            target = target,
            options = BuildOptions.Development
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"Build succeeded: {summary.totalSize} bytes -> {location}");
        }
        else
        {
            Debug.LogError($"Build failed: {summary.result}");
            EditorApplication.Exit(1);
        }
    }
}
