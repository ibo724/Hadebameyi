using UnityEngine;

/// <summary>
/// Pure gameplay math for weapons, enemies, encounters and player movement metrics.
/// Allows designers to balance DPS, TTK and jump/crouch clearances without guessing.
/// </summary>
public static class JamCombatMath
{
    public const float LandingDamageSpeed = 12f; // matches PlayerVitals fall threshold

    public struct WeaponMetrics
    {
        public float ShotDamage;
        public float BurstDps;
        public float MagDamage;
        public float EmptyMagSeconds;
        public float SustainedDps;
    }

    public struct EnemyMetrics
    {
        public float BurstDamage;
        public float EffectiveDps;
        public float PlayerSurvivalSeconds;
        public float ThreatScore;
    }

    public struct EncounterMetrics
    {
        public int WaveCount;
        public int TotalEnemies;
        public float TotalHp;
        public float TotalThreat;
    }

    public struct PlayerMetrics
    {
        public float JumpVelocity;
        public float JumpAirTimeSeconds;
        public float WalkJumpGapMeters;
        public float SprintJumpGapMeters;
        public float SafeFallHeightMeters;
        public bool ClearsLibraryBlock1m;
        public bool FitsLibraryTunnel110cm;
    }

    public static WeaponMetrics EvaluateWeapon(WeaponData w)
    {
        var m = new WeaponMetrics();
        if (w == null) return m;
        float shotDmg = Mathf.Max(0f, w.damage) * Mathf.Max(1, w.pellets);
        float rate = Mathf.Max(0.1f, w.shotsPerSecond);
        int mag = Mathf.Max(1, w.magazine);

        m.ShotDamage = shotDmg;
        m.BurstDps = shotDmg * rate;
        m.MagDamage = shotDmg * mag;
        m.EmptyMagSeconds = mag / rate;
        float cycle = w.infiniteAmmo ? m.EmptyMagSeconds : m.EmptyMagSeconds + Mathf.Max(0.1f, w.reloadSeconds);
        m.SustainedDps = cycle > 0f ? m.MagDamage / cycle : m.BurstDps;
        return m;
    }

    /// <summary>Seconds to kill a target of <paramref name="targetHp"/> HP (includes reload when magazine runs dry).</summary>
    public static float TimeToKill(WeaponData w, float targetHp, float damageMultiplier = 1f)
    {
        if (w == null || targetHp <= 0f) return 0f;
        float perShot = Mathf.Max(0f, w.damage) * Mathf.Max(1, w.pellets) * Mathf.Max(0.01f, damageMultiplier);
        if (perShot <= 0.001f) return float.PositiveInfinity;

        int shotsNeeded = Mathf.CeilToInt(targetHp / perShot);
        if (shotsNeeded <= 1) return 0f; // first shot connects immediately

        float interval = w.ShotInterval;
        if (w.infiniteAmmo || w.magazine <= 0)
            return (shotsNeeded - 1) * interval;

        int reloads = (shotsNeeded - 1) / w.magazine;
        return (shotsNeeded - 1) * interval + reloads * Mathf.Max(0.1f, w.reloadSeconds);
    }

    // ---- Savaş çekirdeği damage model: falloff, body zones, pellets, pump/bolt, shell-by-shell reload, armour, shields ----

    public enum HitZone
    {
        [InspectorName("Gövde")] Body,
        [InspectorName("Kafa")] Head,
        [InspectorName("Kol / bacak")] Limb
    }

    /// <summary>The puppet's own hitbox multipliers (JamKitEnemyAssets): head ×2, limbs ×0.75.</summary>
    public const float HeadMultiplier = 2f, LimbMultiplier = 0.75f;
    /// <summary>Radius of a body as a target around the aim point (m): what share of a shotgun's pellets lands on it.</summary>
    public const float TorsoRadius = 0.35f;

    /// <summary>What a shot has to get through in one zone of one enemy type.</summary>
    public struct TargetProfile
    {
        public float Health;
        public float Armour;
        public float PassThrough;
        /// <summary>A shield covers this zone from the front: nothing gets through.</summary>
        public bool Shielded;
    }

