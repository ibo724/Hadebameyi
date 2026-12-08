using UnityEngine;

public enum DamageType
{
    [InspectorName("Genel")] Generic,
    [InspectorName("Mermi")] Bullet,
    [InspectorName("Patlama")] Explosion,
    [InspectorName("Yakın dövüş")] Melee,
    [InspectorName("Ateş")] Fire,
    [InspectorName("Düşme")] Fall,
    [InspectorName("Çevre")] Environment
}

/// <summary>Everything a hit carries. Amount is before multipliers.</summary>
public struct DamageInfo
{
    public float Amount;
    public DamageType Type;
    /// <summary>Who caused it (player, enemy, barrel). May be null.</summary>
    public GameObject Source;
    public Vector3 Point;
    /// <summary>Direction the hit travels (from source toward target).</summary>
    public Vector3 Direction;
    /// <summary>Knockback in m/s added to the target.</summary>
    public float Force;
    /// <summary>Set by Hitbox when a weak point (head) was hit.</summary>
    public bool WeakPoint;
    /// <summary>0..1: how hard the hit staggers (interrupts) the target. Weapons set it.</summary>
    public float Stagger;
    /// <summary>0..1: how violently the hit can tear the body apart (gibs, severed limbs).</summary>
    public float Gore;
    /// <summary>The body part that was hit, if any (set by Hitbox).</summary>
    public Hitbox HitPart;
    /// <summary>Armour or a shield took the hit (sparks instead of blood).</summary>
    public bool Armored;

    public DamageInfo(float amount, DamageType type, GameObject source, Vector3 point, Vector3 direction, float force = 0f)
    {
        Amount = amount;
        Type = type;
        Source = source;
        Point = point;
        Direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.zero;
        Force = force;
        WeakPoint = false;
        Stagger = 0f;
        Gore = 0f;
        HitPart = null;
        Armored = false;
    }
}

/// <summary>Anything that can take damage: Health, Hitbox, breakables.</summary>
public interface IDamageable
{
    bool Alive { get; }
    /// <summary>Returns the amount actually applied (0 if ignored).</summary>
    float ApplyDamage(DamageInfo info);
}
