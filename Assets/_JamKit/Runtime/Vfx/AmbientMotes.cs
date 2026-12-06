using UnityEngine;

/// <summary>Slow dust floating in the light inside a box: the cheapest way to make a room feel lived in.</summary>
[AddComponentMenu("Hadebameyi/Efekt/Ortam Tozu")]
public sealed class AmbientMotes : MonoBehaviour
{
    public Vector3 size = new Vector3(10f, 3f, 10f);
    [Range(5, 80)] public int count = 20;
    [Tooltip("Boşsa paletin Vurgu rengi, çok soluk.")] public Color color = new Color(1f, 1f, 1f, 0f);

    private void Start()
    {
        var ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 8f;
        main.startSpeed = 0.05f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
        main.maxParticles = count;
        Palette p = Palette.Active;
        Color c = color.a > 0f ? color : (p != null && p.Has("Vurgu") ? p.Get("Vurgu") : Color.white);
        c.a = color.a > 0f ? color.a : 0.35f;
        main.startColor = c;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = count / 8f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.08f;
        noise.frequency = 0.3f;
        var renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = new Material(VfxConfig.Find("Universal Render Pipeline/Particles/Unlit"));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0.6f, 0.4f);
        Gizmos.DrawWireCube(transform.position, size);
    }
}
