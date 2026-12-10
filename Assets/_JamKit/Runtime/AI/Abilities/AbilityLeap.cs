using UnityEngine;

public enum LeapMode
{
    [InspectorName("Yandan (kuşat)")] Flank,
    [InspectorName("Geri (kaç)")] Away
}

/// <summary>
/// Superhuman leap: after a short crouch and a whoosh (the tell) it jumps in a high arc to a new spot —
/// beside or behind the player (Flank), or well away from a player who got too close (Away, the
/// sniper's escape). In the air it cannot steer or shoot, so that is the moment to hit it; a hit in
/// the air makes it land badly and stagger.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Sıçrama")]
public sealed class AbilityLeap : EnemyAbility
{
    [DisplayLabel("Yön")] public LeapMode mode = LeapMode.Flank;
    [DisplayLabel("Oyuncu en yakın")] [Min(0f), Tooltip("Oyuncu en az bu uzaklıktaysa sıçrar (m).")] public float minRange = 6f;
    [DisplayLabel("Oyuncu en uzak")] [Min(1f), Tooltip("Oyuncu en çok bu uzaklıktaysa sıçrar (m).")] public float maxRange = 26f;
    [DisplayLabel("Sıçrama uzunluğu")] [Tooltip("En kısa ve en uzun sıçrama (m).")] public Vector2 leapLength = new Vector2(6f, 13f);
    [DisplayLabel("Oyuncuya uzaklık (kuşatma)")] [Tooltip("Yandan sıçrarken oyuncudan kalacağı uzaklık (m).")] public Vector2 landRange = new Vector2(6f, 10f);
    [DisplayLabel("Yükseklik")] [Min(0.5f)] public float height = 3f;
    [DisplayLabel("Uçuş süresi")] [Min(0.2f)] public float flightTime = 0.75f;
    [DisplayLabel("Hazırlanma")] [Min(0f), Tooltip("Çömelme uyarısı (sn).")] public float windup = 0.3f;
    [DisplayLabel("Havada vurulunca sendeleme")] [Min(0f)] public float landingStagger = 1.1f;
    [DisplayLabel("Puan")] public float score = 66f;
    [DisplayLabel("Sıçrama sesi")] public SoundCue leapSound;
    [DisplayLabel("Haykırış")] public string bark = "Yukarıdan!";

    private Vector3 from, to;
    private bool flying, hitInAir;
    private float flightStart, nextJet;
    private Transform[] jets;
    private Light flame;

    public override string Label => "Sıçrama";
    public override bool Unstoppable => Running && flying;
    public override float BodyCrouch => flying ? 0.35f : 0.75f;
    public override bool BodyAiming => false;

    private void Reset() => cooldown = 5f;

    public override float Score(in TacticContext c)
    {
        if (mode == LeapMode.Away) return c.CanSee && c.Distance <= maxRange ? score : float.NegativeInfinity;
        bool knows = c.CanSee || c.SecondsSinceSeen < 3f;
        return knows && c.Distance >= minRange && c.Distance <= maxRange ? score : float.NegativeInfinity;
    }

