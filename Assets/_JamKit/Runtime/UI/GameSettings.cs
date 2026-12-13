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
    /// <summary>All sound off without losing the volume levels.</summary>
    public static bool Muted { get; private set; }
    /// <summary>Index into <see cref="CrosshairStyleNames"/>.</summary>
    public static int CrosshairStyle { get; private set; }
    /// <summary>Index into <see cref="CrosshairColorNames"/> (0 = the HUD's own colour).</summary>
    public static int CrosshairColor { get; private set; }
    public static float CrosshairSize { get; private set; } = 1f;

    public static readonly string[] CrosshairStyleNames = { "Dinamik", "Nokta", "Sabit artı", "Kapalı" };
    public static readonly string[] CrosshairColorNames = { "Krem", "Yeşil", "Sarı", "Kırmızı", "Camgöbeği", "Mor" };
    /// <summary>Colours for CrosshairColor 1..; entry 0 is unused (the HUD keeps its palette colour).</summary>
    public static readonly Color[] CrosshairColors =
    {
        Color.white, new Color(0.35f, 1f, 0.45f), new Color(1f, 0.9f, 0.25f), new Color(1f, 0.32f, 0.3f),
        new Color(0.3f, 0.95f, 1f), new Color(0.9f, 0.45f, 1f),
    };
    public const int StyleDynamic = 0, StyleDot = 1, StyleStatic = 2, StyleOff = 3;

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
        Muted = PlayerPrefs.GetInt(Prefix + "Muted", 0) == 1;
        CrosshairStyle = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "CrosshairStyle", 0), 0, CrosshairStyleNames.Length - 1);
        CrosshairColor = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "CrosshairColor", 0), 0, CrosshairColorNames.Length - 1);
        CrosshairSize = Clamp(PlayerPrefs.GetFloat(Prefix + "CrosshairSize", 1f), 0.6f, 1.8f, 1f);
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
    public static void SetMuted(bool v) { Muted = v; Save(); }
    public static void SetCrosshairStyle(int v) { CrosshairStyle = Mathf.Clamp(v, 0, CrosshairStyleNames.Length - 1); Save(); }
    public static void SetCrosshairColor(int v) { CrosshairColor = Mathf.Clamp(v, 0, CrosshairColorNames.Length - 1); Save(); }
    public static void SetCrosshairSize(float v) { CrosshairSize = Clamp(v, 0.6f, 1.8f, 1f); Save(); }

    public static void ResetToDefaults()
    {
        foreach (string key in new[] { "Sensitivity", "InvertY", "Fov", "Master", "Music", "Sfx", "Shake", "Fullscreen", "Difficulty",
                     "Muted", "CrosshairStyle", "CrosshairColor", "CrosshairSize" })
            PlayerPrefs.DeleteKey(Prefix + key);
        Load();
    }

    /// <summary>Pushes the current values into the systems that use them.</summary>
    public static void Apply()
    {
        GameInput.MouseSensitivity = MouseSensitivity;
        GameInput.InvertY = InvertY;
        CameraShake.Enabled = CameraShakeOn;
        AudioService.SetVolume(null, Muted ? 0f : MasterVolume);
        AudioService.SetVolume(AudioBus.Music, MusicVolume);
        AudioService.SetVolume(AudioBus.Sfx, SfxVolume);
        AudioService.SetVolume(AudioBus.Ambient, SfxVolume);
        if (!Application.isEditor) ApplyScreen();
        Changed?.Invoke();
    }

    /// <summary>
    /// Fullscreen always runs at the monitor's native size. There is no resolution option, and Unity
    /// otherwise reopens at whatever size it remembered (a stale 640x360 made a build look blurry).
    /// </summary>
    private static void ApplyScreen()
    {
        if (!Fullscreen)
        {
            if (Screen.fullScreenMode != FullScreenMode.Windowed) Screen.fullScreenMode = FullScreenMode.Windowed;
            return;
        }
        int width = Display.main.systemWidth, height = Display.main.systemHeight;
        if (Screen.fullScreenMode != FullScreenMode.FullScreenWindow || Screen.width != width || Screen.height != height)
            Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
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
        PlayerPrefs.SetInt(Prefix + "Muted", Muted ? 1 : 0);
        PlayerPrefs.SetInt(Prefix + "CrosshairStyle", CrosshairStyle);
        PlayerPrefs.SetInt(Prefix + "CrosshairColor", CrosshairColor);
        PlayerPrefs.SetFloat(Prefix + "CrosshairSize", CrosshairSize);
        PlayerPrefs.Save();
        Apply();
    }

    public static float Clamp(float value, float min, float max, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
}
