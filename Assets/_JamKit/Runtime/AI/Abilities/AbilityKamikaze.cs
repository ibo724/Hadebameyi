using UnityEngine;

/// <summary>
/// Last leap: close to the player it starts beeping and flashing red (the tell), hops at where the
/// player is going and blows up a moment later. Shoot it early — its blast also takes out the
/// squadmates around it — or back off out of the hop.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Son Sıçrayış")]
public sealed class AbilityKamikaze : EnemyAbility
{
    [DisplayLabel("Tetik mesafesi")] [Min(1f), Tooltip("Oyuncu bu kadar yakındaysa sıçrayıp patlar (m).")] public float triggerRange = 6.5f;
    [DisplayLabel("En uzun sıçrama")] [Min(0f)] public float leapMax = 5f;
    [DisplayLabel("Yükseklik")] [Min(0.2f)] public float height = 1.4f;
    [DisplayLabel("Uçuş süresi")] [Min(0.1f)] public float flightTime = 0.45f;
    [DisplayLabel("Fitil")] [Min(0.2f), Tooltip("Bip sesinden patlamaya kadar (sn).")] public float fuse = 0.8f;
    [DisplayLabel("Bip sesi")] public SoundCue beepSound;
    [DisplayLabel("Yanıp sönen ışık")] [Tooltip("Yelekteki ışık: boşta yavaş, fitil yanınca giderek hızlı yanıp söner.")] public GameObject blinker;
    [DisplayLabel("Haykırış")] public string bark = "Benimle geliyorsun!";

    private Vector3 from, to;
    private bool flying;
    private float nextBeep;

    public override string Label => "Son sıçrayış";
    public override bool Unstoppable => Running;
    public override float BodyCrouch => flying ? 0.3f : 0.6f;
    public override bool BodyAiming => false;

    private void Reset() => cooldown = 99f;

    private void Update()
    {
        if (blinker == null) return;
        if (Brain == null || Brain.State == EnemyState.Dead)
        {
            if (blinker.activeSelf) blinker.SetActive(false);
            return;
        }
        // Idle: a slow blink that marks it as a walking bomb from afar. Lit fuse: faster and faster.
        float period = Running ? Mathf.Lerp(0.24f, 0.07f, Mathf.Clamp01(Elapsed / fuse)) : 1.1f;
        bool on = Mathf.Repeat(Time.time, period) < period * (Running ? 0.5f : 0.15f);
        if (blinker.activeSelf != on) blinker.SetActive(on);
    }

    public override float Score(in TacticContext c) => c.CanSee && c.Distance <= triggerRange ? 100f : float.NegativeInfinity;

    protected override bool OnBegin()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null) return false;
        Brain.Stop();
        Brain.Shout(bark, true);
        from = transform.position;
        flying = false;
        Vector3 goal = TargetTracker.Count > 1 ? TargetTracker.Predict(Time.time, flightTime + 0.15f) : player.transform.position;
        Vector3 hop = Vector3.ClampMagnitude(AbilityMotion.Flat(goal - from), leapMax);
        if (AbilityMotion.OnNavMesh(from + hop, 1.5f, out Vector3 ground) && AbilityMotion.ArcClear(from, ground, height))
        {
            to = ground;
            flying = true;
            AbilityMotion.BeginFlight(Brain);
            Vfx.Play(VfxKind.Dust, from + Vector3.up * 0.1f, Vector3.up, 1.8f);
        }
        nextBeep = 0f;
        return true;
    }

    protected override bool OnTick()
    {
        if (Time.time >= nextBeep)
        {
            nextBeep = Time.time + Mathf.Lerp(0.2f, 0.07f, Mathf.Clamp01(Elapsed / fuse));
            AudioService.Play(beepSound, transform.position + Vector3.up);
            Brain.FlashBody(1f);
        }
        if (flying)
        {
            float t = Elapsed / flightTime;
            transform.position = AbilityMotion.Arc(from, to, height, t);
            if (t >= 1f)
            {
                flying = false;
                AbilityMotion.EndFlight(Brain, to);
            }
        }
        if (Elapsed < fuse) return true;
        Brain.Health.Kill(gameObject); // the death of an exploder is its blast
        return false;
    }

    protected override void OnEnd(bool interrupted)
    {
        if (flying && Brain != null && Brain.State != EnemyState.Dead) AbilityMotion.EndFlight(Brain, to);
        flying = false;
    }
}