    protected override bool OnBegin()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null || Brain.Agent == null || !FindLanding(player, out to)) return false;
        from = transform.position;
        flying = false;
        hitInAir = false;
        Brain.ReleaseCover();
        Brain.Stop();
        Brain.Shout(bark, true);
        Brain.FlashBody(0.4f);
        AudioService.Play(leapSound, transform.position + Vector3.up);
        Brain.Health.Damaged += OnHit;
        return true;
    }

    /// <summary>Where the flame comes out: the jump pack's nozzles (box "Nozul_*" or AssetPack "Alev"), else the feet.</summary>
    private Transform[] Jets()
    {
        if (jets != null) return jets;
        var found = new System.Collections.Generic.List<Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Nozul_") || t.name == "Alev") found.Add(t);
        jets = found.ToArray();
        return jets;
    }

    /// <summary>The flame trail and its flickering light: they show where it is flying (the moment to shoot it), dark rooms too.</summary>
    private void Jet()
    {
        if (Time.time < nextJet) return;
        nextJet = Time.time + 0.025f;
        Transform[] nozzles = Jets();
        if (flame == null)
        {
            flame = new GameObject("Itici_Isigi").AddComponent<Light>();
            flame.transform.SetParent(nozzles.Length > 0 && nozzles[0] != null ? nozzles[0] : transform, false);
            if (nozzles.Length == 0) flame.transform.localPosition = Vector3.up * 0.3f;
            flame.type = LightType.Point;
            flame.range = 4f;
            flame.color = new Color(1f, 0.6f, 0.25f);
            flame.shadows = LightShadows.None;
        }
        flame.enabled = true;
        flame.intensity = Random.Range(2.5f, 4.5f);
        if (nozzles.Length == 0)
        {
            Vfx.Play(VfxKind.Thrust, transform.position + Vector3.up * 0.2f, Vector3.down);
            return;
        }
        foreach (Transform n in nozzles)
            if (n != null) Vfx.Play(VfxKind.Thrust, n.position, Vector3.down);
    }

    /// <summary>A landing spot on the NavMesh, with a clear arc; Flank prefers spots that see the player.</summary>
    private bool FindLanding(PlayerMotor player, out Vector3 landing)
    {
        Vector3 playerFeet = player.transform.position;
        Vector3 fromPlayer = AbilityMotion.Flat(transform.position - playerFeet);
        if (fromPlayer.sqrMagnitude < 0.01f) fromPlayer = -transform.forward;
        Vector3 fallback = Vector3.zero;
        bool haveFallback = false;
        for (int i = 0; i < 10; i++)
        {
            Vector3 candidate;
            if (mode == LeapMode.Flank)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * Random.Range(60f, 120f);
                candidate = playerFeet + Quaternion.Euler(0f, side, 0f) * fromPlayer.normalized * Random.Range(landRange.x, landRange.y);
            }
            else
            {
                Vector3 away = Quaternion.Euler(0f, Random.Range(-45f, 45f), 0f) * fromPlayer.normalized;
                candidate = transform.position + away * Random.Range(leapLength.x, leapLength.y);
            }
            Vector3 jump = AbilityMotion.Flat(candidate - transform.position);
            if (jump.magnitude > leapLength.y) candidate = transform.position + jump.normalized * leapLength.y;
            if (!AbilityMotion.OnNavMesh(candidate, 2f, out Vector3 ground)) continue;
            if (AbilityMotion.Flat(ground - transform.position).magnitude < leapLength.x * 0.6f) continue;
            if (!AbilityMotion.ArcClear(transform.position, ground, height)) continue;
            if (mode == LeapMode.Away || AbilityMotion.SeesPlayer(ground + Vector3.up * 1.6f, player))
            {
                landing = ground;
                return true;
            }
            if (!haveFallback)
            {
                fallback = ground;
                haveFallback = true;
            }
        }
        landing = fallback;
        return haveFallback;
    }

    private void OnHit(DamageInfo info)
    {
        if (flying) hitInAir = true;
    }

    protected override bool OnTick()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (!flying)
        {
            if (player != null) Brain.Face(mode == LeapMode.Away ? player.transform.position : to, 900f);
            if (Elapsed < windup) return true;
            flying = true;
            flightStart = Time.time;
            AbilityMotion.BeginFlight(Brain);
            Vfx.Play(VfxKind.Dust, from + Vector3.up * 0.1f, Vector3.up, 2.5f);
        }
        float t = (Time.time - flightStart) / flightTime;
        transform.position = AbilityMotion.Arc(from, to, height, t);
        if (player != null) Brain.Face(player.transform.position, 720f);
        if (t < 1f)
        {
            Jet();
            return true;
        }
        AbilityMotion.EndFlight(Brain, to);
        Vfx.Play(VfxKind.Dust, to + Vector3.up * 0.1f, Vector3.up, 2.5f);
        if (flame != null) flame.enabled = false;
        flying = false;
        if (hitInAir && Brain.Body != null) Brain.Body.Stagger(landingStagger);
        else Brain.DelayAttack(0.15f);
        return false;
    }

    protected override void OnEnd(bool interrupted)
    {
        if (flame != null) flame.enabled = false;
        if (Brain == null) return;
        if (flying)
        {
            flying = false;
            // Cut short in the air (death, fight over): finish on the ground, never stuck in the sky.
            if (Brain.State != EnemyState.Dead) AbilityMotion.EndFlight(Brain, to);
        }
        if (Brain.Health != null) Brain.Health.Damaged -= OnHit;
    }
}
