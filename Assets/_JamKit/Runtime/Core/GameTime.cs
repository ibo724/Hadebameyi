using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Single owner of Time.timeScale. Pause, hit-stop and slow motion each register a factor
/// instead of writing timeScale directly, so they never fight.
/// </summary>
public static class GameTime
{
    private static readonly Dictionary<object, float> factors = new Dictionary<object, float>();
    private static bool paused;

    public static bool Paused => paused;

    public static void SetPaused(bool value)
    {
        paused = value;
        Apply();
    }

    /// <summary>Registers a time factor for an owner (0..1 slows, 1 is neutral).</summary>
    public static void SetFactor(object owner, float factor)
    {
        if (owner == null) return;
        factors[owner] = Mathf.Clamp(float.IsNaN(factor) ? 1f : factor, 0f, 10f);
        Apply();
    }

    public static void ClearFactor(object owner)
    {
        if (owner != null && factors.Remove(owner)) Apply();
    }

    public static float Compute(bool isPaused, IEnumerable<float> values)
    {
        if (isPaused) return 0f;
        float scale = 1f;
        foreach (float value in values) scale *= value;
        return scale;
    }

    private static void Apply()
    {
        Time.timeScale = Compute(paused, factors.Values);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        factors.Clear();
        paused = false;
        Time.timeScale = 1f;
    }
}
