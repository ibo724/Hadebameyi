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
            m.BurstDamage = e.damage * burst;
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
