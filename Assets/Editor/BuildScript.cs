using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Week 17 (PT7): one-click, repeatable Android builds.
///  - Patintero > Build Android APK                      -> release APK for submission / demo
///  - Patintero > Build Android APK (Development + Profiler) -> for Week 16 profiling on a phone
/// Output: Builds/Espinocilla_Patintero_v&lt;version&gt;[_dev].apk
/// Requires Android Build Support with "Android SDK &amp; NDK Tools" and "OpenJDK" (Unity Hub > Installs > Add modules).
/// </summary>
public static class BuildScript
{
    [MenuItem("Patintero/Build Android APK")]
    public static void BuildAndroid() => Build(false);

    [MenuItem("Patintero/Build Android APK (Development + Profiler)")]
    public static void BuildAndroidDevelopment() => Build(true);

    private static void Build(bool development)
    {
        ReleaseSettings.Apply();

        var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        Directory.CreateDirectory("Builds");
        string path = $"Builds/Espinocilla_Patintero_v{PlayerSettings.bundleVersion}{(development ? "_dev" : "")}.apk";

        EditorUserBuildSettings.buildAppBundle = false;
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = path,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = development
                ? BuildOptions.Development | BuildOptions.ConnectWithProfiler | BuildOptions.AllowDebugging
                : BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        var sum = report.summary;
        Debug.Log($"Build {sum.result}: {path}  size={sum.totalSize / (1024f * 1024f):0.0} MB  " +
                  $"time={sum.totalTime.TotalSeconds:0}s  errors={sum.totalErrors}  warnings={sum.totalWarnings}");
        if (sum.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        else EditorUtility.DisplayDialog("Build failed",
            "See the Console. If it mentions the Android SDK, NDK or JDK, open Unity Hub > Installs > " +
            "6000.6.3f1 > Add modules and tick Android SDK & NDK Tools and OpenJDK.", "OK");
    }

    [MenuItem("Patintero/Open save + performance folder")]
    public static void OpenDataFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
}
