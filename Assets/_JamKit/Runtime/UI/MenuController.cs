using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Title, pause, settings and end screens driven by GameLoop state, with 0.3 s fades. The title
/// screen uses the live level as its backdrop (set GameLoop.startImmediately off to show it).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Arayüz/Menüler")]
public sealed class MenuController : MonoBehaviour
{
    [Header("Metinler")]
    public string gameName = "HADEBAMEYİ";
    public string startPrompt = "Başlamak için Başla'ya bas";
    public string winTitle = "GÖREV TAMAMLANDI";
    public string loseTitle = "BAŞARISIZ";

    [Header("Bağlantılar (kurucu doldurur)")]
    public CanvasGroup fade;
    public CanvasGroup titlePanel, pausePanel, settingsPanel, endPanel;
    public TextMeshProUGUI titleName, titlePrompt, endTitle, endReason, endStats;
    [Tooltip("Duraklatma ekranında oyun modunun bilgisi (roguelike: bölüm, kartlar).")] public TextMeshProUGUI pauseInfo;
    public Selectable titleFirst, pauseFirst, settingsFirst, endFirst;
    public Slider sensitivity, fieldOfView, masterVolume, musicVolume, sfxVolume;
    public Toggle invertY, cameraShake, fullscreen, mute;
    [Tooltip("Nişangah stili / rengi (tam sayı kaydırıcı) ve boyutu.")] public Slider crosshairStyle, crosshairColor, crosshairSize;
    [Tooltip("Zorluk: 0 Kolay, 1 Normal, 2 Zor.")] public Slider difficulty;
    public SoundCue clickSound;
    public Color winColor = new Color(0.84f, 0.7f, 0.35f);
    public Color loseColor = new Color(0.85f, 0.3f, 0.25f);

    /// <summary>Set before reloading a level to show its title screen instead of starting at once.</summary>
    public static bool ShowTitleNextLoad;
    public static MenuController Current { get; private set; }
    /// <summary>Extra lines under the end screen's time (a game mode's run summary); null for none.</summary>
    public static System.Func<string> EndSummary;
    /// <summary>Lines on the pause screen (a game mode's run so far); null for none.</summary>
    public static System.Func<string> PauseSummary;

    private CanvasGroup settingsReturn;
    private bool loading, endShown;

    private void Awake()
    {
        Current = this;
        if (ShowTitleNextLoad && FindFirstObjectByType<GameLoop>() is GameLoop loop) loop.startImmediately = false;
        ShowTitleNextLoad = false;
        foreach (CanvasGroup g in new[] { titlePanel, pausePanel, settingsPanel, endPanel }) Show(g, false);
        if (fade != null) fade.alpha = 1f;
    }

    private void OnEnable() => GameLoop.StateChanged += OnStateChanged;

    private void OnDisable()
    {
        GameLoop.StateChanged -= OnStateChanged;
        GameLoop.PauseHandledElsewhere = false;
        if (Current == this) Current = null;
    }

    private void Start()
    {
        if (titleName != null) titleName.text = gameName;
        if (titlePrompt != null) titlePrompt.text = startPrompt;
        BindSettings();
        StartCoroutine(Fade(0f));
        GameLoop loop = GameLoop.Current;
        if (loop != null && loop.State == RunState.Ready && !loop.startImmediately) Open(titlePanel, titleFirst);
    }

    private void Update()
    {
        if (titlePrompt != null && titlePanel != null && titlePanel.alpha > 0f)
            titlePrompt.alpha = 0.5f + 0.5f * Mathf.PingPong(Time.unscaledTime / 0.8f, 1f);
        if (settingsPanel != null && settingsPanel.alpha > 0.5f && GameInput.PausePressed) OnBack();
        // R on the end screen: straight into the next attempt.
        if (endShown && !loading && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame) OnRestart();
    }

    private void OnStateChanged(RunState previous, RunState next)
    {
        switch (next)
        {
            case RunState.Paused:
                if (pauseInfo != null) pauseInfo.text = PauseSummary?.Invoke() ?? "";
                Open(pausePanel, pauseFirst);
                break;
            case RunState.Running:
                CloseAll();
                break;
            case RunState.Won:
            case RunState.Lost:
                StartCoroutine(ShowEnd(next == RunState.Won));
                break;
        }
    }

    private IEnumerator ShowEnd(bool won)
    {
        yield return new WaitForSecondsRealtime(0.8f);
        GameLoop loop = GameLoop.Current;
        if (endTitle != null)
        {
            endTitle.text = won ? winTitle : loseTitle;
            endTitle.color = won ? winColor : loseColor;
        }
        if (endReason != null) endReason.text = loop != null ? loop.EndReason : "";
        if (endStats != null && loop != null)
        {
            int seconds = Mathf.FloorToInt(loop.RunTime);
            endStats.text = $"SÜRE  {seconds / 60}:{seconds % 60:00}";
            string summary = EndSummary?.Invoke();
            if (!string.IsNullOrEmpty(summary)) endStats.text += "\n\n" + summary;
        }
        Open(endPanel, endFirst);
        endShown = true;
    }

    // ---- Buttons (wired by the prefab builder) ----

