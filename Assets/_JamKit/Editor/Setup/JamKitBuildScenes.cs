using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

/// <summary>Keeps Build Settings in step with Assets/_Game/Scenes (sandbox scenes excluded).</summary>
public static class JamKitBuildScenes
{
    public const string GameScenes = "Assets/_Game/Scenes";

    public static void Add(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>All scenes under _Game/Scenes except Sandbox, menu-like names first, then alphabetical.</summary>
    public static string[] GameScenePaths()
    {
        if (!Directory.Exists(GameScenes)) return new string[0];
        return Directory.GetFiles(GameScenes, "*.unity", SearchOption.AllDirectories)
            .Select(p => p.Replace('\\', '/'))
            .Where(p => !p.Contains("/Sandbox/"))
            .OrderBy(p => Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains("menu") ? 0 : 1)
            .ThenBy(p => p)
            .ToArray();
    }

    [MenuItem("Tools/Hadebameyi/Build/Build Settings'i _Game sahnelerinden kur")]
    public static void Sync()
    {
        EditorBuildSettings.scenes = GameScenePaths().Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
    }
}
