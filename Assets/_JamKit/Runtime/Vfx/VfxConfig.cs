using UnityEngine;

public enum DecalKind
{
    [InspectorName("Mermi izi")] BulletHole,
    [InspectorName("Yanık")] Scorch,
    [InspectorName("Leke (kan, sıvı)")] Splat,
    [InspectorName("Kan damlası")] Blood,
    [InspectorName("Kan sıçraması")] BloodSpray,
    [InspectorName("Kan gölü")] BloodPool
}

/// <summary>Decal materials for the effect library. Lives in Resources so it loads without a reference.</summary>
public sealed class VfxConfig : ScriptableObject
{
    public const string ResourcePath = "JamKitVfx";
    public Material bulletHole, scorch, splat;
    [Tooltip("Kan lekeleri (Vuruş Hissi Profili'ndeki renkle üretilir).")] public Material blood, bloodSpray, bloodPool;
    [Tooltip("Build'e girsin diye kodun Shader.Find ile aradığı shader'lar burada tutulur.")]
    public Shader unlit, particlesUnlit, matte, worldText;

    private static VfxConfig loaded;
    public static VfxConfig Instance => loaded != null ? loaded : (loaded = Resources.Load<VfxConfig>(ResourcePath));

    /// <summary>Shader by name, from this config when possible so builds keep it.</summary>
    public static Shader Find(string name)
    {
        VfxConfig c = Instance;
        if (c != null)
        {
            if (c.unlit != null && c.unlit.name == name) return c.unlit;
            if (c.particlesUnlit != null && c.particlesUnlit.name == name) return c.particlesUnlit;
            if (c.matte != null && c.matte.name == name) return c.matte;
            if (c.worldText != null && c.worldText.name == name) return c.worldText;
        }
        return Shader.Find(name);
    }

    public Material For(DecalKind kind)
    {
        switch (kind)
        {
            case DecalKind.Scorch: return scorch;
            case DecalKind.Splat: return splat;
            case DecalKind.Blood: return blood != null ? blood : splat;
            case DecalKind.BloodSpray: return bloodSpray != null ? bloodSpray : splat;
            case DecalKind.BloodPool: return bloodPool != null ? bloodPool : splat;
            default: return bulletHole;
        }
    }
}
