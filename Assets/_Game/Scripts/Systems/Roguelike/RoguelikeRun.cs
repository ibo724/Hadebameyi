using System.Collections.Generic;

/// <summary>
/// What a roguelike run carries from one level to the next: the level number, the picked upgrades
/// and the weapons with their ammo. Lives in statics so it survives scene loads; a lost run resets it.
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
    /// <summary>Grenades at the end of the last level; -1 on a fresh run.</summary>
    public static int Grenades { get; set; } = -1;
    /// <summary>Names of the picked cards, for the summary line.</summary>
    public static readonly List<string> Picked = new List<string>();

    public static void Reset()
    {
        Level = 1;
        DamageBonus = 0f;
        BonusHealth = 0f;
        Weapons.Clear();
        Grenades = -1;
        Picked.Clear();
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Reset();
}
