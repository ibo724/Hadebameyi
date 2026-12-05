using UnityEngine;

/// <summary>Connects the player's Health to the run: death loses the run, hard landings hurt.</summary>
[RequireComponent(typeof(Health), typeof(PlayerMotor))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Canı")]
public sealed class PlayerVitals : MonoBehaviour
{
    [Tooltip("Bu düşme hızının üstünde hasar alınır (m/sn). 12 ≈ 3,3 m yükseklik.")]
    public float fallDamageSpeed = 12f;
    [Tooltip("Eşiğin üstündeki her 1 m/sn için hasar.")]
    public float fallDamagePerSpeed = 8f;
    [Tooltip("Ölünce bitiş ekranında görünen sebep.")]
    public string deathReason = "Öldün";

    public Health Health { get; private set; }
    private PlayerMotor motor;

    private void Awake()
    {
        Health = GetComponent<Health>();
        motor = GetComponent<PlayerMotor>();
    }

    private void OnEnable()
    {
        Health.Died += OnDied;
        motor.Landed += OnLanded;
    }

    private void OnDisable()
    {
        Health.Died -= OnDied;
        motor.Landed -= OnLanded;
    }

    private void OnLanded(float fallSpeed)
    {
        float over = fallSpeed - fallDamageSpeed;
        if (over > 0f)
            Health.ApplyDamage(new DamageInfo(over * fallDamagePerSpeed, DamageType.Fall, null, transform.position, Vector3.down));
    }

    private void OnDied(DamageInfo info)
    {
        motor.ExternalControl = true;
        if (GameLoop.Current != null) GameLoop.Current.Lose(deathReason);
    }
}
