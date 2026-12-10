using System.Collections.Generic;
using UnityEngine;

public enum VfxKind
{
    [InspectorName("Yok")] None,
    [InspectorName("Patlama")] Explosion,
    [InspectorName("Kıvılcım")] Sparks,
    [InspectorName("Sıvı sıçraması")] Splash,
    [InspectorName("Toplama parıltısı")] PickupBurst,
    [InspectorName("Toz bulutu")] Dust,
    [InspectorName("Konfeti")] Confetti,
    [InspectorName("İtici alevi")] Thrust,
    [InspectorName("Buhar")] Steam
}

/// <summary>
/// Code-built particle effects, one pooled system per kind, all coloured from the active palette.
/// Short-lived (0.3–1.2 s), shrinking to nothing, no textures: a deliberate flat look that matches
/// Jam/Matte. Call Vfx.Play(kind, position, normal).
/// </summary>
public static class Vfx
{
    private static readonly Dictionary<VfxKind, ParticleSystem> systems = new Dictionary<VfxKind, ParticleSystem>();
    private static Material material;
    private static Light flash;
    private static float flashUntil;

    public static void Play(VfxKind kind, Vector3 position, Vector3 normal, float scale = 1f)
    {
        if (kind == VfxKind.None) return;
        ParticleSystem ps = Get(kind);
        if (ps == null) return;
        ps.transform.SetPositionAndRotation(position, Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up));
        ps.transform.localScale = Vector3.one * scale;
        int count = Count(kind, scale);
        foreach (ParticleSystem child in ps.GetComponentsInChildren<ParticleSystem>())
            child.Emit(child == ps ? count : Mathf.CeilToInt(count * 0.5f));
        if (kind == VfxKind.Explosion) Flash(position, 6f * scale);
    }

    public static void Play(VfxKind kind, Vector3 position) => Play(kind, position, Vector3.up);

    private static int Count(VfxKind kind, float scale)
    {
        switch (kind)
        {
            case VfxKind.Explosion: return Mathf.RoundToInt(40 * scale);
            case VfxKind.Sparks: return 12;
            case VfxKind.Splash: return 14;
            case VfxKind.PickupBurst: return 12;
            case VfxKind.Dust: return Mathf.Max(3, Mathf.RoundToInt(5 * scale));
            case VfxKind.Thrust: return 4;
            case VfxKind.Steam: return 2;
            default: return 40;
        }
    }

    private static void Flash(Vector3 position, float range)
    {
        if (flash == null)
        {
            flash = new GameObject("PatlamaIsigi").AddComponent<Light>();
            flash.transform.SetParent(VfxHost.Root, false);
            flash.type = LightType.Point;
        }
        Palette p = Palette.Active;
        flash.color = p != null && p.Has("Vurgu") ? p.Get("Vurgu") : new Color(1f, 0.7f, 0.4f);
        flash.transform.position = position;
        flash.range = range;
        flash.intensity = 6f;
        flash.enabled = true;
        flashUntil = Time.time + 0.12f;
    }

    /// <summary>Called every frame by VfxHost.</summary>
    public static void Tick()
    {
        if (flash != null && flash.enabled)
        {
            float left = flashUntil - Time.time;
            flash.intensity = Mathf.Max(0f, left / 0.12f) * 6f;
            if (left <= 0f) flash.enabled = false;
        }
    }

    private static ParticleSystem Get(VfxKind kind)
    {
        if (systems.TryGetValue(kind, out ParticleSystem existing) && existing != null) return existing;
        if (material == null)
        {
            material = new Material(VfxConfig.Find("Universal Render Pipeline/Particles/Unlit"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
        }
        Palette p = Palette.Active;
        Color accent = Role(p, "Vurgu", new Color(1f, 0.75f, 0.35f));
        Color danger = Role(p, "Tehlike", new Color(0.8f, 0.25f, 0.2f));
        Color dark = Role(p, "Koyu", new Color(0.15f, 0.15f, 0.17f));
        Color floor = Role(p, "Zemin", new Color(0.6f, 0.58f, 0.52f));
        ParticleSystem ps;
        switch (kind)
        {
            case VfxKind.Explosion:
                ps = Make("Patlama", accent, danger, 0.35f, 0.7f, 3f, 9f, 0.25f, 0.7f, 0f, 70f, true);
                AddChild(ps, "Duman", dark, dark, 0.8f, 1.4f, 0.5f, 2f, 0.6f, 1.4f, -0.05f, 80f);
                break;
            case VfxKind.Sparks:
                ps = Make("Kivilcim", accent, Color.white, 0.12f, 0.3f, 2f, 6f, 0.02f, 0.05f, 1.5f, 35f, false);
                break;
            case VfxKind.Splash:
                ps = Make("Sivi", danger, UiBuild.Darken(danger, 0.6f), 0.25f, 0.5f, 1.5f, 4f, 0.04f, 0.1f, 2f, 45f, false);
                break;
            case VfxKind.PickupBurst:
                ps = Make("Parilti", accent, Color.white, 0.4f, 0.7f, 2f, 3.5f, 0.05f, 0.1f, 0.3f, 180f, false);
                break;
            case VfxKind.Dust:
                // Floor-coloured to a darker shade, so a kick of dust still shows on a light floor.
                ps = Make("Toz", floor, Color.Lerp(floor, dark, 0.45f), 0.3f, 0.5f, 0.3f, 1f, 0.1f, 0.25f, -0.05f, 80f, false);
                break;
            case VfxKind.Thrust:
                // Jump-pack flame: a narrow, short-lived jet along the normal.
                ps = Make("Itici", Color.white, accent, 0.14f, 0.3f, 2.5f, 5f, 0.13f, 0.28f, 0f, 12f, false);
                break;
            case VfxKind.Steam:
                // Overheat steam: slow pale puffs that rise and spread.
                ps = Make("Buhar", Color.Lerp(floor, Color.white, 0.7f), Color.white, 0.7f, 1.2f, 0.5f, 1.3f, 0.12f, 0.32f, -0.12f, 25f, false);
                break;
            default:
                ps = Make("Konfeti", accent, danger, 1f, 1.4f, 3f, 6f, 0.05f, 0.1f, 1f, 30f, false);
                break;
        }
        systems[kind] = ps;
        return ps;
    }

    private static Color Role(Palette p, string role, Color fallback) => p != null && p.Has(role) ? p.Get(role) : fallback;

    private static ParticleSystem Make(string name, Color a, Color b, float lifeMin, float lifeMax, float speedMin, float speedMax,
        float sizeMin, float sizeMax, float gravity, float angle, bool sphere)
    {
        var go = new GameObject("Vfx_" + name);
        go.transform.SetParent(VfxHost.Root, false);
        var ps = go.AddComponent<ParticleSystem>();
        Configure(ps, a, b, lifeMin, lifeMax, speedMin, speedMax, sizeMin, sizeMax, gravity, angle, sphere);
        return ps;
    }

    private static void AddChild(ParticleSystem parent, string name, Color a, Color b, float lifeMin, float lifeMax, float speedMin,
        float speedMax, float sizeMin, float sizeMax, float gravity, float angle)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        Configure(go.AddComponent<ParticleSystem>(), a, b, lifeMin, lifeMax, speedMin, speedMax, sizeMin, sizeMax, gravity, angle, true);
    }

    private static void Configure(ParticleSystem ps, Color a, Color b, float lifeMin, float lifeMax, float speedMin, float speedMax,
        float sizeMin, float sizeMax, float gravity, float angle, bool sphere)
    {
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 300;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = sphere ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = sphere ? 0.3f : 0.02f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        systems.Clear();
        material = null;
        flash = null;
    }
}
