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


    /// <summary>
    /// Command-line build, e.g.
    /// Unity.exe -batchmode -quit -projectPath &lt;dir&gt; -buildTarget Android -executeMethod BuildScript.BuildAndroidCommandLine
    ///   [-androidSdk &lt;dir&gt;] [-androidNdk &lt;dir&gt;] [-androidJdk &lt;dir&gt;] [-apkOutDir &lt;dir&gt;] [-development]
    /// The optional tool paths let the build use an Android Studio SDK / separately downloaded NDK and JDK.
    /// </summary>
    public static void BuildAndroidCommandLine()
    {
        SetExternalTool("sdkRootPath", Arg("-androidSdk"));
        SetExternalTool("ndkRootPath", Arg("-androidNdk"));
        SetExternalTool("jdkRootPath", Arg("-androidJdk"));
        bool ok = Build(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-development") >= 0, Arg("-apkOutDir"));
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static string Arg(string name)
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    // UnityEditor.Android.AndroidExternalToolsSettings only exists when Android Build Support is installed,
    // so it is reached by reflection to keep this script compiling without it.
    private static void SetExternalTool(string property, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var type = System.Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
        var prop = type?.GetProperty(property, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
        if (prop == null) { Debug.LogWarning($"BuildScript: cannot set {property} (Android module missing?)"); return; }
        prop.SetValue(null, value);
        Debug.Log($"BuildScript: {property} = {value}");
    }

    private static bool Build(bool development, string outDir = null)
    {
        ReleaseSettings.Apply();

        var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        if (string.IsNullOrEmpty(outDir)) outDir = "Builds";
        Directory.CreateDirectory(outDir);
        string path = Path.Combine(outDir, $"Espinocilla_Patintero_v{PlayerSettings.bundleVersion}{(development ? "_dev" : "")}.apk");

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
        bool ok = sum.result == BuildResult.Succeeded;
        if (Application.isBatchMode) return ok;
        if (ok) EditorUtility.RevealInFinder(path);
        else EditorUtility.DisplayDialog("Build failed",
            "See the Console. If it mentions the Android SDK, NDK or JDK, open Unity Hub > Installs > " +
            "6000.6.3f1 > Add modules and tick Android SDK & NDK Tools and OpenJDK.", "OK");
        return ok;
    }

    [MenuItem("Patintero/Open save + performance folder")]
    public static void OpenDataFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
}
