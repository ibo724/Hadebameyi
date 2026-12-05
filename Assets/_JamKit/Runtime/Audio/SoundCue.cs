using UnityEngine;

public enum AudioBus
{
    [InspectorName("Müzik")] Music,
    [InspectorName("Efekt")] Sfx,
    [InspectorName("Ortam")] Ambient,
    [InspectorName("Arayüz")] Ui
}

/// <summary>
/// One named sound: clip variations, random pitch and volume, cooldown, 2D/3D and mixer bus.
/// The sound person swaps clips here; code and designers only refer to the cue.
/// </summary>
[CreateAssetMenu(fileName = "Cue_Yeni", menuName = "Hadebameyi/Ses Tanımı")]
public sealed class SoundCue : ScriptableObject
{
    [Tooltip("Rastgele seçilecek klipler.")] public AudioClip[] clips = new AudioClip[0];
    public AudioBus bus = AudioBus.Sfx;
    [Range(0f, 1f)] public float volume = 0.8f;
    [Range(0f, 0.5f), Tooltip("Ses düzeyi rastgele bu kadar düşebilir.")] public float volumeVariance = 0.1f;
    [Range(0.3f, 2f)] public float pitch = 1f;
    [Range(0f, 0.5f), Tooltip("Perde ± bu kadar oynar (tekrar eden ses bayıltmasın).")] public float pitchVariance = 0.06f;
    [Min(0f), Tooltip("Aynı sesin iki çalınışı arasındaki en kısa süre (sn).")] public float cooldown = 0.03f;
    [Tooltip("Aynı klip arka arkaya çalınmasın.")] public bool avoidRepeat = true;
    [Tooltip("Döngü (ortam sesi, alarm).")] public bool loop;

    [Header("3B")]
    [Range(0f, 1f), Tooltip("0 = 2B (her yerden aynı), 1 = 3B (konumdan gelir).")] public float spatialBlend = 1f;
    [Min(0.1f)] public float minDistance = 1.5f;
    [Min(1f)] public float maxDistance = 30f;
    [Range(0, 256), Tooltip("Küçük sayı = önemli (ses kanalı yetmezse önce büyükler susar).")] public int priority = 128;

    [System.NonSerialized] private int lastIndex = -1;
    [System.NonSerialized] public float lastPlayTime = float.NegativeInfinity;

    public bool HasClips => clips != null && clips.Length > 0;

    /// <summary>Picks a clip, never the same twice in a row when avoidRepeat and there are 2+ clips.</summary>
    public AudioClip PickClip(System.Func<int, int> random)
    {
        if (!HasClips) return null;
        int index = random(clips.Length);
        if (avoidRepeat && clips.Length > 1 && index == lastIndex) index = (index + 1) % clips.Length;
        lastIndex = index;
        return clips[index];
    }

    public float RandomPitch(float unit01) => pitch * (1f + (unit01 * 2f - 1f) * pitchVariance);
    public float RandomVolume(float unit01) => volume * (1f - unit01 * volumeVariance);
}
