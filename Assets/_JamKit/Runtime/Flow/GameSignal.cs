using System;
using UnityEngine;

/// <summary>
/// A named event asset. Anything can raise it (a UnityEvent can call Raise directly) and
/// any SignalListener reacts, so designers wire gameplay without code.
/// </summary>
[CreateAssetMenu(fileName = "SIG_Yeni", menuName = "Hadebameyi/Sinyal")]
public sealed class GameSignal : ScriptableObject
{
    [TextArea, Tooltip("Bu sinyal ne zaman gönderilir? (Yalnız not, oyunu etkilemez.)")]
    public string note;
    [Tooltip("Gönderildiğinde Console'a yazsın mı?")]
    public bool logWhenRaised;

    public event Action Raised;

    public void Raise()
    {
        if (logWhenRaised) Debug.Log($"Sinyal: {name}", this);
        Raised?.Invoke();
    }
}
