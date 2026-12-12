using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Reflex time: X slows the world down for a few (real) seconds while the player keeps more of their
/// own speed. A meter drains while it runs, refills slowly by itself and quickly with kills.
/// The screen loses colour while it is on; the HUD shows the meter.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Refleks (Yavaş Çekim)")]
public sealed class PlayerReflex : MonoBehaviour
{
    [Range(0.1f, 0.9f), Tooltip("Refleks sırasında zamanın hızı (0.35 = %35).")] public float timeScale = 0.35f;
    [Min(0.5f), Tooltip("Dolu bir göstergenin süresi (gerçek saniye).")] public float duration = 5f;
    [Min(1f), Tooltip("Boş göstergenin kendiliğinden dolma süresi (sn).")] public float rechargeSeconds = 45f;
    [Range(0f, 1f), Tooltip("Her öldürmede dolan pay.")] public float killCharge = 0.12f;
    [Range(0f, 1f), Tooltip("Başlatmak için gereken en az dolu pay.")] public float minimumToStart = 0.2f;
    [Range(1f, 3f), Tooltip("Refleksteyken oyuncunun hız çarpanı (dünya yavaşken oyuncu biraz daha çabuk kalır).")] public float playerSpeed = 1.6f;
    [Tooltip("Başlarken ve biterken çalan ses.")] public SoundCue startSound, endSound;

    public static PlayerReflex Current { get; private set; }
    public event Action<bool> Toggled;

    /// <summary>0..1.</summary>
    public float Charge { get; private set; } = 1f;
    public bool Active { get; private set; }
    /// <summary>Extra multiplier on the meter's duration (run upgrades).</summary>
    public float DurationScale { get; set; } = 1f;

    private PlayerMotor motor;
    private PlayerWeapons weapons;
    private Health health;
    private Volume volume;
    private float blend, defaultFixedStep;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        weapons = GetComponent<PlayerWeapons>();
        health = GetComponent<Health>();
        defaultFixedStep = Time.fixedDeltaTime;
    }

    private void OnEnable()
    {
        Current = this;
        if (weapons != null) weapons.Killed += OnKilled;
        if (health != null) health.Died += OnDied;
    }

    private void OnDisable()
    {
        if (weapons != null) weapons.Killed -= OnKilled;
        if (health != null) health.Died -= OnDied;
        Stop(false);
        blend = 0f;
        if (volume != null) volume.weight = 0f;
        if (Current == this) Current = null;
    }

    private void OnDestroy()
    {
        if (volume != null)
        {
            if (volume.profile != null) Destroy(volume.profile);
            Destroy(volume.gameObject);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (GameTime.Paused) dt = 0f;
        bool alive = health == null || health.Alive;
        if (alive && GameInput.ReflexPressed)
        {
            if (Active) Stop(true);
            else if (Charge >= minimumToStart) Begin();
            else HudController.Toast("REFLEKS DOLMADI", 1.2f);
        }
        if (Active)
        {
            Charge -= dt / Mathf.Max(0.5f, duration * DurationScale);
            if (Charge <= 0f || !alive || (motor != null && motor.ExternalControl))
            {
                Charge = Mathf.Max(0f, Charge);
                Stop(true);
            }
        }
        else Charge = Mathf.Min(1f, Charge + dt / rechargeSeconds);

        blend = Mathf.MoveTowards(blend, Active ? 1f : 0f, dt * 6f);
        if (blend > 0f || volume != null) Volume.weight = blend;
        HudController.SetReflex(Charge, Active);
    }

    private void Begin()
    {
        Active = true;
        GameTime.SetFactor(this, timeScale);
        Time.fixedDeltaTime = defaultFixedStep * timeScale;
        if (motor != null) motor.SetSpeedMultiplier(this, playerSpeed);
        AudioService.Play2D(startSound);
        Toggled?.Invoke(true);
    }

    private void Stop(bool sound)
    {
        if (!Active) return;
        Active = false;
        GameTime.ClearFactor(this);
        Time.fixedDeltaTime = defaultFixedStep;
        if (motor != null) motor.ClearSpeedMultiplier(this);
        if (sound) AudioService.Play2D(endSound);
        Toggled?.Invoke(false);
    }

    /// <summary>Adds to the meter (kills, pickups, upgrades).</summary>
    public void AddCharge(float amount) => Charge = Mathf.Clamp01(Charge + amount);

    private void OnKilled(Health victim) => AddCharge(killCharge);

    private void OnDied(DamageInfo info) => Stop(false);

    /// <summary>A global post-process volume made on first use: washed-out colour, slight colour fringe, dark edges.</summary>
    private Volume Volume
    {
        get
        {
            if (volume != null) return volume;
            var go = new GameObject("Refleks_Efekti");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.weight = 0f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-55f);
            color.contrast.Override(18f);
            color.colorFilter.Override(new Color(0.85f, 0.93f, 1f));
            ChromaticAberration fringe = profile.Add<ChromaticAberration>(true);
            fringe.intensity.Override(0.45f);
            Vignette edges = profile.Add<Vignette>(true);
            edges.intensity.Override(0.38f);
            edges.smoothness.Override(0.5f);
            volume.profile = profile;
            return volume;
        }
    }
}
