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
    [Tooltip("Ölünce oyunu kaybetmek yerine son kontrol noktasında yeniden doğ.")]
    public bool respawnAtCheckpoint;
    [Tooltip("Yeniden doğma hakkı (-1 = sınırsız). Bitince oyun kaybedilir.")]
    public int lives = -1;
    [Min(0f)] public float respawnDelay = 1.5f;
    [Tooltip("Yeniden doğunca bu kadar saniye hasar almaz (sn): doğar doğmaz vurulmasın, sipere geçebilsin.")]
    [Min(0f)] public float respawnProtection = 2f;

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
        if (respawnAtCheckpoint && lives != 0)
        {
            if (lives > 0) lives--;
            StartCoroutine(Respawn());
            return;
        }
        if (GameLoop.Current != null) GameLoop.Current.Lose(deathReason);
    }

    private System.Collections.IEnumerator Respawn()
    {
        ScreenFlash.Flash(new Color(0.5f, 0.05f, 0.05f, 0.6f), respawnDelay);
        yield return new WaitForSeconds(respawnDelay);
        motor.ResetToSpawn();
        Health.Restore();
        motor.ExternalControl = false;
        HudController.Toast(lives > 0 ? $"Kalan hak: {lives}" : "Yeniden doğdun", 1.5f);
        if (respawnProtection <= 0f || Health.Invincible) yield break; // already invincible (developer panel): leave it be
        Health.Invincible = true;
        yield return new WaitForSeconds(respawnProtection);
        Health.Invincible = false;
    }
}
