using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// One-click release builds for the jam: Windows and WebGL, scenes from Assets/_Game/Scenes
/// (Vitrin when there are none yet) or only the open scene, version stamped with the git hash,
/// BUILD_INFO.json receipt and an itch.io-ready zip without *_DoNotShip folders.
/// </summary>
public static class JamKitBuild
{
    public const string Root = "Builds/Jam";

    [Serializable]
    private sealed class Receipt
    {
        public string product, version, git, platform, builtLocal, result;
        public string[] scenes;
        public int errors, warnings;
        public long sizeBytes;
        public string zip;
        public string manualVerification = "NOT RUN";
    }

    [MenuItem("Tools/Hadebameyi/Build/Windows (yayın)")]
    public static void BuildWindowsMenu() => Build(BuildTarget.StandaloneWindows64, false);

    [MenuItem("Tools/Hadebameyi/Build/WebGL (itch tarayıcı)")]
    public static void BuildWebGLMenu() => Build(BuildTarget.WebGL, false);

    [MenuItem("Tools/Hadebameyi/Build/Windows (geliştirme: F1 hile paneli açık)")]
    public static void BuildWindowsDevMenu() => Build(BuildTarget.StandaloneWindows64, true);

    /// <summary>For a game that lives in one scene, even a Sandbox one: the build opens it and has nothing else.</summary>
    [MenuItem("Tools/Hadebameyi/Build/Windows (yayın, yalnız açık sahne)")]
    public static void BuildWindowsOpenSceneMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string scene = EditorSceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(scene))
        {
            EditorUtility.DisplayDialog("Build", "Önce oyunun açılacağı sahneyi kaydet.", "Tamam");
            return;
        }
        Build(BuildTarget.StandaloneWindows64, false, new[] { scene });
    }

    /// <summary>Batch entry point for Tools/Build-Jam.ps1.</summary>
    public static void BuildFromCommandLine()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool web = args.Contains("-jamWebGL");
        bool dev = args.Contains("-jamDevelopment");
        string zip = Build(web ? BuildTarget.WebGL : BuildTarget.StandaloneWindows64, dev);
        if (zip == null) EditorApplication.Exit(1);
    }

    /// <summary>Builds and zips; the first scene opens (default: the _Game scenes). Returns the zip path, or null on failure.</summary>
    public static string Build(BuildTarget target, bool development, string[] scenes = null)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Play modundayken build alınamaz.");
        if (scenes == null || scenes.Length == 0) scenes = JamKitBuildScenes.GameScenePaths();
        if (scenes.Length == 0) scenes = new[] { VitrinBuilder.ScenePath };
        string git = GitHash();
        string version = PlayerSettings.bundleVersion + (string.IsNullOrEmpty(git) ? "" : "+" + git);
        string platform = target == BuildTarget.WebGL ? "WebGL" : "Windows";
        string name = $"{Safe(PlayerSettings.productName)}_{Safe(PlayerSettings.bundleVersion)}_{platform}{(development ? "_Dev" : "")}";
        string folder = Path.Combine(Root, name);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        // Builds rewrite these project files with no real change; put them back afterwards so teammates see no diff.
        string[] preserved =
        {
            "Assets/Settings/DefaultVolumeProfile.asset", "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset",
            "ProjectSettings/UnityConnectSettings.asset", "ProjectSettings/Packages/com.unity.probuilder/Settings.json",
        };
        var snapshots = preserved.Where(File.Exists).ToDictionary(f => f, File.ReadAllBytes);
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        if (target == BuildTarget.WebGL) PlayerSettings.WebGL.decompressionFallback = true;
        BuildReport report;
        try
        {
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                locationPathName = target == BuildTarget.WebGL ? folder : Path.Combine(folder, Safe(PlayerSettings.productName) + ".exe"),
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            report = BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            PlayerSettings.WebGL.decompressionFallback = fallback;
            foreach (var pair in snapshots) File.WriteAllBytes(pair.Key, pair.Value);
        }

        var receipt = new Receipt
        {
            product = PlayerSettings.productName,
            version = version,
            git = git,
            platform = platform,
            builtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            result = report.summary.result.ToString(),
            scenes = scenes,
            errors = report.summary.totalErrors,
            warnings = report.summary.totalWarnings,
            sizeBytes = (long)report.summary.totalSize,
        };
        if (report.summary.result != BuildResult.Succeeded)
        {
            File.WriteAllText(Path.Combine(Root, name + "_BUILD_INFO.json"), JsonUtility.ToJson(receipt, true));
            Debug.LogError($"JAMKIT_BUILD_FAILED: {platform} ({report.summary.totalErrors} hata). Console'daki ilk hatayı oku.");
            return null;
        }
        File.WriteAllText(Path.Combine(folder, "BUILD_INFO.json"), JsonUtility.ToJson(receipt, true));
        string zip = Path.Combine(Root, name + ".zip");
        Zip(folder, zip);
        receipt.zip = zip;
        File.WriteAllText(Path.Combine(folder, "BUILD_INFO.json"), JsonUtility.ToJson(receipt, true));
        Debug.Log($"JAMKIT_BUILD_READY: {zip} ({new FileInfo(zip).Length / (1024 * 1024)} MB)");
        if (!Application.isBatchMode) EditorUtility.RevealInFinder(zip);
        return zip;
    }

    /// <summary>Zips a build folder, leaving out Unity's *_DoNotShip and *_BackUpThisFolder* folders.</summary>
    public static void Zip(string folder, string zipPath)
    {
        if (File.Exists(zipPath)) File.Delete(zipPath);
        string full = Path.GetFullPath(folder);
        using (ZipArchive archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            foreach (string file in Directory.GetFiles(full, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(full.Length + 1).Replace('\\', '/');
                if (ShouldSkip(relative)) continue;
                archive.CreateEntryFromFile(file, relative, System.IO.Compression.CompressionLevel.Optimal);
            }
        }
    }

    public static bool ShouldSkip(string relativePath)
    {
        string first = relativePath.Split('/')[0];
        return first.EndsWith("_DoNotShip") || first.Contains("_BackUpThisFolder_");
    }

    private static string GitHash()
    {
        try
        {
            var info = new ProcessStartInfo("git", "rev-parse --short HEAD")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Directory.GetParent(Application.dataPath).FullName,
            };
            using (Process p = Process.Start(info))
            {
                string output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return p.ExitCode == 0 ? output : "";
            }
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static string Safe(string s) => new string((s ?? "Oyun").Select(c => char.IsLetterOrDigit(c) && c < 128 || c == '.' || c == '-' ? c : '_').ToArray());
}
