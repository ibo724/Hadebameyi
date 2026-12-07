using UnityEngine;

public enum BodyPart
{
    [InspectorName("Diğer")] Other,
    [InspectorName("Kafa")] Head,
    [InspectorName("Gövde")] Torso,
    [InspectorName("Kol")] Arm,
    [InspectorName("Bacak")] Leg
}

/// <summary>A collider part (head, limb, weak spot) that forwards damage to the Health above it with a multiplier.</summary>
[AddComponentMenu("Hadebameyi/Savaş/Vuruş Bölgesi")]
public sealed class Hitbox : MonoBehaviour, IDamageable
{
    [Min(0f), Tooltip("Hasar çarpanı. Kafa için 2.")] public float multiplier = 1f;
    [Tooltip("Zayıf nokta (kafa): isabet işareti farklı gösterilir.")] public bool weakPoint;
    [Tooltip("Boşsa üst nesnelerdeki Can bileşeni kullanılır.")] public Health target;
    [Tooltip("Beden parçası: tepki, kopma ve parçalanma buna göre.")] public BodyPart part;

    public bool Alive => Target != null && Target.Alive;
    private Health Target => target != null ? target : (target = GetComponentInParent<Health>());

    public float ApplyDamage(DamageInfo info)
    {
        if (Target == null) return 0f;
        info.Amount *= multiplier;
        info.WeakPoint |= weakPoint;
        info.HitPart = this;
        return Target.ApplyDamage(info);
    }
}
