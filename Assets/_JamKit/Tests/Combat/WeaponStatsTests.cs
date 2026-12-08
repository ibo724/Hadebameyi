using NUnit.Framework;
using UnityEngine;
using Zone = JamCombatMath.HitZone;

public sealed class WeaponStatsTests
{
    private WeaponData w;

    [SetUp]
    public void SetUp()
    {
        w = ScriptableObject.CreateInstance<WeaponData>();
        w.damage = 20f;
        w.falloffStart = 10f;
        w.falloffEnd = 30f;
        w.falloffMinimum = 0.5f;
        w.headshotMultiplier = 1.5f;
        w.shotsPerSecond = 2f;
        w.magazine = 2;
        w.reloadSeconds = 1f;
        w.emptyReloadExtra = 0f;
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(w);

    [Test]
    public void ShotDamage_FallsOffAndFollowsTheBodyZone()
    {
        Assert.AreEqual(20f, JamCombatMath.ShotDamage(w, 5f, Zone.Body), 1e-3f);
        Assert.AreEqual(60f, JamCombatMath.ShotDamage(w, 5f, Zone.Head), 1e-3f, "head ×2 and the weapon's own ×1.5");
        Assert.AreEqual(15f, JamCombatMath.ShotDamage(w, 5f, Zone.Limb), 1e-3f);
        Assert.AreEqual(15f, JamCombatMath.ShotDamage(w, 20f, Zone.Body), 1e-3f, "half way through the falloff");
        Assert.AreEqual(10f, JamCombatMath.ShotDamage(w, 50f, Zone.Body), 1e-3f);
    }

    [Test]
    public void Cycle_CountsPumpAndShellByShellReload()
    {
        Assert.AreEqual(0.5f, JamCombatMath.ShotCycle(w), 1e-4f);
        w.action = WeaponAction.Pump;
        w.actionSeconds = 0.6f;
        Assert.AreEqual(0.7f, JamCombatMath.ShotCycle(w), 1e-4f, "the pump gates the next shot");
        w.magazine = 6;
        w.reloadStyle = ReloadStyle.OneByOne;
        w.reloadSeconds = 0.4f;
        w.reloadRoundSeconds = 0.5f;
        w.emptyReloadExtra = 0.5f;
        Assert.AreEqual(3.9f, JamCombatMath.ReloadTime(w), 1e-4f);
    }

    [Test]
    public void Pellets_SpreadOffTheTargetWithDistance()
    {
        w.pellets = 9;
        w.aimSpread = 4f;
        Assert.AreEqual(1f, JamCombatMath.PelletHitShare(w, 2f), 1e-4f, "point blank: every pellet lands");
        float far = JamCombatMath.PelletHitShare(w, 10f);
        Assert.Less(far, 0.4f);
        Assert.Greater(far, 0.1f);
    }

    [Test]
    public void ShotsToKill_WearsArmourFirst_ShieldsStopBullets()
    {
        w.damage = 30f;
        var armoured = new JamCombatMath.TargetProfile { Health = 100f, Armour = 50f, PassThrough = 0.2f };
        Assert.AreEqual(4, JamCombatMath.ShotsToKill(w, new JamCombatMath.TargetProfile { Health = 100f, PassThrough = 1f }, 5f, Zone.Body));
        Assert.AreEqual(5, JamCombatMath.ShotsToKill(w, armoured, 5f, Zone.Body), "two shots go into the plate first");
        var shielded = new JamCombatMath.TargetProfile { Health = 100f, PassThrough = 1f, Shielded = true };
        Assert.AreEqual(-1, JamCombatMath.ShotsToKill(w, shielded, 5f, Zone.Body));
        w.projectile = true;
        Assert.AreEqual(4, JamCombatMath.ShotsToKill(w, shielded, 5f, Zone.Body), "a blast goes around the shield");
    }

    [Test]
    public void TimeToKill_AddsReloads()
    {
        Assert.AreEqual(0f, JamCombatMath.TimeToKill(w, 1), 1e-4f);
        Assert.AreEqual(4f, JamCombatMath.TimeToKill(w, 5), 1e-4f, "4 gaps of 0.5 s and two reloads of 1 s");
        Assert.Less(JamCombatMath.TimeToKill(w, -1), 0f);
    }

    [Test]
    public void KitWeapons_AgainstKitEnemies_FeelRight()
    {
        WeaponData magnum = JamKitWeaponAssets.Get("WPN_Magnum"), sniper = JamKitWeaponAssets.Get("WPN_Sniper"), rifle = JamKitWeaponAssets.Get("WPN_Taramali");
        EnemyBrain soldier = JamKitEnemyAssets.Prefab("Enemy_Asker"), shield = JamKitEnemyAssets.Prefab("Enemy_Kalkanli"), heavy = JamKitEnemyAssets.Prefab("Enemy_Agir");
        Assert.IsNotNull(magnum);
        Assert.IsNotNull(heavy);
        Assert.AreEqual(1, JamCombatMath.ShotsToKill(magnum, JamCombatMath.Target(soldier, Zone.Head), 10f, Zone.Head), "magnum headshot drops a soldier");
        Assert.AreEqual(1, JamCombatMath.ShotsToKill(sniper, JamCombatMath.Target(soldier, Zone.Body), 40f, Zone.Body), "sniper body shot drops a soldier");
        Assert.AreEqual(-1, JamCombatMath.ShotsToKill(rifle, JamCombatMath.Target(shield, Zone.Body), 10f, Zone.Body), "the shield holds from the front");
        Assert.Greater(JamCombatMath.ShotsToKill(rifle, JamCombatMath.Target(shield, Zone.Limb), 10f, Zone.Limb), 0, "its legs are open");
        JamCombatMath.TargetProfile heavyBody = JamCombatMath.Target(heavy, Zone.Body);
        Assert.Greater(heavyBody.Armour, 0f);
        Assert.Greater(JamCombatMath.ShotsToKill(rifle, heavyBody, 10f, Zone.Body),
            JamCombatMath.ShotsToKill(rifle, JamCombatMath.Target(soldier, Zone.Body), 10f, Zone.Body) * 2, "the heavy soaks a lot");
    }
}