    /// <summary>Seconds between two shots, counting the pump or bolt.</summary>
    public static float ShotCycle(WeaponData w)
    {
        if (w == null) return 1f;
        if (w.melee) return Mathf.Max(0.1f, w.meleeCooldown);
        float cycle = w.ShotInterval;
        if (w.action != WeaponAction.None) cycle = Mathf.Max(cycle, 0.1f + w.actionSeconds);
        return cycle;
    }

    /// <summary>A reload from empty: whole magazine, or shell by shell.</summary>
    public static float ReloadTime(WeaponData w)
    {
        if (w == null || w.melee || w.infiniteAmmo) return 0f;
        float t = w.reloadSeconds + w.emptyReloadExtra;
        if (w.reloadStyle == ReloadStyle.OneByOne) t += Mathf.Max(1, w.magazine) * w.reloadRoundSeconds;
        return t;
    }

    /// <summary>Share of a multi-pellet shot that lands on a torso at this distance (1 for single bullets).</summary>
    public static float PelletHitShare(WeaponData w, float distance, bool aimed = true)
    {
        if (w == null || w.pellets <= 1 || w.melee || w.projectile) return 1f;
        float spread = aimed ? w.aimSpread : w.hipSpread;
        float cone = Mathf.Max(0.001f, distance) * Mathf.Tan(spread * Mathf.Deg2Rad);
        if (cone <= TorsoRadius) return 1f;
        float share = TorsoRadius / cone;
        return share * share;
    }

    /// <summary>Damage of one trigger pull at a distance into a zone, before armour.</summary>
    public static float ShotDamage(WeaponData w, float distance, HitZone zone, bool aimed = true)
    {
        if (w == null) return 0f;
        if (w.melee) return w.meleeDamage * Zone(zone, 1f);
        if (w.projectile) return w.damage; // explosions hit the whole body once, no headshot
        float perPellet = w.damage * w.FalloffAt(distance) * Zone(zone, w.headshotMultiplier);
        return perPellet * Mathf.Max(1, w.pellets) * PelletHitShare(w, distance, aimed);
    }

    private static float Zone(HitZone zone, float headBonus) =>
        zone == HitZone.Head ? HeadMultiplier * headBonus : zone == HitZone.Limb ? LimbMultiplier : 1f;

    /// <summary>Trigger pulls to kill, wearing armour down first. -1 when it cannot be done (shield, no damage).</summary>
    public static int ShotsToKill(WeaponData w, TargetProfile target, float distance, HitZone zone, bool aimed = true)
    {
        if (target.Shielded && !(w != null && w.projectile)) return -1;
        float d = ShotDamage(w, distance, zone, aimed);
        if (d <= 0.001f || target.Health <= 0f) return -1;
        float hp = target.Health, armour = w.projectile ? 0f : target.Armour;
        for (int shots = 1; shots <= 999; shots++)
        {
            if (armour > 0f)
            {
                hp -= d * target.PassThrough;
                armour -= d;
            }
            else hp -= d;
            if (hp <= 0.001f) return shots;
        }
        return -1;
    }

    /// <summary>Seconds from the first shot to the killing one, reloads included. Negative when impossible.</summary>
    public static float TimeToKill(WeaponData w, int shots)
    {
        if (w == null || shots < 0) return -1f;
        if (shots <= 1) return 0f;
        float t = (shots - 1) * ShotCycle(w);
        if (!w.melee && !w.infiniteAmmo && w.magazine > 0) t += (shots - 1) / w.magazine * ReloadTime(w);
        return t;
    }

    /// <summary>Health, armour and shield of one enemy prefab in one zone (seen from the front).</summary>
    public static TargetProfile Target(EnemyBrain prefab, HitZone zone)
    {
        var t = new TargetProfile { Health = prefab != null && prefab.data != null ? prefab.data.maxHealth : 100f, PassThrough = 1f };
        if (prefab == null) return t;
        BodyPart part = zone == HitZone.Head ? BodyPart.Head : zone == HitZone.Body ? BodyPart.Torso : BodyPart.Leg;
        foreach (Hitbox h in prefab.GetComponentsInChildren<Hitbox>(true))
        {
            if (h.shield && zone != HitZone.Limb) t.Shielded = true;
            if (h.armor > 0f && h.part == part)
            {
                t.Armour += h.armor;
                t.PassThrough = h.armorPassThrough;
            }
        }
        return t;
    }

