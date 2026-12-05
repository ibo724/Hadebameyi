using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum RunState
{
    [InspectorName("Hazır")] Ready,
    [InspectorName("Oynanıyor")] Running,
    [InspectorName("Duraklatıldı")] Paused,
    [InspectorName("Kazanıldı")] Won,
    [InspectorName("Kaybedildi")] Lost
}

/// <summary>
/// The one owner of run state in a level scene. UI, audio and feel systems subscribe to
/// <see cref="StateChanged"/> instead of reaching into gameplay code.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-200)]
[AddComponentMenu("Hadebameyi/Akış/Oyun Döngüsü")]
public sealed class GameLoop : MonoBehaviour
{
    [Header("Başlangıç")]
    [Tooltip("Sahne açılınca oyun hemen başlasın. Kapalıysa başlık ekranı StartRun() çağırır.")]
    public bool startImmediately = true;
    [Tooltip("Oynanırken fare imlecini kilitle.")]
    public bool lockCursorWhileRunning = true;
    [Tooltip("Esc / Start ile duraklatılabilsin.")]
    public bool allowPause = true;

    [Header("Sinyaller (isteğe bağlı)")]
    [Tooltip("Bu sinyal gelince kazanılır.")]
    public GameSignal winSignal;
    [Tooltip("Bu sinyal gelince kaybedilir.")]
    public GameSignal loseSignal;

    [Header("Olaylar")]
    public UnityEvent onStarted = new UnityEvent();
    public UnityEvent onPaused = new UnityEvent();
    public UnityEvent onResumed = new UnityEvent();
    public UnityEvent onWon = new UnityEvent();
    public UnityEvent onLost = new UnityEvent();

    /// <summary>The active level's loop, or null in scenes without one.</summary>
    public static GameLoop Current { get; private set; }

    /// <summary>(previous, next) for every transition of the current loop.</summary>
    public static event Action<RunState, RunState> StateChanged;

    /// <summary>Raised just before a restart or scene change so registries can clear themselves.</summary>
    public static event Action RunEnding;

    public RunState State { get; private set; } = RunState.Ready;
    /// <summary>Seconds of play (scaled time) since StartRun.</summary>
    public float RunTime { get; private set; }
    /// <summary>Short reason shown on the end screen (e.g. "Veri alındı").</summary>
    public string EndReason { get; private set; } = "";

    public bool IsRunning => State == RunState.Running;

    private void Awake()
    {
        if (Current != null && Current != this)
        {
            Debug.LogWarning("Sahnede birden fazla Oyun Döngüsü var; yalnız ilki kullanılır.", this);
            enabled = false;
            return;
        }
        Current = this;
        GameTime.ResetAll();
        GameInput.PushLock(this);
        PlayerSpawn.SpawnAtScaleRefIfNeeded();
    }

    private void OnEnable()
    {
        if (winSignal != null) winSignal.Raised += WinFromSignal;
        if (loseSignal != null) loseSignal.Raised += LoseFromSignal;
    }

    private void OnDisable()
    {
        if (winSignal != null) winSignal.Raised -= WinFromSignal;
        if (loseSignal != null) loseSignal.Raised -= LoseFromSignal;
    }

    private void Start()
    {
        if (startImmediately) StartRun();
        else ApplyCursor();
    }

    private void Update()
    {
        if (State == RunState.Running) RunTime += Time.deltaTime;
        if (allowPause && GameInput.PausePressed && !PauseHandledElsewhere)
        {
            if (State == RunState.Running) Pause();
            else if (State == RunState.Paused) Resume();
        }
    }

    /// <summary>Set by a pause menu that wants to handle Esc itself (e.g. to close a settings page first).</summary>
    public static bool PauseHandledElsewhere { get; set; }

    public void StartRun()
    {
        if (!CanTransition(State, RunState.Running) || State == RunState.Paused) return;
        RunTime = 0f;
        Set(RunState.Running);
        onStarted.Invoke();
    }

    public void Pause()
    {
        if (!CanTransition(State, RunState.Paused)) return;
        Set(RunState.Paused);
        onPaused.Invoke();
    }

    public void Resume()
    {
        if (State != RunState.Paused) return;
        Set(RunState.Running);
        onResumed.Invoke();
    }

    public void TogglePause()
    {
        if (State == RunState.Running) Pause();
        else Resume();
    }

    public void Win() => Win("");
    public void Lose() => Lose("");

    public void Win(string reason)
    {
        if (!CanTransition(State, RunState.Won)) return;
        EndReason = reason ?? "";
        Set(RunState.Won);
        onWon.Invoke();
    }

    public void Lose(string reason)
    {
        if (!CanTransition(State, RunState.Lost)) return;
        EndReason = reason ?? "";
        Set(RunState.Lost);
        onLost.Invoke();
    }

    /// <summary>Reloads the active scene for a clean run.</summary>
    public void Restart()
    {
        LoadScene(SceneManager.GetActiveScene().path);
    }

    /// <summary>Ends the run and loads a scene by path or name (works for scenes outside Build Settings in the editor).</summary>
    public static void LoadScene(string pathOrName)
    {
        RunEnding?.Invoke();
        GameTime.ResetAll();
#if UNITY_EDITOR
        if (pathOrName.EndsWith(".unity") && SceneUtility.GetBuildIndexByScenePath(pathOrName) < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(pathOrName,
                new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(pathOrName);
    }

    /// <summary>Allowed transitions; Won and Lost only leave through a restart.</summary>
    public static bool CanTransition(RunState from, RunState to)
    {
        switch (from)
        {
            case RunState.Ready: return to == RunState.Running;
            case RunState.Running: return to == RunState.Paused || to == RunState.Won || to == RunState.Lost;
            case RunState.Paused: return to == RunState.Running || to == RunState.Lost;
            default: return false;
        }
    }

    private void Set(RunState next)
    {
        RunState previous = State;
        State = next;
        GameTime.SetPaused(next == RunState.Paused);
        if (next == RunState.Running) GameInput.PopLock(this);
        else GameInput.PushLock(this);
        ApplyCursor();
        StateChanged?.Invoke(previous, next);
    }

    private void ApplyCursor()
    {
        GameInput.SetCursorLocked(lockCursorWhileRunning && State == RunState.Running);
    }

    private void WinFromSignal() => Win(winSignal != null ? winSignal.name : "");
    private void LoseFromSignal() => Lose(loseSignal != null ? loseSignal.name : "");

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && State == RunState.Running && allowPause && !Application.isEditor) Pause();
    }

    private void OnDestroy()
    {
        GameInput.PopLock(this);
        if (Current == this) Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        StateChanged = null;
        RunEnding = null;
        PauseHandledElsewhere = false;
    }
}
