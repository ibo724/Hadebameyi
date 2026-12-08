using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Dims the sun, ambient light, reflections and fog while the player is inside: walk from daylight
/// into a dark building and the flashlight matters. Jam/Matte materials follow through the global
/// _JamDarkness (their built-in brightness floor would otherwise keep rooms lit). The darkest
/// occupied zone wins; leaving fades back with that zone's fade time.
/// </summary>
[AddComponentMenu("Hadebameyi/Hacim/Işık Bölgesi")]
public sealed class LightingZone : TriggerVolume
{
    [Range(0f, 1f), Tooltip("İçeride ortam ışığı ve palet malzemelerinin gün ışığı bu orana iner.")] public float ambient = 0.12f;
    [Range(0f, 1f), Tooltip("İçeride güneş bu orana iner (0 = hiç).")] public float sun = 0f;
    [Min(0.05f), Tooltip("Geçiş süresi (sn).")] public float fadeSeconds = 1f;

    private static readonly int DarknessId = Shader.PropertyToID("_JamDarkness");
    private static readonly List<LightingZone> occupied = new List<LightingZone>();

    /// <summary>The player stands in a dark zone (enemies see them only close by, unless the flashlight is on).</summary>
    public static bool PlayerInDark
    {
        get
        {
            foreach (LightingZone z in occupied) if (z != null && z.ambient < 0.5f) return true;
            return false;
        }
    }
    private static int enabledZones;
    private static int appliedFrame = -1;
    private static float current = 1f, currentSun = 1f, lastFade = 1f;
    private static float appliedAmbient = -1f, appliedSun = -1f;
    private static bool captured;
    private static Color baseSky, baseEquator, baseGround, baseFlat, baseFog;
    private static SphericalHarmonicsL2 baseProbe;
    private static float baseAmbientIntensity, baseReflection, baseSun;
    private static Light sunLight;
    private static bool sunWasEnabled;

    protected override Color GizmoColor => new Color(0.15f, 0.15f, 0.3f, 0.25f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Player;
        once = false;
    }

    private void OnEnable() => enabledZones++;

    private void OnDisable()
    {
        enabledZones = Mathf.Max(0, enabledZones - 1);
        occupied.Remove(this);
        // The last zone going away (scene unload, leaving Play) puts the lighting straight back;
        // while other zones remain they fade it back over the next frames.
        if (enabledZones == 0 && captured) Restore();
    }

    protected override void Update()
    {
        base.Update();
        bool playerInside = inside.Count > 0;
        if (playerInside && !occupied.Contains(this)) occupied.Add(this);
        else if (!playerInside) occupied.Remove(this);
        ApplyOncePerFrame();
    }

    private static void ApplyOncePerFrame()
    {
        if (appliedFrame == Time.frameCount) return;
        appliedFrame = Time.frameCount;
        float targetAmbient = 1f, targetSun = 1f;
        foreach (LightingZone z in occupied)
        {
            if (z == null) continue;
            targetAmbient = Mathf.Min(targetAmbient, z.ambient);
            targetSun = Mathf.Min(targetSun, z.sun);
            lastFade = z.fadeSeconds;
        }
        if (!captured)
        {
            if (Mathf.Approximately(targetAmbient, 1f) && Mathf.Approximately(targetSun, 1f)) return;
            Capture();
        }
        float step = Time.deltaTime / Mathf.Max(0.05f, lastFade);
        current = Mathf.MoveTowards(current, targetAmbient, step);
        currentSun = Mathf.MoveTowards(currentSun, targetSun, step);
        if (occupied.Count == 0 && Mathf.Approximately(current, 1f) && Mathf.Approximately(currentSun, 1f))
        {
            Restore();
            return;
        }
        // Settled: nothing to write until the target changes.
        if (Mathf.Approximately(current, appliedAmbient) && Mathf.Approximately(currentSun, appliedSun)) return;
        appliedAmbient = current;
        appliedSun = currentSun;
        RenderSettings.ambientSkyColor = Scale(baseSky, current);
        RenderSettings.ambientEquatorColor = Scale(baseEquator, current);
        RenderSettings.ambientGroundColor = Scale(baseGround, current);
        RenderSettings.ambientLight = Scale(baseFlat, current);
        RenderSettings.ambientIntensity = baseAmbientIntensity * current;
        RenderSettings.ambientProbe = baseProbe * current;
        RenderSettings.reflectionIntensity = baseReflection * current;
        RenderSettings.fogColor = Scale(baseFog, current);
        Shader.SetGlobalFloat(DarknessId, 1f - current);
        if (sunLight != null)
        {
            sunLight.intensity = baseSun * currentSun;
            // A sun at zero still renders its shadow cascades; switch it off instead.
            sunLight.enabled = sunWasEnabled && currentSun > 0.001f;
        }
    }

    private static void Capture()
    {
        baseSky = RenderSettings.ambientSkyColor;
        baseEquator = RenderSettings.ambientEquatorColor;
        baseGround = RenderSettings.ambientGroundColor;
        baseFlat = RenderSettings.ambientLight;
        baseFog = RenderSettings.fogColor;
        baseProbe = RenderSettings.ambientProbe;
        baseAmbientIntensity = RenderSettings.ambientIntensity;
        baseReflection = RenderSettings.reflectionIntensity;
        sunLight = RenderSettings.sun != null ? RenderSettings.sun : BrightestDirectional();
        baseSun = sunLight != null ? sunLight.intensity : 1f;
        sunWasEnabled = sunLight != null && sunLight.enabled;
        current = currentSun = 1f;
        appliedAmbient = appliedSun = -1f;
        captured = true;
    }

    /// <summary>URP uses the brightest directional light as the sun when no Sun Source is set.</summary>
    private static Light BrightestDirectional()
    {
        Light best = null;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.isActiveAndEnabled && (best == null || l.intensity > best.intensity)) best = l;
        return best;
    }

    private static void Restore()
    {
        RenderSettings.ambientSkyColor = baseSky;
        RenderSettings.ambientEquatorColor = baseEquator;
        RenderSettings.ambientGroundColor = baseGround;
        RenderSettings.ambientLight = baseFlat;
        RenderSettings.ambientIntensity = baseAmbientIntensity;
        RenderSettings.ambientProbe = baseProbe;
        RenderSettings.reflectionIntensity = baseReflection;
        RenderSettings.fogColor = baseFog;
        Shader.SetGlobalFloat(DarknessId, 0f);
        if (sunLight != null)
        {
            sunLight.intensity = baseSun;
            sunLight.enabled = sunWasEnabled;
        }
        current = currentSun = 1f;
        appliedAmbient = appliedSun = -1f;
        captured = false;
    }

    private static Color Scale(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Shader.SetGlobalFloat(DarknessId, 0f);
        occupied.Clear();
        enabledZones = 0;
        appliedFrame = -1;
        captured = false;
        current = currentSun = lastFade = 1f;
        appliedAmbient = appliedSun = -1f;
        sunLight = null;
    }
}
