using UnityEngine;

/// <summary>
/// A special ability on an enemy (dash, cloak, leap, shield charge, grenade barrage...). Add the
/// component next to EnemyBrain; the brain finds it. Whenever the brain thinks in a fight it asks
/// every ready ability for a score in the same points as the tactics (look-and-shoot ≈ 50, cover
/// ≈ 45–80, dodging a grenade 95) and runs the winner instead of a tactic until it finishes. An
/// ability can also start itself at once when something happens (TryActivate), e.g. a dodge the
/// moment the player aims at the enemy. Its numbers live on the component, with Turkish labels.
/// </summary>
public abstract class EnemyAbility : MonoBehaviour
{
    [DisplayLabel("Bekleme (sn)")] [Min(0f), Tooltip("İki kullanım arasındaki en kısa süre (sn). Zorluk seviyesi bunu ölçekler.")]
    public float cooldown = 6f;

    public EnemyBrain Brain { get; private set; }
    public bool Running { get; private set; }
    /// <summary>When it may be used again (Time.time).</summary>
    public float ReadyAt { get; set; }
    public bool Ready => isActiveAndEnabled && !Running && Time.time >= ReadyAt;
    /// <summary>Time.time when it last started.</summary>
    public float StartedAt { get; private set; } = float.NegativeInfinity;

    /// <summary>Short Turkish name shown in debug windows ("Atılma").</summary>
    public abstract string Label { get; }
    /// <summary>The brain keeps shooting while it runs (a sidestep), or not (a leap).</summary>
    public virtual bool AllowsShooting => false;
    /// <summary>A stagger does not cut it short (a heavy's charge).</summary>
    public virtual bool Unstoppable => false;
    /// <summary>Runs on its own beside the brain (auras, cloaks): never bid in Think, never Begin/Tick.</summary>
    public virtual bool Passive => false;
    /// <summary>While it runs: how far the body crouches (0..1), or -1 to leave it to the brain.</summary>
    public virtual float BodyCrouch => -1f;
    /// <summary>While it runs: the gun stays raised toward the player.</summary>
    public virtual bool BodyAiming => AllowsShooting;

    /// <summary>
    /// How much the ability is worth now, in tactic points; float.NegativeInfinity = not now.
    /// c is what the brain knows this think (sight, distance, cover, health, role...).
    /// </summary>
    public virtual float Score(in TacticContext c) => float.NegativeInfinity;

    /// <summary>Starts it. Return false if it cannot run now (no path, no room); nothing changes then.</summary>
    protected virtual bool OnBegin() => true;
    /// <summary>Every frame while it runs. Return false when it is done.</summary>
    protected virtual bool OnTick() => false;
    /// <summary>It ended: done, or cut short (stagger, death, the fight ended, another ability took over).</summary>
    protected virtual void OnEnd(bool interrupted) { }

    /// <summary>Asks the brain to start this right now (reactions). False if the brain is busy or it is not ready.</summary>
    protected bool TryActivate() => Brain != null && Brain.TryStartAbility(this);

    /// <summary>Seconds since it started (0 when it is not running).</summary>
    protected float Elapsed => Running ? Time.time - StartedAt : 0f;

    /// <summary>The difficulty's cooldown scale: Zor uses abilities more often.</summary>
    protected static float CooldownScale => Mathf.Clamp(DifficultyProfile.Current.grenadeCooldown, 0.3f, 3f);

    internal void Bind(EnemyBrain brain) => Brain = brain;

    internal bool Begin()
    {
        if (!OnBegin()) return false;
        Running = true;
        StartedAt = Time.time;
        return true;
    }

    internal bool Tick() => Running && OnTick();

    internal void End(bool interrupted)
    {
        if (!Running) return;
        Running = false;
        ReadyAt = Time.time + cooldown * CooldownScale;
        OnEnd(interrupted);
    }

    protected virtual void OnDisable()
    {
        if (Running && Brain != null) Brain.EndAbility(this, true);
    }
}
