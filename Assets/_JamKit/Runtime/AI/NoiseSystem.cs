using System;
using UnityEngine;

/// <summary>Sounds enemies can hear: gunshots, explosions, running, thrown objects, alarms.</summary>
public static class NoiseSystem
{
    /// <summary>(position, radius, source)</summary>
    public static event Action<Vector3, float, GameObject> Heard;

    public static void Emit(Vector3 position, float radius, GameObject source = null)
    {
        if (radius > 0f) Heard?.Invoke(position, radius, source);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Heard = null;
}
