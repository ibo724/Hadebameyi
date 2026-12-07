using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Generates the few flat UI sprites the kit HUD needs (white, disc, ring, arc) as PNG assets.</summary>
public static class JamKitUiSprites
{
    public const string Folder = "Assets/_JamKit/Art/UI";

    public static Sprite White => Load("T_UI_Beyaz");
    public static Sprite Disc => Load("T_UI_Daire");
    public static Sprite Ring => Load("T_UI_Halka");
    public static Sprite Arc => Load("T_UI_Yay");
    public static Sprite Scope => Load("T_UI_Durbun");
    public static Sprite Vignette => Load("T_UI_Vinyet");

    private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}/{name}.png");

    public static void Generate()
    {
        JamKitEditorUtil.EnsureFolder(Folder);
        Write("T_UI_Beyaz", 8, (x, y) => 1f);
        Write("T_UI_Daire", 64, (x, y) => Edge(Mathf.Sqrt(x * x + y * y), 1f));
        Write("T_UI_Halka", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Min(Edge(r, 1f), 1f - Edge(r, 0.8f));
        });
        Write("T_UI_Yay", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float ring = Mathf.Min(Edge(r, 1f), 1f - Edge(r, 0.86f));
            float angle = Mathf.Abs(Mathf.Atan2(x, y) * Mathf.Rad2Deg);
            return ring * Mathf.Clamp01((30f - angle) / 6f);
        });
        // Scope: opaque outside the lens, a thin cross with a gap in the middle and thick posts at the edges.
        Write("T_UI_Durbun", 1024, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float outside = 1f - Edge(r, 0.97f);
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            float thin = (ax < 0.0025f && ay > 0.03f) || (ay < 0.0025f && ax > 0.03f) ? 1f : 0f;
            float post = (ax < 0.012f && y < -0.55f) || (ay < 0.012f && ax > 0.55f) ? 1f : 0f;
            return Mathf.Max(outside, Mathf.Max(thin, post));
        });
        // Pain vignette: clear centre, ragged blotches thickening toward the edges and corners.
        Write("T_UI_Vinyet", 512, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float noise = Mathf.PerlinNoise(x * 3.1f + 7f, y * 3.1f + 3f) * 0.6f + Mathf.PerlinNoise(x * 9f, y * 9f) * 0.4f;
            float edge = Mathf.Clamp01((r - 0.72f + noise * 0.3f) / 0.4f);
            return edge * edge * (3f - 2f * edge);
        });
        AssetDatabase.Refresh();
        foreach (string name in new[] { "T_UI_Beyaz", "T_UI_Daire", "T_UI_Halka", "T_UI_Yay", "T_UI_Durbun", "T_UI_Vinyet" })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{name}.png");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }

    /// <summary>Anti-aliased edge: 1 inside radius, 0 outside (radius in -1..1 space).</summary>
    private static float Edge(float r, float radius) => Mathf.Clamp01((radius - r) * 24f + 0.5f);

    private static void Write(string name, int size, System.Func<float, float, float> alpha)
    {
        string path = $"{Folder}/{name}.png";
        if (File.Exists(path)) return;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(u, v)));
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
