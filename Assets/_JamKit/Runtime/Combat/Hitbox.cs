using System;
using UnityEngine;

public enum BodyPart
{
    [InspectorName("Diğer")] Other,
    [InspectorName("Kafa")] Head,
    [InspectorName("Gövde")] Torso,
    [InspectorName("Kol")] Arm,
    [InspectorName("Bacak")] Leg
}

/// <summary>
/// A collider part (head, limb, weak spot) that forwards damage to the Health above it with a multiplier.
/// It can also be armour that wears down and breaks off, or a shield that lets nothing through.
/// </summary>
[AddComponentMenu("Hadebameyi/Savaş/Vuruş Bölgesi")]
public sealed class Hitbox : MonoBehaviour, IDamageable
{
    [Min(0f), Tooltip("Hasar çarpanı. Kafa için 2.")] public float multiplier = 1f;
    [Tooltip("Zayıf nokta (kafa): isabet işareti farklı gösterilir.")] public bool weakPoint;
    [Tooltip("Boşsa üst nesnelerdeki Can bileşeni kullanılır.")] public Health target;
    [Tooltip("Beden parçası: tepki, kopma ve parçalanma buna göre.")] public BodyPart part;

    [Header("Zırh ve kalkan")]
    [Min(0f), Tooltip("Zırh dayanıklılığı (0 = zırh yok). Vuruşlar önce zırhı aşındırır; bitince zırh kırılıp düşer.")] public float armor;
    [Range(0f, 1f), Tooltip("Zırh sağlamken içeri geçen hasar oranı.")] public float armorPassThrough = 0.2f;
    [Tooltip("Kalkan: hiç hasar geçirmez, kırılmaz. Yandan, arkadan ya da bombayla vurulmalı.")] public bool shield;

    /// <summary>Armour or the shield stopped (part of) a hit.</summary>
    public event Action<Hitbox, DamageInfo> Deflected;
    /// <summary>The armour wore through.</summary>
    public event Action<Hitbox> Broken;

    public bool Armored => shield || armor > 0f;
    public bool Alive => Target != null && Target.Alive;
    private Health Target => target != null ? target : (target = GetComponentInParent<Health>());

    public float ApplyDamage(DamageInfo info)
    {
        if (Target == null) return 0f;
        info.Amount *= multiplier;
        info.WeakPoint |= weakPoint;
        info.HitPart = this;
        if (Armored && Target.Alive)
        {
            float incoming = info.Amount;
            info.Armored = true;
            info.Gore = 0f;
            info.WeakPoint = false;
            if (shield) info.Amount = 0f;
            else
            {
                info.Amount *= armorPassThrough;
                armor = Mathf.Max(0f, armor - incoming);
            }
            Deflected?.Invoke(this, info);
            if (!shield && armor <= 0f) Broken?.Invoke(this);
            if (info.Amount <= 0f) return 0f;
        }
        return Target.ApplyDamage(info);
    }
}
