using UnityEngine;

/// <summary>Jam kit physics layers (slots 12-19) and the masks every system shares.</summary>
public static class GameLayers
{
    public const int First = 12;
    public const int Player = 12;
    public const int Enemy = 13;
    public const int Interactable = 14;
    public const int Pickup = 15;
    public const int Projectile = 16;
    public const int Viewmodel = 17;
    public const int Ragdoll = 18;
    public const int Trigger = 19;

    /// <summary>Layer names in slot order, starting at <see cref="First"/>.</summary>
    public static readonly string[] Names =
    {
        "Player", "Enemy", "Interactable", "Pickup", "Projectile", "Viewmodel", "Ragdoll", "Trigger"
    };

    public const int IgnoreRaycast = 2;

    /// <summary>What bullets and hitscan rays can hit.</summary>
    public static int ShotMask => ~(Bit(IgnoreRaycast) | Bit(Viewmodel) | Bit(Trigger) | Bit(Pickup) | Bit(Ragdoll));

    /// <summary>What blocks line of sight (AI vision, interaction rays).</summary>
    public static int SightMask => ~(Bit(IgnoreRaycast) | Bit(Viewmodel) | Bit(Trigger) | Bit(Pickup)
        | Bit(Projectile) | Bit(Player) | Bit(Enemy) | Bit(Ragdoll));

    /// <summary>What the interaction ray can stop on.</summary>
    public static int InteractMask => ~(Bit(IgnoreRaycast) | Bit(Viewmodel) | Bit(Trigger) | Bit(Player) | Bit(Ragdoll));

    public static int Bit(int layer) => 1 << layer;
}
