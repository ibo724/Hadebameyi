using System.Collections.Generic;

/// <summary>
/// What a roguelike run carries from one level to the next: the level number, the picked upgrades,
/// the weapons with their ammo, the carried medkits and the run's tally (kills, time). Lives in statics
/// so it survives scene loads; a lost run resets it.
/// </summary>
public static class RoguelikeRun
{
    public sealed class SavedWeapon
    {
        public WeaponData data;
        public int magazine, reserve;
    }

    /// <summary>1 for the first level of a run.</summary>
    public static int Level { get; set; } = 1;
    /// <summary>Player damage bonus (0.15 = +15%).</summary>
    public static float DamageBonus { get; set; }
    /// <summary>Extra maximum health on top of the player's base.</summary>
    public static float BonusHealth { get; set; }
    /// <summary>Weapons at the end of the last level; empty on a fresh run.</summary>
    public static readonly List<SavedWeapon> Weapons = new List<SavedWeapon>();
    /// <summary>Which of the saved weapons was in hand.</summary>
    public static int ActiveWeapon { get; set; }
    /// <summary>Grenades at the end of the last level; -1 on a fresh run.</summary>
    public static int Grenades { get; set; } = -1;
    /// <summary>Names of the picked cards, for the summary line.</summary>
    public static readonly List<string> Picked = new List<string>();
    /// <summary>How many times each perk (RoguelikePerks id) was picked.</summary>
    public static readonly Dictionary<string, int> Stacks = new Dictionary<string, int>();
    /// <summary>Killing blows still to survive (the "İkinci şans" card).</summary>
    public static int ExtraLives { get; set; }
    /// <summary>Medkits at the end of the last level; -1 on a fresh run.</summary>
    public static int Medkits { get; set; } = -1;
    /// <summary>Medkits a card gave, put in the pocket at the next level's start.</summary>
    public static int FreeMedkits { get; set; }
    /// <summary>Grenades the rank adds at the start of a run.</summary>
    public static int StartGrenades { get; set; }
    /// <summary>Extra reflex duration from the rank (0.25 = +25%).</summary>
    public static float ReflexBonus { get; set; }
    /// <summary>Extra cards on every card screen (the rank).</summary>
    public static int ExtraCards { get; set; }
    /// <summary>The rank's head start has been given to this run.</summary>
    public static bool Started { get; set; }

    // The run's tally, for the end screen.
    public static int Kills { get; set; }
    public static int Headshots { get; set; }
    public static int Elites { get; set; }
    /// <summary>Play time of the finished levels (the current one is GameLoop.RunTime).</summary>
    public static float Seconds { get; set; }

    public static void Reset()
    {
        Level = 1;
        DamageBonus = 0f;
        BonusHealth = 0f;
        Weapons.Clear();
        ActiveWeapon = 0;
        Grenades = -1;
        Picked.Clear();
        Stacks.Clear();
        ExtraLives = 0;
        Medkits = -1;
        FreeMedkits = 0;
        StartGrenades = 0;
        ReflexBonus = 0f;
        ExtraCards = 0;
        Started = false;
        Kills = Headshots = Elites = 0;
        Seconds = 0f;
        PlayerModifiers.Reset();
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Reset();
}
