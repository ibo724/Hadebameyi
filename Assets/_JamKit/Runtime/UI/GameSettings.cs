using System;
using UnityEngine;

/// <summary>Player options kept between sessions (PlayerPrefs) and applied to input, camera, audio and screen.</summary>
public static class GameSettings
{
    private const string Prefix = "Hadebameyi.v1.";

    public static float MouseSensitivity { get; private set; } = 0.1f;
    public static bool InvertY { get; private set; }
    public static float FieldOfView { get; private set; } = 75f;
    public static float MasterVolume { get; private set; } = 0.9f;
    public static float MusicVolume { get; private set; } = 0.7f;
    public static float SfxVolume { get; private set; } = 0.9f;
    public static bool CameraShakeOn { get; private set; } = true;
    public static bool Fullscreen { get; private set; } = true;
    /// <summary>0 Kolay, 1 Normal, 2 Zor (DifficultyProfile).</summary>
    public static int Difficulty { get; private set; } = 1;

    public static event Action Changed;
    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Load()
    {
        MouseSensitivity = Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity", 0.1f), 0.02f, 0.4f, 0.1f);
        InvertY = PlayerPrefs.GetInt(Prefix + "InvertY", 0) == 1;
        FieldOfView = Clamp(PlayerPrefs.GetFloat(Prefix + "Fov", 75f), 60f, 100f, 75f);
        MasterVolume = Clamp(PlayerPrefs.GetFloat(Prefix + "Master", 0.9f), 0f, 1f, 0.9f);
        MusicVolume = Clamp(PlayerPrefs.GetFloat(Prefix + "Music", 0.7f), 0f, 1f, 0.7f);
        SfxVolume = Clamp(PlayerPrefs.GetFloat(Prefix + "Sfx", 0.9f), 0f, 1f, 0.9f);
        CameraShakeOn = PlayerPrefs.GetInt(Prefix + "Shake", 1) == 1;
        Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen", 1) == 1;
        Difficulty = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Difficulty", 1), 0, 2);
        loaded = true;
        Apply();
    }

    public static void SetMouseSensitivity(float v) { MouseSensitivity = Clamp(v, 0.02f, 0.4f, 0.1f); Save(); }
    public static void SetInvertY(bool v) { InvertY = v; Save(); }
    public static void SetFieldOfView(float v) { FieldOfView = Clamp(v, 60f, 100f, 75f); Save(); }
    public static void SetMasterVolume(float v) { MasterVolume = Clamp(v, 0f, 1f, 0.9f); Save(); }
    public static void SetMusicVolume(float v) { MusicVolume = Clamp(v, 0f, 1f, 0.7f); Save(); }
    public static void SetSfxVolume(float v) { SfxVolume = Clamp(v, 0f, 1f, 0.9f); Save(); }
    public static void SetCameraShake(bool v) { CameraShakeOn = v; Save(); }
    public static void SetFullscreen(bool v) { Fullscreen = v; Save(); }
    public static void SetDifficulty(int v) { Difficulty = Mathf.Clamp(v, 0, 2); Save(); }

    public static void ResetToDefaults()
    {
        foreach (string key in new[] { "Sensitivity", "InvertY", "Fov", "Master", "Music", "Sfx", "Shake", "Fullscreen", "Difficulty" })
            PlayerPrefs.DeleteKey(Prefix + key);
        Load();
    }

    /// <summary>Pushes the current values into the systems that use them.</summary>
    public static void Apply()
    {
        GameInput.MouseSensitivity = MouseSensitivity;
        GameInput.InvertY = InvertY;
        CameraShake.Enabled = CameraShakeOn;
        AudioService.SetVolume(null, MasterVolume);
        AudioService.SetVolume(AudioBus.Music, MusicVolume);
        AudioService.SetVolume(AudioBus.Sfx, SfxVolume);
        AudioService.SetVolume(AudioBus.Ambient, SfxVolume);
        if (!Application.isEditor && Screen.fullScreen != Fullscreen)
            Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Changed?.Invoke();
    }

    private static void Save()
    {
        if (!loaded) Load();
        PlayerPrefs.SetFloat(Prefix + "Sensitivity", MouseSensitivity);
        PlayerPrefs.SetInt(Prefix + "InvertY", InvertY ? 1 : 0);
        PlayerPrefs.SetFloat(Prefix + "Fov", FieldOfView);
        PlayerPrefs.SetFloat(Prefix + "Master", MasterVolume);
        PlayerPrefs.SetFloat(Prefix + "Music", MusicVolume);
        PlayerPrefs.SetFloat(Prefix + "Sfx", SfxVolume);
        PlayerPrefs.SetInt(Prefix + "Shake", CameraShakeOn ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + "Fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + "Difficulty", Difficulty);
        PlayerPrefs.Save();
        Apply();
    }

    public static float Clamp(float value, float min, float max, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
}
