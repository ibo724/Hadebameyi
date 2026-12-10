using UnityEngine;

/// <summary>
/// Blitz dash: it crouches with a flash and a charge-up sound (the tell), then bursts straight at the
/// player at superhuman speed and fires its shotgun point-blank. Any hit during the crouch knocks it
/// off balance and cancels the dash; once moving it cannot turn much, so a sidestep makes it miss.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Atılma")]
public sealed class AbilityDash : EnemyAbility
{
    [DisplayLabel("En yakın")] [Min(0f), Tooltip("Oyuncu en az bu uzaklıktaysa atılır (m).")] public float minRange = 4.5f;
    [DisplayLabel("En uzak")] [Min(1f), Tooltip("Oyuncu en çok bu uzaklıktaysa atılır (m).")] public float maxRange = 13f;
    [DisplayLabel("Hazırlanma")] [Min(0.1f), Tooltip("Çömelip parladığı uyarı süresi (sn): bu arada vurulursa atılamaz.")] public float windup = 0.45f;
    [DisplayLabel("Hız")] [Min(1f), Tooltip("Atılma hızı (m/sn).")] public float speed = 17f;
    [DisplayLabel("En uzun süre")] [Min(0.1f)] public float maxTime = 0.6f;
    [DisplayLabel("Durma mesafesi")] [Min(0.5f), Tooltip("Oyuncuya bu kadar yaklaşınca durup ateş eder (m).")] public float stopDistance = 2.2f;
    [DisplayLabel("Dönüş")] [Min(0f), Tooltip("Atılırken oyuncuya dönebildiği açı (derece/sn): küçük = yana adım atan kurtulur.")] public float homing = 50f;
    [DisplayLabel("Sendeleme")] [Min(0f), Tooltip("Hazırlanırken vurulunca sendeleme süresi (sn).")] public float interruptStagger = 0.9f;
    [DisplayLabel("Puan")] [Tooltip("Taktiklere karşı değeri (siper ≈ 45–80).")] public float score = 78f;
    [DisplayLabel("Hazırlanma sesi")] public SoundCue windupSound;
    [DisplayLabel("Haykırış")] public string bark = "Geliyorum!";

    private enum Phase { Windup, Dash }
    private Phase phase;
    private Vector3 direction;
    private float dashStart, nextFx;
    private bool hitDuringWindup;

    public override string Label => "Atılma";
    public override bool Unstoppable => Running && phase == Phase.Dash;
    public override float BodyCrouch => phase == Phase.Windup ? 0.55f : 0.25f;
    public override bool BodyAiming => true;

    private void Reset() => cooldown = 5f;

    public override float Score(in TacticContext c)
    {
        if (!c.CanSee || c.Distance < minRange || c.Distance > maxRange || c.MagazineEmpty) return float.NegativeInfinity;
        return score + (c.PlayerVulnerable ? 15f : 0f);
    }

    protected override bool OnBegin()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null) return false;
        Vector3 to = AbilityMotion.Flat(player.transform.position - transform.position);
        if (AbilityMotion.ClearRun(transform.position, to, to.magnitude) < Mathf.Min(to.magnitude - stopDistance, minRange)) return false;
        phase = Phase.Windup;
        hitDuringWindup = false;
        nextFx = Time.time + 0.15f;
        Brain.ReleaseCover();
        Brain.Stop();
        Brain.FlashBody(0.7f);
        AudioService.Play(windupSound, transform.position + Vector3.up);
        Brain.Shout(bark, true);
        Brain.Health.Damaged += OnHit;
        return true;
    }

    private void OnHit(DamageInfo info)
    {
        if (phase == Phase.Windup) hitDuringWindup = true;
    }

    protected override bool OnTick()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null) return false;
        Vector3 to = AbilityMotion.Flat(player.transform.position - transform.position);
        if (phase == Phase.Windup)
        {
            if (hitDuringWindup)
            {
                if (Brain.Body != null) Brain.Body.Stagger(interruptStagger);
                return false;
            }
            Brain.Face(player.transform.position, 900f);
            if (Time.time >= nextFx)
            {
                // The tell keeps pulsing through the whole crouch, not one flash at the start.
                nextFx = Time.time + 0.15f;
                Brain.FlashBody(0.6f);
            }
            if (Elapsed < windup) return true;
            phase = Phase.Dash;
            dashStart = Time.time;
            direction = to.normalized;
            Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.15f, -direction, 2.2f);
            return true;
        }
        if (Time.time >= nextFx)
        {
            nextFx = Time.time + 0.04f;
            Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.1f, Vector3.up, 1.5f);
        }
        // Dash: barely turns, so a sidestep at the last moment makes it overshoot.
        direction = Vector3.RotateTowards(direction, to.normalized, homing * Mathf.Deg2Rad * Time.deltaTime, 0f);
        Brain.Face(transform.position + direction, 1440f);
        bool moved = AbilityMotion.Step(Brain, direction, speed * Time.deltaTime);
        if (to.magnitude > stopDistance && moved && Time.time - dashStart < maxTime) return true;
        Brain.Face(player.transform.position, 99999f);
        Brain.FireOnce(0.8f);
        return false;
    }

    protected override void OnEnd(bool interrupted)
    {
        if (Brain != null && Brain.Health != null) Brain.Health.Damaged -= OnHit;
    }
}
