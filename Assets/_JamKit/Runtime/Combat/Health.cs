using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Hit points for players, enemies and breakables. Died fires once; Restore revives.
/// Damage per type can be scaled (e.g. a barrel that only explosions hurt).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Savaş/Can")]
public sealed class Health : MonoBehaviour, IDamageable
{
    [Serializable]
    public struct TypeMultiplier
    {
        public DamageType type;
        [Min(0f)] public float multiplier;
    }

    [Min(1f), Tooltip("En yüksek can.")] public float maximum = 100f;
    [Min(0f), Tooltip("Hasar aldıktan sonra bu süre boyunca yeni hasar alınmaz (sn).")] public float invulnerability;
    [Min(0f), Tooltip("Saniyede yenilenen can (0 = yenilenmez).")] public float regenPerSecond;
    [Min(0f), Tooltip("Son hasardan sonra yenilenme başlamadan önceki bekleme (sn).")] public float regenDelay = 3f;
    [Tooltip("Hasar türüne göre çarpan (listede yoksa 1).")] public TypeMultiplier[] typeMultipliers = new TypeMultiplier[0];
    [Tooltip("Ölünce bu nesne yok edilsin (saniye; 0 = yok edilmez).")] public float destroyAfterDeath;

    public UnityEvent onDamaged = new UnityEvent();
    public UnityEvent onDied = new UnityEvent();

    /// <summary>Applied damage (after multipliers).</summary>
    public event Action<DamageInfo> Damaged;
    public event Action<float> Healed;
    /// <summary>(current, maximum) after any change.</summary>
    public event Action<float, float> Changed;
    public event Action<DamageInfo> Died;
    /// <summary>A blow that would have killed was survived by spending an extra life.</summary>
    public event Action Revived;

    public float Current { get { EnsureInit(); return current; } }
    public bool Alive => Current > 0f;
    public float Normalized => Current / Mathf.Max(1f, maximum);
    public DamageInfo LastDamage { get; private set; }
    /// <summary>When true, damage is ignored (cheats, cutscenes).</summary>
    public bool Invincible { get; set; }
    /// <summary>Multiplies all damage taken (the player's run upgrades set it; 1 = normal).</summary>
    public float IncomingScale { get; set; } = 1f;
    /// <summary>Times a killing blow is survived (back up at half health instead).</summary>
    public int ExtraLives { get; set; }

    private float current;
    private bool initialized;
    private float lastDamageTime = float.NegativeInfinity;

    private void Awake() => EnsureInit();

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;
        current = maximum;
    }

    private void Update()
    {
        if (regenPerSecond <= 0f || !Alive || current >= maximum) return;
        if (Time.time - lastDamageTime < regenDelay) return;
        Heal(regenPerSecond * Time.deltaTime);
    }

    public float ApplyDamage(DamageInfo info)
    {
        EnsureInit();
        if (!Alive || Invincible || !(info.Amount > 0f) || float.IsInfinity(info.Amount)) return 0f;
        if (invulnerability > 0f && Time.time - lastDamageTime < invulnerability) return 0f;
        float applied = Mathf.Min(current, info.Amount * MultiplierFor(info.Type) * IncomingScale);
        if (applied <= 0f) return 0f;

        current -= applied;
        lastDamageTime = Time.time;
        info.Amount = applied;
        LastDamage = info;
        Damaged?.Invoke(info);
        onDamaged.Invoke();
        Changed?.Invoke(current, maximum);
        if (current <= 0f && ExtraLives > 0)
        {
            ExtraLives--;
            current = maximum * 0.5f;
            Changed?.Invoke(current, maximum);
            Revived?.Invoke();
            return applied;
        }
        if (current <= 0f)
        {
            current = 0f;
            Died?.Invoke(info);
            onDied.Invoke();
            if (destroyAfterDeath > 0f) Destroy(gameObject, destroyAfterDeath);
        }
        return applied;
    }

    /// <summary>Returns false if dead, already full or the amount is invalid.</summary>
    public bool Heal(float amount)
    {
        EnsureInit();
        if (!Alive || !(amount > 0f) || current >= maximum) return false;
        float before = current;
        current = Mathf.Min(maximum, current + amount);
        Healed?.Invoke(current - before);
        Changed?.Invoke(current, maximum);
        return true;
    }

    public void Restore()
    {
        EnsureInit();
        current = maximum;
        lastDamageTime = float.NegativeInfinity;
        Changed?.Invoke(current, maximum);
    }

    public void Kill(GameObject source = null)
    {
        EnsureInit();
        bool wasInvincible = Invincible;
        Invincible = false;
        float savedInvulnerability = invulnerability;
        invulnerability = 0f;
        int lives = ExtraLives;
        ExtraLives = 0;
        ApplyDamage(new DamageInfo(current / Mathf.Max(0.0001f, MultiplierFor(DamageType.Generic) * IncomingScale) + 1f,
            DamageType.Generic, source, transform.position, Vector3.zero));
        invulnerability = savedInvulnerability;
        Invincible = wasInvincible;
        ExtraLives = lives;
    }

    public float MultiplierFor(DamageType type)
    {
        foreach (TypeMultiplier m in typeMultipliers)
            if (m.type == type) return m.multiplier;
        return 1f;
    }

    private void OnValidate()
    {
        maximum = Mathf.Max(1f, maximum);
    }
}
