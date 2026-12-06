using System;
using System.Collections.Generic;
using UnityEngine;

public enum SfxSource
{
    [InspectorName("Sinüs")] Sine,
    [InspectorName("Üçgen")] Triangle,
    [InspectorName("Kare")] Square,
    [InspectorName("Testere")] Saw,
    [InspectorName("Sıcak (armonikli)")] Warm,
    [InspectorName("Metal (çınlama)")] Metal,
    [InspectorName("Gürültü")] Noise
}

public enum SfxShape
{
    [InspectorName("Vuruş (hızlı çıkış, sönüm)")] Perc,
    [InspectorName("Kabarma (yumuşak gir/çık)")] Swell,
    [InspectorName("Sürekli (tüm ses boyunca)")] Sustain
}

/// <summary>The enum name goes into the file name (SFX_Weapon_Ates; music is MUS_Ad), so keep these ASCII.</summary>
public enum SfxCategory
{
    [InspectorName("Silah")] Weapon,
    [InspectorName("Darbe / isabet")] Impact,
    [InspectorName("Adım")] Footstep,
    [InspectorName("Arayüz")] UI,
    [InspectorName("Toplama")] Pickup,
    [InspectorName("Patlama")] Explosion,
    [InspectorName("Mekanizma (kapı, kol)")] Mechanism,
    [InspectorName("Uyarı / alarm")] Alert,
    [InspectorName("Yaratık")] Creature,
    [InspectorName("Ortam döngüsü")] Ambience,
    [InspectorName("Müzik katmanı")] Music
}

/// <summary>One sound source inside a patch: oscillator or noise, envelope, pitch glide, filters, repeats.</summary>
[Serializable]
public sealed class SfxLayer
{
    public bool enabled = true;
    public SfxSource source = SfxSource.Sine;
    public SfxShape shape = SfxShape.Perc;
    public float gain = 0.3f;
    [Tooltip("Başlama gecikmesi (sn).")] public float delay;
    public float attack = 0.002f;
    [Tooltip("Vuruş: sönüm süresi sabiti. Kabarma: çıkış süresi (giriş = atak).")] public float decay = 0.05f;
    [Tooltip("Başlangıç perdesi (Hz).")] public float pitch = 440f;
    [Tooltip("Varış perdesi (Hz).")] public float pitchEnd = 440f;
    [Tooltip("Perde kayma süresi (sn, 0 = kaymaz).")] public float sweep;
    [Tooltip("Bu frekansın altını kes (Hz, 0 = kapalı).")] public float lowCut;
    [Tooltip("Bu frekansın üstünü kes (Hz).")] public float highCut = 20000f;
    [Tooltip("Kaç kez çalınır (arpej, çift tık).")] public int repeats = 1;
    [Tooltip("Tekrarlar arası süre (sn).")] public float gap = 0.1f;
    [Tooltip("Her tekrarın yarım ton farkı, boşlukla: \"0 4 7 12\".")] public string steps = "";
    [Tooltip("Ses düzeyi dalgalanması (Hz).")] public float lfoRate;
    [Range(0f, 1f)] public float lfoDepth;
}

/// <summary>A whole sound: layers plus master drive, room and level. Saved as JSON in the clip's .meta.</summary>
[Serializable]
public sealed class SfxPatch
{
    public string name = "Yeni";
    public SfxCategory category = SfxCategory.Weapon;
    [Tooltip("En uzun süre (sn). Sondaki sessizlik kırpılır; döngüde döngü uzunluğu.")] public float duration = 0.4f;
    [Range(0f, 1.5f)] public float volume = 1f;
    [Range(0f, 1f), Tooltip("Doygunluk / sertlik.")] public float drive;
    [Range(0f, 1f), Tooltip("Yankı miktarı.")] public float room;
    [Range(0f, 1f)] public float roomSize = 0.5f;
    [Tooltip("Dikişsiz döngü (ortam sesi).")] public bool loop;
    [Tooltip("En yüksek noktayı sabit düzeye çeker. Kapalıysa yalnız taşma önlenir (sessiz sesler sessiz kalır).")] public bool normalize;
    public int seed = 1;
    public List<SfxLayer> layers = new List<SfxLayer>();

    public SfxPatch Clone() => JsonUtility.FromJson<SfxPatch>(JsonUtility.ToJson(this));

    public SfxLayer Add(SfxSource source, float pitch, float gain, float attack, float decay, float delay = 0f)
    {
        var layer = new SfxLayer { source = source, pitch = pitch, pitchEnd = pitch, gain = gain, attack = attack, decay = decay, delay = delay };
        layers.Add(layer);
        return layer;
    }
}

/// <summary>Fluent helpers for building presets.</summary>
public static class SfxLayerExtensions
{
    public static SfxLayer Glide(this SfxLayer l, float end, float time) { l.pitchEnd = end; l.sweep = time; return l; }
    public static SfxLayer Band(this SfxLayer l, float lowCut, float highCut) { l.lowCut = lowCut; l.highCut = highCut; return l; }
    public static SfxLayer Low(this SfxLayer l, float highCut) { l.highCut = highCut; return l; }
    public static SfxLayer High(this SfxLayer l, float lowCut) { l.lowCut = lowCut; return l; }
    public static SfxLayer Shape(this SfxLayer l, SfxShape shape) { l.shape = shape; return l; }
    public static SfxLayer Lfo(this SfxLayer l, float rate, float depth) { l.lfoRate = rate; l.lfoDepth = depth; return l; }

    public static SfxLayer Repeat(this SfxLayer l, int count, float gap, string steps = "")
    {
        l.repeats = count;
        l.gap = gap;
        l.steps = steps;
        return l;
    }
}
