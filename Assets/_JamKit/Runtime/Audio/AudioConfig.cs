using UnityEngine;
using UnityEngine.Audio;

/// <summary>Points the AudioService at the kit mixer. Lives in a Resources folder so it loads automatically.</summary>
[CreateAssetMenu(fileName = "JamKitAudioConfig", menuName = "Hadebameyi/Ses Yapılandırması")]
public sealed class AudioConfig : ScriptableObject
{
    public const string ResourcePath = "JamKitAudioConfig";

    public AudioMixer mixer;
    public AudioMixerGroup music, sfx, ambient, ui;
    [Min(4)] public int voices = 32;

    public AudioMixerGroup GroupFor(AudioBus bus)
    {
        switch (bus)
        {
            case AudioBus.Music: return music;
            case AudioBus.Ambient: return ambient;
            case AudioBus.Ui: return ui;
            default: return sfx;
        }
    }

    /// <summary>Exposed volume parameter name in the mixer.</summary>
    public static string VolumeParameter(AudioBus? bus)
    {
        if (bus == null) return "MasterVol";
        switch (bus.Value)
        {
            case AudioBus.Music: return "MusicVol";
            case AudioBus.Ambient: return "AmbientVol";
            case AudioBus.Ui: return "UIVol";
            default: return "SFXVol";
        }
    }
}
