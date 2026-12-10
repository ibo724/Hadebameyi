using UnityEngine;

/// <summary>
/// Shield charge: it plants its feet and raises the shield with a shout (the tell), then rams forward
/// behind the shield, turning slowly. If it reaches the player it slams them back hard. Either way the
/// charge ends with it off balance, the shield swung aside: step out of the line, then shoot it.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Kalkan Hücumu")]
public sealed class AbilityShieldCharge : EnemyAbility
{
    [DisplayLabel("En yakın")] [Min(0f)] public float minRange = 2.5f;
    [DisplayLabel("En uzak")] [Min(1f)] public float maxRange = 9f;
    [DisplayLabel("Hazırlanma")] [Min(0.1f), Tooltip("Ayak diretip kalkanı kaldırdığı uyarı süresi (sn).")] public float windup = 0.55f;
    [DisplayLabel("Hız")] [Min(1f)] public float speed = 9f;
    [DisplayLabel("En uzun süre")] [Min(0.1f)] public float maxTime = 1.4f;
    [DisplayLabel("Dönüş")] [Min(0f), Tooltip("Hücumda dönebildiği açı (derece/sn).")] public float turnRate = 70f;
    [DisplayLabel("Çarpma hasarı")] [Min(0f)] public float hitDamage = 22f;
    [DisplayLabel("Savurma")] [Min(0f), Tooltip("Oyuncuyu itme hızı (m/sn).")] public float knockback = 13f;
    [DisplayLabel("Toparlanma")] [Min(0f), Tooltip("Hücumdan sonra kalkanı yana açık sendelediği süre (sn): vurma anı.")] public float recovery = 1.6f;
    [DisplayLabel("Puan")] public float score = 76f;
    [DisplayLabel("Hücum sesi")] public SoundCue chargeSound;
    [DisplayLabel("Çarpma sesi")] public SoundCue hitSound;
    [DisplayLabel("Haykırış")] public string bark = "Kalkan önde, eziyorum!";

    private bool charging;
    private float chargeStart, nextFx;
    private Vector3 direction;

    public override string Label => "Kalkan hücumu";
    public override bool Unstoppable => Running && charging;
    public override float BodyCrouch => charging ? 0.2f : 0.35f;
    public override bool BodyAiming => false;

    private void Reset() => cooldown = 7f;

    public override float Score(in TacticContext c) =>
        c.CanSee && c.Distance >= minRange && c.Distance <= maxRange ? score : float.NegativeInfinity;

    protected override bool OnBegin()
    {
        if (Brain.CurrentTarget == null) return false;
        charging = false;
        Brain.ReleaseCover();
        Brain.Stop();
        Brain.FlashBody(0.5f);
        Brain.Shout(bark, true);
        AudioService.Play(chargeSound, transform.position + Vector3.up);
        return true;
    }

    protected override bool OnTick()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null) return false;
        Vector3 to = AbilityMotion.Flat(player.transform.position - transform.position);
        if (!charging)
        {
            Brain.Face(player.transform.position, 900f);
            if (Elapsed < windup) return true;
            charging = true;
            chargeStart = Time.time;
            direction = to.normalized;
            Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.15f, -direction, 2f);
        }
        if (Time.time >= nextFx)
        {
            nextFx = Time.time + 0.05f;
            Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.1f, Vector3.up, 1.5f);
        }
        direction = Vector3.RotateTowards(direction, to.normalized, turnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        Brain.Face(transform.position + direction, 1440f);
        bool moved = AbilityMotion.Step(Brain, direction, speed * Time.deltaTime);
        if (to.magnitude <= 1.4f && Vector3.Angle(direction, to) < 55f)
        {
            Slam(player, to.normalized);
            return Recover();
        }
        if (!moved || Time.time - chargeStart > maxTime) return Recover();
        return true;
    }

    private void Slam(PlayerMotor player, Vector3 dir)
    {
        AudioService.Play(hitSound, player.transform.position + Vector3.up);
        Vfx.Play(VfxKind.Sparks, transform.position + Vector3.up * 1.1f + dir * 0.7f, -dir);
        Damage.Apply(player.GetComponent<CharacterController>(), new DamageInfo(hitDamage * DifficultyProfile.Current.enemyDamage, DamageType.Melee,
            gameObject, player.EyePosition, dir, 8f));
        player.AddImpulse(dir * knockback + Vector3.up * 3f);
        CameraShake.Add(0.7f);
    }

    /// <summary>The charge is spent: off balance, shield swung aside, for <see cref="recovery"/> seconds.</summary>
    private bool Recover()
    {
        charging = false;
        if (Brain.Body != null) Brain.Body.Stagger(recovery);
        return false;
    }

    protected override void OnEnd(bool interrupted) => charging = false;
}
