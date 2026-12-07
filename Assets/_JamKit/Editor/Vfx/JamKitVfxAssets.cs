using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Generates palette-tinted decal textures and materials and the Resources/JamKitVfx config.</summary>
public static class JamKitVfxAssets
{
    public const string Folder = "Assets/_JamKit/Art/Vfx";
    public const string ConfigPath = "Assets/_JamKit/Resources/JamKitVfx.asset";
    public const string HitFeelPath = "Assets/_JamKit/Resources/JamKitHitFeel.asset";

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
        HitFeelProfile feel = EnsureHitFeel();
        BuildBlood(config, feel.bloodColor);
        config.unlit = Shader.Find("Universal Render Pipeline/Unlit");
        config.particlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        config.matte = Shader.Find("Jam/Matte");
        config.worldText = Shader.Find("Jam/WorldText");
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }

    /// <summary>The Resources hit-feel profile; created with defaults and the kit's gore sounds the first time.</summary>
    public static HitFeelProfile EnsureHitFeel()
    {
        var feel = AssetDatabase.LoadAssetAtPath<HitFeelProfile>(HitFeelPath);
        if (feel == null)
        {
            JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
            feel = ScriptableObject.CreateInstance<HitFeelProfile>();
            AssetDatabase.CreateAsset(feel, HitFeelPath);
        }
        if (feel.heartbeat == null) feel.heartbeat = JamKitAudioSetup.Cue("Kalp_Atisi");
        if (feel.gibSound == null) feel.gibSound = JamKitAudioSetup.Cue("Parcalanma");
        EditorUtility.SetDirty(feel);
        return feel;
    }

    /// <summary>Blood decals in the profile's colour: drops, directional splatter, pools. Re-run after changing the colour.</summary>
    [MenuItem("Tools/Hadebameyi/Kurulum/Kan lekelerini yeniden üret")]
    public static void RebuildBlood()
    {
        var config = AssetDatabase.LoadAssetAtPath<VfxConfig>(ConfigPath);
        if (config == null) { Build(); return; }
        BuildBlood(config, EnsureHitFeel().bloodColor);
        AssetDatabase.SaveAssets();
    }

    private static void BuildBlood(VfxConfig config, Color blood)
    {
        Color dark = Color.Lerp(blood, Color.black, 0.35f);
        var random = new System.Random(11);
        var drops = new Vector3[9];
        for (int i = 0; i < drops.Length; i++)
            drops[i] = new Vector3((float)random.NextDouble() * 1.4f - 0.7f, (float)random.NextDouble() * 1.4f - 0.7f, 0.04f + (float)random.NextDouble() * 0.09f);
        Texture2D drop = Paint("T_Decal_Kan_Damla", 128, (x, y, r) =>
        {
            float a = Mathf.Clamp01((0.38f + 0.05f * Mathf.Sin(Mathf.Atan2(y, x) * 5f) - r) * 18f);
            foreach (Vector3 d in drops) a = Mathf.Max(a, Mathf.Clamp01((d.z - Vector2.Distance(new Vector2(x, y), d)) * 40f));
            return new Color(blood.r, blood.g, blood.b, a);
        });
        var streaks = new Vector2[22];
        for (int i = 0; i < streaks.Length; i++)
            streaks[i] = new Vector2((float)random.NextDouble() * Mathf.PI * 2f, 0.45f + (float)random.NextDouble() * 0.5f);
        Texture2D spray = Paint("T_Decal_Kan_Sicrama", 256, (x, y, r) =>
        {
            float angle = Mathf.Atan2(y, x);
            float a = Mathf.Clamp01((0.3f + 0.08f * Mathf.Sin(angle * 9f) + 0.05f * Mathf.Sin(angle * 17f + 2f) - r) * 14f);
            foreach (Vector2 s in streaks)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, s.x * Mathf.Rad2Deg)) * Mathf.Deg2Rad * r;
                float width = Mathf.Lerp(0.05f, 0.012f, r / s.y);
                if (r < s.y) a = Mathf.Max(a, Mathf.Clamp01((width - off) * 60f));
                float tip = Vector2.Distance(new Vector2(x, y), new Vector2(Mathf.Cos(s.x), Mathf.Sin(s.x)) * s.y);
                a = Mathf.Max(a, Mathf.Clamp01((0.035f - tip) * 50f));
            }
            return new Color(blood.r, blood.g, blood.b, a);
        });
        Texture2D pool = Paint("T_Decal_Kan_Golu", 256, (x, y, r) =>
        {
            float angle = Mathf.Atan2(y, x);
            float edge = 0.78f + 0.1f * Mathf.Sin(angle * 4f + 1f) + 0.06f * Mathf.Sin(angle * 9f);
            float a = Mathf.Clamp01((edge - r) * 10f) * 0.95f;
            Color c = Color.Lerp(dark, blood, Mathf.Clamp01(r / edge));
            return new Color(c.r, c.g, c.b, a);
        });
        config.blood = Material("M_Decal_Kan_Damla", drop);
        config.bloodSpray = Material("M_Decal_Kan_Sicrama", spray);
        config.bloodPool = Material("M_Decal_Kan_Golu", pool);
        EditorUtility.SetDirty(config);
    }

    private static Texture2D Paint(string name, int size, System.Func<float, float, float, Color> color)
    {
        string path = $"{Folder}/{name}.png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
            tex.SetPixel(x, y, color(u, v, Mathf.Sqrt(u * u + v * v)));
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
