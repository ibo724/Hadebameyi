using UnityEngine;

public enum FogStyle
{
    [InspectorName("Yok")] None,
    [InspectorName("Doğrusal (başlangıç-bitiş)")] Linear,
    [InspectorName("Üstel (yoğunluk)")] Exponential
}

/// <summary>
/// A scene mood in one asset: sun, gradient ambient, fog, sky and the global post-processing.
/// Apply from Tools > Hadebameyi > Görünüm > Atmosfer; values stay editable in the asset.
/// </summary>
[CreateAssetMenu(fileName = "ATM_Yeni", menuName = "Hadebameyi/Atmosfer Ön Ayarı")]
public sealed class AtmospherePreset : ScriptableObject
{
    [Tooltip("Gökyüzü ve sis rengi bu paletten alınır (boşsa etkin palet).")] public Palette palette;
    [TextArea] public string note;

    [Header("Güneş (ana ışık)")]
    public Color sunColor = new Color(1f, 0.95f, 0.86f);
    [Range(0f, 3f)] public float sunIntensity = 1.15f;
    [Range(-10f, 90f), Tooltip("Yükseklik açısı (derece).")] public float sunElevation = 45f;
    [Range(-180f, 180f), Tooltip("Yön (derece).")] public float sunAzimuth = -35f;
    [Range(0f, 1f)] public float shadowStrength = 0.8f;

    [Header("Ortam ışığı (gradyan)")]
    public Color ambientSky = new Color(0.62f, 0.68f, 0.76f);
    public Color ambientEquator = new Color(0.5f, 0.5f, 0.48f);
    public Color ambientGround = new Color(0.28f, 0.25f, 0.22f);

    [Header("Sis")]
    public FogStyle fog = FogStyle.Linear;
    [Tooltip("Boşsa paletin sis rengi.")] public bool useCustomFogColor;
    public Color fogColor = Color.gray;
    [Min(0f)] public float fogStart = 30f;
    [Min(1f)] public float fogEnd = 120f;
    [Range(0f, 0.2f)] public float fogDensity = 0.02f;

    [Header("Gökyüzü")]
    [Tooltip("Boşsa paletin gökyüzü malzemesi.")] public Material skybox;

    [Header("Son işleme (global Volume)")]
    [Tooltip("Kapalı = Neutral (düz toon görünüm için), açık = ACES.")] public bool acesTonemapping;
    [Range(0f, 2f)] public float bloomIntensity = 0.25f;
    [Range(0.5f, 2f)] public float bloomThreshold = 1.1f;
    [Range(0f, 0.6f)] public float vignette = 0.2f;
    [Range(-50f, 50f)] public float saturation = 8f;
    [Range(-50f, 50f)] public float contrast = 5f;
    [Range(-50f, 50f), Tooltip("Sıcaklık: + sarıya, − maviye.")] public float whiteBalance;
    [Tooltip("İsteğe bağlı 1024×32 LUT dokusu (elle hazırlanmış renk düzeltmesi).")] public Texture lut;
    [Range(0f, 1f)] public float lutContribution = 1f;

    public Palette PaletteOrActive => palette != null ? palette : Palette.Active;
    public Color FogColor => useCustomFogColor || PaletteOrActive == null ? fogColor : PaletteOrActive.fog;
}