    /// <summary>"0,85 sn · 4 atış", "tek atış", "kalkan" for tables.</summary>
    public static string KillLabel(WeaponData w, TargetProfile target, float distance, HitZone zone, bool aimed = true)
    {
        int shots = ShotsToKill(w, target, distance, zone, aimed);
        if (shots < 0) return target.Shielded ? "kalkan" : "—";
        if (shots == 1) return "tek atış";
        return $"{TimeToKill(w, shots):0.00} sn · {shots}";
    }

    public static EnemyMetrics EvaluateEnemy(EnemyData e, float playerMaxHp = 100f)
    {
        var m = new EnemyMetrics();
        if (e == null) return m;
        if (e.attack == EnemyAttack.Explode)
        {
            m.BurstDamage = e.damage;
            m.EffectiveDps = e.damage * 0.5f;
            m.PlayerSurvivalSeconds = e.damage >= playerMaxHp ? 0.5f : playerMaxHp / Mathf.Max(1f, m.EffectiveDps);
        }
        else if (e.attack == EnemyAttack.Melee)
        {
            m.BurstDamage = e.damage;
            m.EffectiveDps = e.damage / Mathf.Max(0.1f, e.attackInterval);
            m.PlayerSurvivalSeconds = m.EffectiveDps > 0f ? playerMaxHp / m.EffectiveDps : float.PositiveInfinity;
        }
        else
        {
            int burst = Mathf.Max(1, e.burst);
            m.BurstDamage = e.damage * Mathf.Max(1, e.pellets) * burst;
            float cycle = Mathf.Max(0.1f, e.attackInterval) + (burst - 1) * Mathf.Max(0.02f, e.burstInterval);
            m.EffectiveDps = m.BurstDamage / cycle;
            m.PlayerSurvivalSeconds = m.EffectiveDps > 0f ? playerMaxHp / m.EffectiveDps : float.PositiveInfinity;
        }

        // Composite threat index combining durability, lethality and tactical mobility.
        float mobility = e.stationary ? 0.85f : 1f + (e.useCover ? 0.2f : 0f) + (e.canFlank ? 0.15f : 0f);
        m.ThreatScore = (e.maxHealth * 0.4f + m.EffectiveDps * 2.5f) * mobility;
        return m;
    }

    public static EncounterMetrics EvaluateEncounter(Encounter enc)
    {
        var m = new EncounterMetrics();
        if (enc == null || enc.waves == null) return m;
        m.WaveCount = enc.waves.Length;
        foreach (Encounter.Wave wave in enc.waves)
        {
            if (wave == null || wave.count <= 0) continue;
            m.TotalEnemies += wave.count;
            EnemyData data = wave.prefab != null ? wave.prefab.data : null;
            if (data != null)
            {
                m.TotalHp += data.maxHealth * wave.count;
                m.TotalThreat += EvaluateEnemy(data).ThreatScore * wave.count;
            }
        }
        return m;
    }

    public static PlayerMetrics EvaluatePlayer(PlayerData p)
    {
        var m = new PlayerMetrics();
        if (p == null) return m;
        float g = Mathf.Abs(p.gravity);
        if (g < 0.1f) g = 22f;

        m.JumpVelocity = Mathf.Sqrt(2f * g * Mathf.Max(0f, p.jumpHeight));
        m.JumpAirTimeSeconds = 2f * m.JumpVelocity / g;
        // Include coyote time bonus as practical horizontal reach.
        float reachTime = m.JumpAirTimeSeconds + Mathf.Max(0f, p.coyoteTime * 0.5f);
        m.WalkJumpGapMeters = p.walkSpeed * reachTime;
        m.SprintJumpGapMeters = p.sprintSpeed * reachTime;
        m.SafeFallHeightMeters = (LandingDamageSpeed * LandingDamageSpeed) / (2f * g);
        m.ClearsLibraryBlock1m = p.jumpHeight >= 1.02f;
        m.FitsLibraryTunnel110cm = p.crouchHeight <= 1.08f;
        return m;
    }
}
