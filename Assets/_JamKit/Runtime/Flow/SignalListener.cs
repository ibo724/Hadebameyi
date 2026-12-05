using UnityEngine;
using UnityEngine.Events;

/// <summary>Runs its UnityEvent whenever the assigned signal is raised.</summary>
[AddComponentMenu("Hadebameyi/Akış/Sinyal Dinleyici")]
public sealed class SignalListener : MonoBehaviour
{
    [Tooltip("Dinlenecek sinyal.")]
    public GameSignal signal;
    [Tooltip("Yalnız ilk seferde çalışsın.")]
    public bool once;
    public UnityEvent onRaised = new UnityEvent();

    private bool fired;

    private void OnEnable()
    {
        if (signal != null) signal.Raised += Handle;
    }

    private void OnDisable()
    {
        if (signal != null) signal.Raised -= Handle;
    }

    private void Handle()
    {
        if (once && fired) return;
        fired = true;
        onRaised.Invoke();
    }
}
