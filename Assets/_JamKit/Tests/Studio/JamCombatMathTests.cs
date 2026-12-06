using NUnit.Framework;
using UnityEngine;

public sealed class JamCombatMathTests
{
    [Test]
    public void WeaponMetrics_AndTtk_IncludesReloadWhenMagRunsDry()
    {
        var w = ScriptableObject.CreateInstance<WeaponData>();
        try
        {
            w.damage = 25f;
            w.pellets = 1;
            w.shotsPerSecond = 5f; // 0.2s per shot
            w.magazine = 4;        // 100 dmg per mag
            w.reloadSeconds = 2f;
            w.infiniteAmmo = false;

            JamCombatMath.WeaponMetrics m = JamCombatMath.EvaluateWeapon(w);
            Assert.AreEqual(25f, m.ShotDamage, 0.001f);
            Assert.AreEqual(125f, m.BurstDps, 0.001f);
            Assert.AreEqual(100f, m.MagDamage, 0.001f);
            Assert.AreEqual(100f / 2.8f, m.SustainedDps, 0.01f);

            // 100 HP = 4 shots -> 3 intervals = 0.6s (no reload needed)
            Assert.AreEqual(0.6f, JamCombatMath.TimeToKill(w, 100f, 1f), 0.001f);
            // 100 HP with 2x headshots = 2 shots -> 1 interval = 0.2s
            Assert.AreEqual(0.2f, JamCombatMath.TimeToKill(w, 100f, 2f), 0.001f);
            // 125 HP = 5 shots -> 4 intervals (0.8s) + 1 reload (2.0s) = 2.8s
            Assert.AreEqual(2.8f, JamCombatMath.TimeToKill(w, 125f, 1f), 0.001f);
            // One-shot kill -> 0s
            Assert.AreEqual(0f, JamCombatMath.TimeToKill(w, 20f, 1f), 0.001f);
        }
        finally
        {
            Object.DestroyImmediate(w);
        }
    }

    [Test]
    public void EnemyMetrics_ComputesDpsAndSurvivalTime()
    {
        var e = ScriptableObject.CreateInstance<EnemyData>();
        try
        {
            e.maxHealth = 100f;
            e.attack = EnemyAttack.Hitscan;
            e.damage = 10f;
            e.burst = 2;
            e.burstInterval = 0.2f;
            e.attackInterval = 1.8f; // total cycle 2.0s -> 20 dmg / 2.0s = 10 DPS

            JamCombatMath.EnemyMetrics m = JamCombatMath.EvaluateEnemy(e, 100f);
            Assert.AreEqual(20f, m.BurstDamage, 0.001f);
            Assert.AreEqual(10f, m.EffectiveDps, 0.001f);
            Assert.AreEqual(10f, m.PlayerSurvivalSeconds, 0.001f);
            Assert.Greater(m.ThreatScore, 0f);
        }
        finally
        {
            Object.DestroyImmediate(e);
        }
    }

    [Test]
    public void PlayerMetrics_ChecksJumpClearanceAndTunnelFit()
    {
        var p = ScriptableObject.CreateInstance<PlayerData>();
        try
        {
            p.jumpHeight = 1.1f;
            p.crouchHeight = 1.0f;
            p.gravity = -22f;
            p.walkSpeed = 3.5f;
            p.sprintSpeed = 6f;

            JamCombatMath.PlayerMetrics m = JamCombatMath.EvaluatePlayer(p);
            Assert.IsTrue(m.ClearsLibraryBlock1m);
            Assert.IsTrue(m.FitsLibraryTunnel110cm);
            Assert.Greater(m.SprintJumpGapMeters, m.WalkJumpGapMeters);
            Assert.AreEqual(144f / 44f, m.SafeFallHeightMeters, 0.05f);

            p.jumpHeight = 0.7f;
            p.crouchHeight = 1.3f;
            JamCombatMath.PlayerMetrics bad = JamCombatMath.EvaluatePlayer(p);
            Assert.IsFalse(bad.ClearsLibraryBlock1m);
            Assert.IsFalse(bad.FitsLibraryTunnel110cm);
        }
        finally
        {
            Object.DestroyImmediate(p);
        }
    }

    [Test]
    public void DataResetUtil_RevertsModifiedWeaponDataToFreshDefaults()
    {
        var w = ScriptableObject.CreateInstance<WeaponData>();
        try
        {
            float origDamage = w.damage;
            w.damage = 999f;
            w.magazine = 777;
            JamDataResetUtil.ResetToFreshDefaults(w);
            Assert.AreEqual(origDamage, w.damage, 0.001f);
            Assert.AreEqual(30, w.magazine);
        }
        finally
        {
            Object.DestroyImmediate(w);
        }
    }
}
