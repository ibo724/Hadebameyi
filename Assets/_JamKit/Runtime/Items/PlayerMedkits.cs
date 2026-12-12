using System;
using UnityEngine;

/// <summary>
/// Medkits the player carries: one picked up goes into the pocket (up to max) instead of healing at
/// once, and the heal key (5) uses one for a fixed amount of health. Refused at full health.
/// </summary>
[RequireComponent(typeof(Health))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/İlk Yardım Çantaları")]
public sealed class PlayerMedkits : MonoBehaviour
{
    [Min(1), Tooltip("En çok taşınabilen çanta.")] public int max = 3;
    [Min(1f), Tooltip("Bir çantanın verdiği can.")] public float healAmount = 40f;
    [Min(0), Tooltip("Başlangıçta cepteki çanta.")] public int startCount;
    [Min(0f), Tooltip("İki kullanım arasındaki en az süre (sn).")] public float useCooldown = 0.5f;
    public SoundCue useSound;

    public static PlayerMedkits Current { get; private set; }
    /// <summary>(new count)</summary>
    public event Action<int> Changed;

    public int Count { get; private set; }
    public bool IsFull => Count >= max;

    private Health health;
    private float nextUse;

    private void Awake()
    {
        health = GetComponent<Health>();
        Count = Mathf.Clamp(startCount, 0, max);
    }

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (GameInput.HealPressed) TryUse();
        HudController.SetMedkits(Count, max);
    }

    /// <summary>Puts medkits in the pocket. False when it is already full.</summary>
    public bool Add(int amount = 1)
    {
        if (amount <= 0 || IsFull) return false;
        Count = Mathf.Min(Count + amount, max);
        Changed?.Invoke(Count);
        return true;
    }

    /// <summary>Uses one medkit. False (with a short message) when there is none or health is full.</summary>
    public bool TryUse()
    {
        if (Time.time < nextUse || health == null || !health.Alive) return false;
        if (Count <= 0)
        {
            HudController.Toast("İLK YARDIM ÇANTASI YOK", 1.2f);
            return false;
        }
        if (!health.Heal(healAmount))
        {
            HudController.Toast("CAN DOLU", 1f);
            return false;
        }
        Count--;
        nextUse = Time.time + useCooldown;
        HudController.Toast($"+{Mathf.RoundToInt(healAmount)} CAN", 1.5f);
        if (useSound != null) AudioService.Play2D(useSound);
        Changed?.Invoke(Count);
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}
