using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>The greybox colour code: grey structure, yellow cover, red enemy areas, see-through ghosts.</summary>
public static class LDMaterials
{
    public const string Gri = "LD_Gri", Sari = "LD_Sari", Kirmizi = "LD_Kirmizi", Hayalet = "LD_Hayalet";
    private const string Root = "Assets/_LevelProject/LevelDesign";
    private const string Folder = Root + "/Materials";

    public static void EnsureAll()
    {
        Get(Gri);
        Get(Sari);
        Get(Kirmizi);
        Get(Hayalet);
    }

    /// <summary>Loads the material, creating it on first use.</summary>
    public static Material Get(string name)
    {
        string path = $"{Folder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root, "Materials");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.defaultShader : Shader.Find("Standard");
            Debug.LogWarning($"URP Lit shader bulunamadı; {name} malzemesi {shader?.name} ile oluşturuldu.");
        }
        var material = new Material(shader) { name = name };
        Color color = ColorOf(name);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
        if (name == Hayalet) MakeTransparent(material);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Color ColorOf(string name)
    {
        switch (name)
        {
            case Sari: return new Color(0.95f, 0.75f, 0.2f);
            case Kirmizi: return new Color(0.85f, 0.25f, 0.2f);
            case Hayalet: return new Color(0.3f, 0.75f, 1f, 0.25f);
            default: return new Color(0.6f, 0.6f, 0.6f);
        }
    }

    // URP Lit transparent surface; harmless on other shaders.
    private static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }
}
