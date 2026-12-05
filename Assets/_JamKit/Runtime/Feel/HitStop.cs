using System.Collections;
using UnityEngine;

/// <summary>Freezes (or slows) time for a few frames on big hits. Overlapping calls extend, never stack.</summary>
public static class HitStop
{
    private static readonly object Owner = new object();
    private static float until;
    private static Coroutine routine;

    /// <summary>Global switch for accessibility or testing.</summary>
    public static bool Enabled = true;

    public static void Do(float seconds, float timeScale = 0.05f)
    {
        if (!Enabled || seconds <= 0f || GameTime.Paused) return;
        until = Mathf.Max(until, Time.unscaledTime + seconds);
        GameTime.SetFactor(Owner, timeScale);
        if (routine == null) routine = FeelHost.Run(Wait());
    }

    private static IEnumerator Wait()
    {
        while (Time.unscaledTime < until) yield return null;
        GameTime.ClearFactor(Owner);
        routine = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        until = 0f;
        routine = null;
        Enabled = true;
    }
}
