using UnityEngine;

/// <summary>Player body sounds: footsteps, jump, landing, hurt.</summary>
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Sesleri")]
public sealed class PlayerAudio : MonoBehaviour
{
    public SoundCue footstep, jump, land, hurt;
    [Min(0f), Tooltip("Bu düşme hızının altındaki inişler sessiz (m/sn).")] public float landSoundSpeed = 4f;

    private PlayerMotor motor;
    private Health health;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        motor.Footstep += OnFootstep;
        motor.Jumped += OnJump;
        motor.Landed += OnLand;
        if (health != null) health.Damaged += OnHurt;
    }

    private void OnDisable()
    {
        motor.Footstep -= OnFootstep;
        motor.Jumped -= OnJump;
        motor.Landed -= OnLand;
        if (health != null) health.Damaged -= OnHurt;
    }

    private void OnFootstep() => AudioService.Play2D(footstep);
    private void OnJump() => AudioService.Play2D(jump);
    private void OnHurt(DamageInfo info) => AudioService.Play2D(hurt);

    private void OnLand(float speed)
    {
        if (speed < landSoundSpeed) return;
        AudioService.Play2D(land);
        Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.05f, Vector3.up);
    }
}
