using UnityEngine;

/// <summary>Player body sounds: footsteps, jump, landing, hurt. Steps and landings follow the ground surface (SurfaceAudio).</summary>
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Sesleri")]
public sealed class PlayerAudio : MonoBehaviour
{
    public SoundCue footstep, jump, land, hurt;
    [Tooltip("Kapalıyken yürürken adım sesi çalmaz (zıplama ve iniş sesleri kalır).")] public bool footsteps;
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

    private void OnFootstep()
    {
        if (footsteps) AudioService.Play2D(Either(SurfaceAudio.Footstep(motor.GroundCollider), footstep));
    }

    private void OnJump() => AudioService.Play2D(jump);
    private void OnHurt(DamageInfo info) => AudioService.Play2D(hurt);

    private static SoundCue Either(SoundCue surface, SoundCue fallback) => surface != null ? surface : fallback;

    private void OnLand(float speed)
    {
        if (speed < landSoundSpeed) return;
        AudioService.Play2D(Either(SurfaceAudio.Land(motor.GroundCollider), land));
        Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.05f, Vector3.up);
    }
}