    public void OnStart() { Click(); GameLoop.Current?.StartRun(); }
    public void OnResume() { Click(); GameLoop.Current?.Resume(); }
    public void OnRestart() { Click(); Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path, false); }
    public void OnMainMenu() { Click(); Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path, true); }

    public void OnSettings()
    {
        Click();
        settingsReturn = titlePanel != null && titlePanel.alpha > 0.5f ? titlePanel : pausePanel;
        Open(settingsPanel, settingsFirst);
        GameLoop.PauseHandledElsewhere = true;
    }

    public void OnBack()
    {
        Click();
        GameLoop.PauseHandledElsewhere = false;
        Open(settingsReturn != null ? settingsReturn : pausePanel, settingsReturn == titlePanel ? titleFirst : pauseFirst);
    }

    public void OnDefaults()
    {
        Click();
        GameSettings.ResetToDefaults();
        BindSettings();
    }

    public void OnQuit()
    {
        Click();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>Fades out, then loads a scene (by path or name). titleScreen shows the title there.</summary>
    public void Load(string scene, bool titleScreen)
    {
        if (loading) return;
        loading = true;
        StartCoroutine(LoadRoutine(scene, titleScreen));
    }

    private IEnumerator LoadRoutine(string scene, bool titleScreen)
    {
        yield return Fade(1f);
        ShowTitleNextLoad = titleScreen;
        GameLoop.LoadScene(scene);
    }

    private void BindSettings()
    {
        Bind(sensitivity, GameSettings.MouseSensitivity, GameSettings.SetMouseSensitivity);
        Bind(fieldOfView, GameSettings.FieldOfView, GameSettings.SetFieldOfView);
        Bind(masterVolume, GameSettings.MasterVolume, GameSettings.SetMasterVolume);
        Bind(musicVolume, GameSettings.MusicVolume, GameSettings.SetMusicVolume);
        Bind(sfxVolume, GameSettings.SfxVolume, GameSettings.SetSfxVolume);
        Bind(invertY, GameSettings.InvertY, GameSettings.SetInvertY);
        Bind(cameraShake, GameSettings.CameraShakeOn, GameSettings.SetCameraShake);
        Bind(fullscreen, GameSettings.Fullscreen, GameSettings.SetFullscreen);
        Bind(difficulty, GameSettings.Difficulty, v =>
        {
            GameSettings.SetDifficulty(Mathf.RoundToInt(v));
            NameDifficulty();
        });
        NameDifficulty();
        Bind(mute, GameSettings.Muted, GameSettings.SetMuted);
        Bind(crosshairStyle, GameSettings.CrosshairStyle, v =>
        {
            GameSettings.SetCrosshairStyle(Mathf.RoundToInt(v));
            NameRow(crosshairStyle, "Nişangah: " + GameSettings.CrosshairStyleNames[GameSettings.CrosshairStyle]);
        });
        NameRow(crosshairStyle, "Nişangah: " + GameSettings.CrosshairStyleNames[GameSettings.CrosshairStyle]);
        Bind(crosshairColor, GameSettings.CrosshairColor, v =>
        {
            GameSettings.SetCrosshairColor(Mathf.RoundToInt(v));
            NameRow(crosshairColor, "Renk: " + GameSettings.CrosshairColorNames[GameSettings.CrosshairColor]);
        });
        NameRow(crosshairColor, "Renk: " + GameSettings.CrosshairColorNames[GameSettings.CrosshairColor]);
        Bind(crosshairSize, GameSettings.CrosshairSize, GameSettings.SetCrosshairSize);
    }

    /// <summary>A whole-number row names its choice: "Nişangah: Nokta".</summary>
    private static void NameRow(Slider slider, string label)
    {
        if (slider == null) return;
        var text = slider.transform.parent.GetComponentInChildren<TMPro.TMP_Text>();
        if (text != null) text.text = label;
    }

    /// <summary>The difficulty row says the level by name: "Zorluk: Normal".</summary>
    private void NameDifficulty()
    {
        if (difficulty == null) return;
        var label = difficulty.transform.parent.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null) label.text = "Zorluk: " + DifficultyProfile.Current.name;
    }

    private static void Bind(Slider slider, float value, System.Action<float> set)
    {
        if (slider == null) return;
        slider.onValueChanged.RemoveAllListeners();
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v => set(v));
    }

    private static void Bind(Toggle toggle, bool value, System.Action<bool> set)
    {
        if (toggle == null) return;
        toggle.onValueChanged.RemoveAllListeners();
        toggle.SetIsOnWithoutNotify(value);
        toggle.onValueChanged.AddListener(v => set(v));
    }

    private void Open(CanvasGroup panel, Selectable first)
    {
        foreach (CanvasGroup g in new[] { titlePanel, pausePanel, settingsPanel, endPanel }) Show(g, g == panel);
        if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private void CloseAll()
    {
        foreach (CanvasGroup g in new[] { titlePanel, pausePanel, settingsPanel, endPanel }) Show(g, false);
        GameLoop.PauseHandledElsewhere = false;
    }

    private static void Show(CanvasGroup group, bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private IEnumerator Fade(float target)
    {
        if (fade == null) yield break;
        float start = fade.alpha;
        fade.blocksRaycasts = target > 0.5f;
        yield return Ease.Tween(0.3f, t => fade.alpha = Mathf.Lerp(start, target, t));
    }

    private void Click()
    {
        if (clickSound != null) AudioService.Play2D(clickSound);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        ShowTitleNextLoad = false;
        EndSummary = null;
        PauseSummary = null;
    }
}
