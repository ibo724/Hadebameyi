using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Generates palette-tinted decal textures and materials and the Resources/JamKitVfx config.</summary>
public static class JamKitVfxAssets
{
    public const string Folder = "Assets/_JamKit/Art/Vfx";
    public const string ConfigPath = "Assets/_JamKit/Resources/JamKitVfx.asset";

    [MenuItem("Tools/Hadebameyi/Kurulum/Efekt ve decal varlıklarını kur")]
    public static void Build()
    {
        JamKitEditorUtil.EnsureFolder(Folder);
        Palette p = Palette.Active;
        Color dark = p != null && p.Has("Koyu") ? p.Get("Koyu") : new Color(0.12f, 0.12f, 0.14f);
        Color danger = p != null && p.Has("Tehlike") ? p.Get("Tehlike") : new Color(0.6f, 0.15f, 0.12f);
        Texture2D hole = Texture("T_Decal_Iz", 64, (x, y, r) => r < 0.35f ? 1f : Mathf.Clamp01((0.55f - r) * 6f) * 0.6f, dark);
        Texture2D scorch = Texture("T_Decal_Yanik", 128, (x, y, r) => Mathf.Clamp01(1f - r * 1.1f) * (0.7f + 0.3f * Mathf.PerlinNoise(x * 6f, y * 6f)), dark);
        Texture2D splat = Texture("T_Decal_Leke", 128, (x, y, r) =>
        {
            float a = Mathf.Atan2(y, x);
            float edge = 0.55f + 0.18f * Mathf.Sin(a * 7f) + 0.08f * Mathf.Sin(a * 13f + 1f);
            return Mathf.Clamp01((edge - r) * 14f);
        }, UiBuild.Darken(danger, 0.75f));

        var config = AssetDatabase.LoadAssetAtPath<VfxConfig>(ConfigPath);
        if (config == null)
        {
            JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
            config = ScriptableObject.CreateInstance<VfxConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }
        config.bulletHole = Material("M_Decal_Iz", hole);
        config.scorch = Material("M_Decal_Yanik", scorch);
        config.splat = Material("M_Decal_Leke", splat);
        config.unlit = Shader.Find("Universal Render Pipeline/Unlit");
        config.particlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        config.matte = Shader.Find("Jam/Matte");
        config.worldText = Shader.Find("Jam/WorldText");
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }

    private static Texture2D Texture(string name, int size, System.Func<float, float, float, float> alpha, Color color)
    {
        string path = $"{Folder}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            tex.SetPixel(x, y, new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha(u, v, r))));
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material Material(string name, Texture2D texture)
    {
        string path = $"{Folder}/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Shader Graphs/Decal"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("Base_Map", texture);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }
}
