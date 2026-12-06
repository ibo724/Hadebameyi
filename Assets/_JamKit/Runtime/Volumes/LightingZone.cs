using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dims the sun, ambient light, reflections and fog while the player is inside: walk from daylight
/// into a dark building and the flashlight matters. Jam/Matte materials follow through the global
/// _JamDarkness (their built-in brightness floor would otherwise keep rooms lit). Fades over a
/// second; the darkest occupied zone wins and everything returns when the player leaves.
/// </summary>
[AddComponentMenu("Hadebameyi/Hacim/Işık Bölgesi")]
public sealed class LightingZone : TriggerVolume
{
    [Range(0f, 1f), Tooltip("İçeride ortam ışığı ve palet malzemelerinin gün ışığı bu orana iner.")] public float ambient = 0.12f;
    [Range(0f, 1f), Tooltip("İçeride güneş bu orana iner (0 = hiç).")] public float sun = 0f;
    [Min(0.05f), Tooltip("Geçiş süresi (sn).")] public float fadeSeconds = 1f;

    private static readonly List<LightingZone> occupied = new List<LightingZone>();
    private static int appliedFrame = -1;
    private static float current = 1f, currentSun = 1f;
    private static bool captured;
    private static readonly int DarknessId = Shader.PropertyToID("_JamDarkness");
    private static Color baseSky, baseEquator, baseGround, baseFlat, baseFog;
    private static UnityEngine.Rendering.SphericalHarmonicsL2 baseProbe;
    private static float baseAmbientIntensity, baseReflection, baseSun;
    private static Light sunLight;

    protected override Color GizmoColor => new Color(0.15f, 0.15f, 0.3f, 0.25f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Player;
        once = false;
    }

    protected override void Update()
    {
        base.Update();
        bool inside = this.inside.Count > 0;
        if (inside && !occupied.Contains(this)) occupied.Add(this);
        else if (!inside) occupied.Remove(this);
        ApplyOncePerFrame();
    }

    private void OnDisable()
    {
        occupied.Remove(this);
        if (occupied.Count == 0 && captured) Restore();
    }

    private static void ApplyOncePerFrame()
    {
        if (appliedFrame == Time.frameCount) return;
        appliedFrame = Time.frameCount;
        float targetAmbient = 1f, targetSun = 1f, fade = 1f;
        foreach (LightingZone z in occupied)
        {
            if (z == null) continue;
            targetAmbient = Mathf.Min(targetAmbient, z.ambient);
            targetSun = Mathf.Min(targetSun, z.sun);
            fade = z.fadeSeconds;
        }
        if (!captured)
        {
            if (Mathf.Approximately(targetAmbient, 1f) && Mathf.Approximately(targetSun, 1f)) return;
            Capture();
        }
        float step = Time.deltaTime / Mathf.Max(0.05f, fade);
        current = Mathf.MoveTowards(current, targetAmbient, step);
        currentSun = Mathf.MoveTowards(currentSun, targetSun, step);
        RenderSettings.ambientSkyColor = Scale(baseSky, current);
        RenderSettings.ambientEquatorColor = Scale(baseEquator, current);
        RenderSettings.ambientGroundColor = Scale(baseGround, current);
        RenderSettings.ambientLight = Scale(baseFlat, current);
        RenderSettings.ambientIntensity = baseAmbientIntensity * current;
        RenderSettings.ambientProbe = baseProbe * current;
        RenderSettings.reflectionIntensity = baseReflection * current;
        RenderSettings.fogColor = Scale(baseFog, current);
        Shader.SetGlobalFloat(DarknessId, 1f - current);
        if (sunLight != null) sunLight.intensity = baseSun * currentSun;
        if (Mathf.Approximately(current, 1f) && Mathf.Approximately(currentSun, 1f) && occupied.Count == 0) Restore();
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
        sunLight = RenderSettings.sun;
        baseSun = sunLight != null ? sunLight.intensity : 1f;
        current = currentSun = 1f;
        captured = true;
    }

    private static void Restore()
    {
        RenderSettings.ambientSkyColor = baseSky;
        RenderSettings.ambientEquatorColor = baseEquator;
        RenderSettings.ambientGroundColor = baseGround;
        RenderSettings.ambientLight = baseFlat;
        RenderSettings.ambientIntensity = baseAmbientIntensity;
        RenderSettings.ambientProbe = baseProbe;
        RenderSettings.fogColor = baseFog;
        Shader.SetGlobalFloat(DarknessId, 0f);
        RenderSettings.reflectionIntensity = baseReflection;
        if (sunLight != null) sunLight.intensity = baseSun;
        current = currentSun = 1f;
        captured = false;
    }

    private static Color Scale(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Shader.SetGlobalFloat(DarknessId, 0f);
        occupied.Clear();
        appliedFrame = -1;
        captured = false;
        current = currentSun = 1f;
    }
}
