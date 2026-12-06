using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Applies AtmospherePresets to the open scene and lists them in a small window.</summary>
public sealed class AtmosphereTools : EditorWindow
{
    public const string PresetFolder = "Assets/_JamKit/Art/Atmosphere";
    private const string RootName = "Atmosfer";

    [MenuItem("Tools/Hadebameyi/Görünüm/Atmosfer")]
    private static void Open() => GetWindow<AtmosphereTools>("Atmosfer");

    private Vector2 scroll;

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Bir ön ayara tıkla: açık sahnenin güneşi, ortam ışığı, sisi, gökyüzü ve son işlemesi değişir. Değerleri ön ayar dosyasında değiştirip tekrar uygulayabilirsin.", MessageType.Info);
        if (GUILayout.Button("Başlangıç ön ayarlarını kur")) CreateStarterPresets();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (string guid in AssetDatabase.FindAssets("t:AtmospherePreset"))
        {
            var preset = AssetDatabase.LoadAssetAtPath<AtmospherePreset>(AssetDatabase.GUIDToAssetPath(guid));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Uygula: " + preset.name, GUILayout.Height(24))) Apply(preset);
            if (GUILayout.Button("Seç", GUILayout.Width(50))) Selection.activeObject = preset;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    public static void Apply(AtmospherePreset preset)
    {
        var root = GameObject.Find(RootName) ?? new GameObject(RootName);
        Undo.RegisterCompleteObjectUndo(root, "Atmosfer");

        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            var go = new GameObject("Gunes");
            go.transform.SetParent(root.transform, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.color = preset.sunColor;
        sun.intensity = preset.sunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = preset.shadowStrength;
        sun.transform.rotation = Quaternion.Euler(preset.sunElevation, preset.sunAzimuth, 0f);
        RenderSettings.sun = sun;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = preset.ambientSky;
        RenderSettings.ambientEquatorColor = preset.ambientEquator;
        RenderSettings.ambientGroundColor = preset.ambientGround;

        RenderSettings.fog = preset.fog != FogStyle.None;
        RenderSettings.fogColor = preset.FogColor;
        RenderSettings.fogMode = preset.fog == FogStyle.Exponential ? FogMode.ExponentialSquared : FogMode.Linear;
        RenderSettings.fogStartDistance = preset.fogStart;
        RenderSettings.fogEndDistance = preset.fogEnd;
        RenderSettings.fogDensity = preset.fogDensity;

        Material sky = preset.skybox;
        if (sky == null && preset.PaletteOrActive != null) sky = PaletteTools.SkyFor(preset.PaletteOrActive);
        if (sky != null) RenderSettings.skybox = sky;

        Volume volume = root.GetComponentInChildren<Volume>();
        if (volume == null)
        {
            var go = new GameObject("Global_Volume");
            go.transform.SetParent(root.transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
        }
        volume.sharedProfile = BuildProfile(preset);
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    /// <summary>Writes the preset's post-processing into VP_&lt;preset&gt;.asset next to it.</summary>
    public static VolumeProfile BuildProfile(AtmospherePreset preset)
    {
        string presetPath = AssetDatabase.GetAssetPath(preset);
        string folder = string.IsNullOrEmpty(presetPath) ? PresetFolder : System.IO.Path.GetDirectoryName(presetPath).Replace('\\', '/');
        string path = $"{folder}/VP_{preset.name.Replace("ATM_", "")}.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        // Existing components are updated in place, so rebuilding with the same preset leaves the
        // file unchanged (recreating them gives new sub-asset ids and a noisy diff every time).
        bool wantWhiteBalance = Mathf.Abs(preset.whiteBalance) > 0.01f;
        bool wantLut = preset.lut != null;
        foreach (VolumeComponent c in profile.components.ToArray())
        {
            System.Type t = c.GetType();
            bool keep = t == typeof(Tonemapping) || t == typeof(Bloom) || t == typeof(Vignette) || t == typeof(ColorAdjustments)
                || (t == typeof(WhiteBalance) && wantWhiteBalance) || (t == typeof(ColorLookup) && wantLut);
            if (keep) continue;
            profile.Remove(t);
            Object.DestroyImmediate(c, true);
        }

        var tone = Ensure<Tonemapping>(profile);
        tone.mode.Override(preset.acesTonemapping ? TonemappingMode.ACES : TonemappingMode.Neutral);
        var bloom = Ensure<Bloom>(profile);
        bloom.intensity.Override(preset.bloomIntensity);
        bloom.threshold.Override(preset.bloomThreshold);
        var vignette = Ensure<Vignette>(profile);
        vignette.intensity.Override(preset.vignette);
        var color = Ensure<ColorAdjustments>(profile);
        color.saturation.Override(preset.saturation);
        color.contrast.Override(preset.contrast);
        if (wantWhiteBalance) Ensure<WhiteBalance>(profile).temperature.Override(preset.whiteBalance);
        if (wantLut)
        {
            var lut = Ensure<ColorLookup>(profile);
            lut.texture.Override(preset.lut);
            lut.contribution.Override(preset.lutContribution);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    private static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T existing)) return existing;
        T component = profile.Add<T>(true);
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }


    public static AtmospherePreset Preset(string name) =>
        AssetDatabase.LoadAssetAtPath<AtmospherePreset>($"{PresetFolder}/{name}.asset");

    [MenuItem("Tools/Hadebameyi/Görünüm/Başlangıç atmosferlerini kur")]
    public static void CreateStarterPresets()
    {
        JamKitEditorUtil.EnsureFolder(PresetFolder);
        string palettes = PaletteTools.PaletteFolder;
        Make("ATM_Gunduz", $"{palettes}/PAL_Villa_Gunduz.asset", "Gün ortası, sıcak güneş, soğuk gölge. Villa paletiyle.",
            "FFF2DC", 1.15f, 45f, -35f, 0.75f, "9EADC2", "807F7A", "473F38",
            FogStyle.Linear, 35f, 110f, 0.01f, false, 0.25f, 1.1f, 0.2f, 8f, 5f, 0f);
        Make("ATM_Alacakaranlik", $"{palettes}/PAL_Villa_Gunduz.asset", "Alçak turuncu güneş, uzun gölgeler, mor ortam.",
            "FFB070", 0.95f, 12f, -60f, 0.8f, "6A6A8C", "8C6A5A", "2A2230",
            FogStyle.Linear, 20f, 90f, 0.01f, false, 0.35f, 1.05f, 0.25f, 10f, 8f, 15f);
        Make("ATM_Gece_Korku", $"{palettes}/PAL_Gece_Gerilim.asset", "Zayıf, soğuk ay ışığı; koyu sis. El feneri ve pratik lambalarla kullan.",
            "9FB4D6", 0.25f, 50f, 20f, 0.9f, "1E2030", "181820", "0B0B10",
            FogStyle.Exponential, 0f, 1f, 0.035f, true, 0.4f, 1.0f, 0.35f, -10f, 12f, -10f);
        Make("ATM_Endustriyel_Karanlik", $"{palettes}/PAL_Endustriyel_Karanlik.asset", "F.E.A.R. tarzı: sert soğuk ışık, gri, tek turuncu vurgu.",
            "BFD2E6", 0.6f, 60f, 10f, 0.85f, "2C333D", "23272E", "121418",
            FogStyle.Exponential, 0f, 1f, 0.02f, true, 0.35f, 1.2f, 0.3f, -5f, 12f, -8f);
        AssetDatabase.SaveAssets();
    }

    private static void Make(string name, string palettePath, string note, string sun, float intensity, float elevation,
        float azimuth, float shadow, string sky, string equator, string ground, FogStyle fog, float fogStart, float fogEnd,
        float density, bool aces, float bloom, float threshold, float vignette, float saturation, float contrast, float wb)
    {
        string path = $"{PresetFolder}/{name}.asset";
        if (AssetDatabase.LoadAssetAtPath<AtmospherePreset>(path) != null) return;
        var p = CreateInstance<AtmospherePreset>();
        p.palette = AssetDatabase.LoadAssetAtPath<Palette>(palettePath);
        p.note = note;
        p.sunColor = Hex(sun);
        p.sunIntensity = intensity;
        p.sunElevation = elevation;
        p.sunAzimuth = azimuth;
        p.shadowStrength = shadow;
        p.ambientSky = Hex(sky);
        p.ambientEquator = Hex(equator);
        p.ambientGround = Hex(ground);
        p.fog = fog;
        p.fogStart = fogStart;
        p.fogEnd = fogEnd;
        p.fogDensity = density;
        p.acesTonemapping = aces;
        p.bloomIntensity = bloom;
        p.bloomThreshold = threshold;
        p.vignette = vignette;
        p.saturation = saturation;
        p.contrast = contrast;
        p.whiteBalance = wb;
        AssetDatabase.CreateAsset(p, path);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }
}
