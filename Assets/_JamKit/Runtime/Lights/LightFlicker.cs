using UnityEngine;

public enum FlickerStyle
{
    [InspectorName("Titreme (alev, eski lamba)")] Flicker,
    [InspectorName("Arızalı (çoğunlukla yanık, ara sıra söner)")] Faulty,
    [InspectorName("Nabız (yavaş soluk alır)")] Pulse,
    [InspectorName("Yanıp sönme")] Blink,
    [InspectorName("Desen (harf dizisi)")] Pattern
}

/// <summary>
/// Makes a Light flicker, fail, pulse or blink. Pattern mode reads letters a–z as brightness
/// (a = off, m = normal, z = double), ten letters a second: "mmnmmommommnonmmonqnmmo" flickers
/// softly, "mmmaaammmaaa" blinks. Optional objects (a glowing bulb mesh) are shown only while lit,
/// and a sound plays each time the light cuts out.
/// </summary>
[RequireComponent(typeof(Light))]
[AddComponentMenu("Hadebameyi/Işık/Titreyen Işık")]
public sealed class LightFlicker : MonoBehaviour
{
    public FlickerStyle style = FlickerStyle.Faulty;
    [Min(0.05f), Tooltip("Hız çarpanı.")] public float speed = 1f;
    [Range(0f, 1f), Tooltip("En sönük anındaki parlaklık oranı.")] public float minimum = 0.1f;
    [Tooltip("Desen modu: a = sönük, m = normal, z = iki kat.")] public string pattern = "mmnmmommommnonmmonqnmmo";
    [Tooltip("Yalnız ışık yanarken görünen nesneler (ampul parıltısı).")] public GameObject[] litOnly = new GameObject[0];
    [Tooltip("Işık her söndüğünde (cızırtı).")] public SoundCue cutSound;

    private Light lamp;
    private float baseIntensity;
    private float seed;
    private bool wasLit = true;

    private void Awake()
    {
        lamp = GetComponent<Light>();
        baseIntensity = lamp.intensity;
        seed = Random.value * 100f;
    }

    private void OnDisable()
    {
        if (lamp != null) lamp.intensity = baseIntensity;
        wasLit = lamp == null || lamp.enabled;
        SetLitObjects(wasLit);
    }

    /// <summary>Call after changing the light's brightness from code, so flicker scales the new value.</summary>
    public void SetBaseIntensity(float value) => baseIntensity = value;

    private void Update()
    {
        float level = Level(style, Time.time * speed, seed, minimum, pattern);
        lamp.intensity = baseIntensity * level;
        // A Light switched off by someone else (a Light Group blackout) stays dark and silent.
        bool lit = lamp.enabled && level > 0.25f;
        if (lit != wasLit)
        {
            SetLitObjects(lit);
            if (!lit && lamp.enabled && cutSound != null) AudioService.Play(cutSound, transform.position);
            wasLit = lit;
        }
    }

    private void SetLitObjects(bool lit)
    {
        foreach (GameObject go in litOnly) if (go != null) go.SetActive(lit);
    }

    /// <summary>Brightness factor (0..2) of a style at time t.</summary>
    public static float Level(FlickerStyle style, float t, float seed, float minimum, string pattern)
    {
        switch (style)
        {
            case FlickerStyle.Flicker:
                return Mathf.Lerp(minimum, 1f, Mathf.PerlinNoise(seed, t * 8f) * 0.7f + Mathf.PerlinNoise(seed + 3f, t * 23f) * 0.3f);
            case FlickerStyle.Faulty:
                // Long steady stretches, then a short burst of cut-outs.
                float burst = Mathf.PerlinNoise(seed, t * 0.6f);
                if (burst < 0.62f) return 1f;
                return Mathf.PerlinNoise(seed + 9f, t * 30f) > 0.5f ? 1f : minimum;
            case FlickerStyle.Pulse:
                return Mathf.Lerp(minimum, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2f));
            case FlickerStyle.Blink:
                return Mathf.Repeat(t, 1f) < 0.5f ? 1f : minimum;
            default:
                if (string.IsNullOrEmpty(pattern)) return 1f;
                char c = char.ToLowerInvariant(pattern[(int)(Mathf.Repeat(t * 10f, pattern.Length))]);
                if (c < 'a' || c > 'z') return 1f;
                return (c - 'a') / 12f;
        }
    }
}
