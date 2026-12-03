using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Week 17 (PT7): release Player Settings kept in code so they are versioned and repeatable.
/// Applied automatically once when the project opens (if not applied yet), from the menu
/// Patintero > Apply Release Player Settings, and before every build.
/// </summary>
[InitializeOnLoad]
public static class ReleaseSettings
{
    public const string CompanyName = "Espinocilla";
    public const string ProductName = "Patintero Pixel Adventure";
    public const string PackageId = "com.espinocilla.patinteropixeladventure";
    public const string Version = "1.0.0";
    public const int VersionCode = 1;            // increase for every APK you hand in
    private const string IconPath = "Assets/Art/AppIcon.png";

    static ReleaseSettings()
    {
        EditorApplication.delayCall += () =>
        {
            if (PlayerSettings.productName != ProductName ||
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != PackageId)
                Apply();
        };
    }

    [MenuItem("Patintero/Apply Release Player Settings")]
    public static void Apply()
    {
        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.bundleVersion = Version;
        PlayerSettings.Android.bundleVersionCode = VersionCode;

        // The court is a wide (16 x 10) landscape layout: lock to landscape, allow both sides.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // 64-bit Android requires IL2CPP + ARM64.
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        // Online 2-player mode (two phones on the same Wi-Fi) uses UDP sockets: needs the INTERNET permission.
        PlayerSettings.Android.forceInternetPermission = true;

        var icon = GetOrCreateIcon();
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        Debug.Log($"Patintero: release settings applied ({ProductName} {Version} ({VersionCode}), {PackageId}, landscape, IL2CPP ARM64).");
    }

    /// <summary>Draws an original 512x512 pixel-style icon: court, lines, runner and tagger.</summary>
    private static Texture2D GetOrCreateIcon()
    {
        if (!File.Exists(IconPath))
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var grass = new Color32(46, 125, 50, 255);
            var court = new Color32(121, 85, 72, 255);
            var line = new Color32(255, 255, 255, 255);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    bool inCourt = x >= 64 && x < 448 && y >= 64 && y < 448;
                    bool hLine = inCourt && (Mathf.Abs(y - 160) < 8 || Mathf.Abs(y - 256) < 8 || Mathf.Abs(y - 352) < 8);
                    bool vLine = inCourt && Mathf.Abs(x - 256) < 8;
                    px[y * s + x] = hLine || vLine ? line : inCourt ? court : grass;
                }
            void Block(int cx, int cy, int r, Color32 c)
            {
                for (int y = cy - r; y < cy + r; y++)
                    for (int x = cx - r; x < cx + r; x++)
                        if (x >= 0 && y >= 0 && x < s && y < s) px[y * s + x] = c;
            }
            Block(160, 256, 34, new Color32(229, 57, 53, 255));   // tagger on the middle line
            Block(352, 352, 34, new Color32(229, 57, 53, 255));   // tagger on the top line
            Block(330, 110, 34, new Color32(30, 136, 229, 255));  // runner
            tex.SetPixels32(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(IconPath);

            if (AssetImporter.GetAtPath(IconPath) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Default;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
    }
}
