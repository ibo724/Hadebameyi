using UnityEngine;

/// <summary>
/// Minigun: the barrels spin up with a rising whine (the tell: get to cover), then a long stream of
/// bullets that sweeps toward the player only slowly (keep moving across its aim). Then the gun
/// overheats: it stands still venting, and the glowing cooler on its back takes several times the
/// damage. Flank it and shoot the back, or hide from the stream and punish the overheat.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Minigun")]
public sealed class AbilityMinigun : EnemyAbility
{
    [DisplayLabel("Dönme süresi")] [Min(0f), Tooltip("Ateşten önce namluların dönme uyarısı (sn).")] public float spinUp = 0.9f;
    [DisplayLabel("Tarama süresi")] [Min(0.1f)] public float streamSeconds = 2.6f;
    [DisplayLabel("Mermi aralığı")] [Min(0.02f)] public float roundInterval = 0.07f;
    [DisplayLabel("Sapma çarpanı")] [Min(0f)] public float spread = 1.3f;
    [DisplayLabel("Tarama dönüşü")] [Min(10f), Tooltip("Tararken oyuncuya dönme hızı (derece/sn): yana koşan oyuncu namlunun önünden kaçar.")] public float sweepSpeed = 70f;
    [DisplayLabel("Aşırı ısınma")] [Min(0f), Tooltip("Taramadan sonra yerinde kalıp soğuttuğu süre (sn).")] public float overheat = 2.2f;
    [DisplayLabel("Soğutucu")] [Tooltip("Sırttaki soğutucunun vuruş kutusu.")] public Hitbox cooler;
    [DisplayLabel("Soğutucu ışığı")] [Tooltip("Aşırı ısınınca yanan parça.")] public GameObject coolerGlow;
    [DisplayLabel("Isınınca soğutucu çarpanı")] [Min(1f)] public float overheatMultiplier = 4f;
    [DisplayLabel("Puan")] public float score = 70f;
    [DisplayLabel("Dönme sesi")] public SoundCue spinSound;
    [DisplayLabel("Isınma sesi")] public SoundCue ventSound;
    [DisplayLabel("Haykırış: tarama")] public string barkFire = "Yağdırıyorum!";
    [DisplayLabel("Haykırış: ısınma")] public string barkVent = "Namlu kızdı!";

    private enum Phase { Spin, Stream, Vent }
    private Phase phase;
    private float phaseStart, nextRound, nextFx, baseMultiplier = 1f;
    private Light barrelGlow;

    public override string Label => "Minigun";
    public override bool Unstoppable => Running && phase == Phase.Stream;
    public override bool BodyAiming => phase != Phase.Vent;
    public override float BodyCrouch => phase == Phase.Vent ? 0.3f : 0f;

    private void Reset() => cooldown = 2.5f;

    private void Awake()
    {
        if (cooler != null) baseMultiplier = cooler.multiplier;
        if (coolerGlow != null) coolerGlow.SetActive(false);
    }

    public override float Score(in TacticContext c)
    {
        if (!c.CanSee || c.MagazineEmpty || Brain.data == null || c.Distance > Brain.data.attackRange) return float.NegativeInfinity;
        return score;
    }

    protected override bool OnBegin()
    {
        if (Brain.CurrentTarget == null) return false;
        Enter(Phase.Spin);
        Brain.Stop();
        Brain.Shout(barkFire, true);
        AudioService.Play(spinSound, transform.position + Vector3.up * 1.3f);
        return true;
    }

    private void Enter(Phase next)
    {
        phase = next;
        phaseStart = Time.time;
    }

    protected override bool OnTick()
    {
        PlayerMotor player = Brain.CurrentTarget;
        float inPhase = Time.time - phaseStart;
        switch (phase)
        {
            case Phase.Spin:
                if (player != null) Brain.Face(player.transform.position, 200f);
                // The barrels heat up: a growing glow and sparks at the muzzle say "get to cover".
                Glow(Mathf.Lerp(0.5f, 6f, spinUp > 0f ? inPhase / spinUp : 1f));
                if (Time.time >= nextFx && Brain.muzzle != null)
                {
                    nextFx = Time.time + 0.2f;
                    Vfx.Play(VfxKind.Sparks, Brain.muzzle.position, Brain.muzzle.forward, 0.6f);
                }
                if (inPhase >= spinUp) Enter(Phase.Stream);
                return true;
            case Phase.Stream:
                Glow(Random.Range(3f, 6f));
                if (player != null) Brain.Face(Brain.SeesPlayer ? player.transform.position : Brain.LastSeenPosition, sweepSpeed);
                if (Time.time >= nextRound)
                {
                    nextRound = Time.time + roundInterval;
                    Brain.FireOnce(spread);
                }
                bool empty = Brain.data != null && Brain.data.magazine > 0 && Brain.Magazine <= 0;
                if (inPhase >= streamSeconds || empty)
                {
                    Enter(Phase.Vent);
                    Brain.Shout(barkVent, true);
                    AudioService.Play(ventSound, transform.position + Vector3.up * 1.3f);
                    SetVenting(true);
                    Glow(0f);
                }
                return true;
            default:
                if (Time.time >= nextFx && cooler != null)
                {
                    // Steam off the open cooler: the weak point to shoot.
                    nextFx = Time.time + 0.08f;
                    Vfx.Play(VfxKind.Steam, cooler.transform.position, Vector3.up - transform.forward * 0.6f);
                }
                return inPhase < overheat;
        }
    }

    /// <summary>The barrel light (made on first use at the muzzle); 0 turns it off.</summary>
    private void Glow(float intensity)
    {
        if (barrelGlow == null)
        {
            if (intensity <= 0f || Brain == null || Brain.muzzle == null) return;
            barrelGlow = new GameObject("Namlu_Isigi").AddComponent<Light>();
            barrelGlow.transform.SetParent(Brain.muzzle, false);
            barrelGlow.type = LightType.Point;
            barrelGlow.range = 3f;
            barrelGlow.color = new Color(1f, 0.55f, 0.2f);
            barrelGlow.shadows = LightShadows.None;
        }
        barrelGlow.intensity = intensity;
        barrelGlow.enabled = intensity > 0f;
    }

    private void SetVenting(bool on)
    {
        if (cooler != null) cooler.multiplier = on ? baseMultiplier * overheatMultiplier : baseMultiplier;
        if (coolerGlow != null) coolerGlow.SetActive(on);
    }

    protected override void OnEnd(bool interrupted)
    {
        SetVenting(false);
        Glow(0f);
    }
}
