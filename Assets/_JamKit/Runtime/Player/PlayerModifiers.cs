/// <summary>
/// Run-wide multipliers on the player's own combat, set by game modes such as the roguelike's upgrade
/// cards. Everything is 1 by default; the weapons and the knife read them (damage taken: Health.IncomingScale).
/// Reset when Play starts.
/// </summary>
public static class PlayerModifiers
{
    /// <summary>All damage the player deals, read at the moment of the hit (conditional upgrades change it live).</summary>
    public static float Damage { get; set; } = 1f;
    /// <summary>Shots per second (1.2 = 20% faster).</summary>
    public static float FireRate { get; set; } = 1f;
    /// <summary>Reload speed (1.25 = reloads take 20% less time).</summary>
    public static float ReloadSpeed { get; set; } = 1f;
    /// <summary>Extra multiplier on the player's bullet weak-point (head) hits.</summary>
    public static float Headshot { get; set; } = 1f;
    /// <summary>Knife damage.</summary>
    public static float Knife { get; set; } = 1f;

    public static void Reset()
    {
        Damage = 1f;
        FireRate = 1f;
        ReloadSpeed = 1f;
        Headshot = 1f;
        Knife = 1f;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Reset();
}
