using NUnit.Framework;
using UnityEngine;

/// <summary>The elite AI layer: aiming like a person, noticing the crosshair, abilities and the ten types' gear.</summary>
public sealed class EnemyEliteTests
{
    [SetUp]
    public void Clean() => TargetTracker.Clear();

    [TearDown]
    public void CleanUp() => TargetTracker.Clear();

    private static void Run(Vector3 start, Vector3 velocity, float from, float to)
    {
        for (float t = from; t <= to + 1e-4f; t += 1f / 60f) TargetTracker.Record(start + velocity * (t - from), t);
    }

    [Test]
    public void Aim_StillPlayerIsHit_MovingPlayerIsTrailed()
    {
        Run(Vector3.zero, Vector3.zero, 0f, 1f);
        Assert.Less(TargetTracker.AimOffset(1f, 0.15f, false).magnitude, 0.01f, "standing still: no error");

        TargetTracker.Clear();
        Run(Vector3.zero, new Vector3(6f, 0f, 0f), 0f, 1f);
        Vector3 offset = TargetTracker.AimOffset(1f, 0.15f, false);
        Assert.AreEqual(-0.9f, offset.x, 0.05f, "a sprinting player is seen 0.15 s late: the shot trails by ~0.9 m");
    }

    [Test]
    public void Aim_SharpShooterPredictsASteadyRun_ButNotATurn()
    {
        Run(Vector3.zero, new Vector3(6f, 0f, 0f), 0f, 1f);
        Assert.Less(TargetTracker.AimOffset(1f, 0.15f, true).magnitude, 0.05f, "a steady run is predicted");

        TargetTracker.Clear();
        Run(Vector3.zero, new Vector3(6f, 0f, 0f), 0f, 0.9f);
        Run(new Vector3(5.4f, 0f, 0f), new Vector3(-6f, 0f, 0f), 0.9f + 1f / 60f, 1.05f);
        Assert.Greater(TargetTracker.AimOffset(1.05f, 0.15f, true).magnitude, 1f, "a sudden turn beats the prediction");
    }

    [Test]
    public void Tracker_ForgetsTeleports()
    {
        Run(Vector3.zero, Vector3.zero, 0f, 0.5f);
        TargetTracker.Record(new Vector3(50f, 0f, 0f), 0.6f);
        Assert.AreEqual(1, TargetTracker.Count, "a respawn is not a 100 m/s run");
        Assert.AreEqual(Vector3.zero, TargetTracker.AimOffset(0.6f, 0.15f, false));
    }

    [Test]
    public void Crosshair_OnTheEnemy_IsNoticed()
    {
        Vector3 eye = new Vector3(0f, 1.6f, 0f), chest = new Vector3(0f, 1.2f, 15f);
        Assert.IsTrue(EnemyBrain.IsAimedAt(eye, (chest - eye).normalized, chest));
        Assert.IsFalse(EnemyBrain.IsAimedAt(eye, Vector3.forward, new Vector3(3f, 1.2f, 15f)), "3 m to the side is not aiming at it");
        Assert.IsFalse(EnemyBrain.IsAimedAt(eye, Vector3.back, chest), "behind the player");
    }

    [Test]
    public void Tactics_BeingAimedAt_SendsToCover()
    {
        var c = new TacticContext { Role = SquadRole.Hold, Current = Tactic.Engage, CanSee = true, UsesCover = true, HasCover = true, Distance = 10f, Health01 = 1f };
        var w = new TacticWeights { takeCover = 30f, coverWhenSeen = 0f };
        Assert.AreEqual(Tactic.Engage, EnemyTactics.Choose(c, w));
        c.AimedSeconds = 0.5f;
        w.coverWhenAimed = 40f;
        Assert.AreEqual(Tactic.TakeCover, EnemyTactics.Choose(c, w, out float score));
        Assert.AreEqual(70f, score, 1e-3f, "the winning score is reported so abilities can bid against it");
    }

    [Test]
    public void Cover_FlankersTakeOppositeSides()
    {
        Vector3 player = Vector3.zero, ally = new Vector3(0f, 0f, -10f), self = new Vector3(0f, 0f, -9f);
        var options = new[]
        {
            new CoverOption { Position = new Vector3(-8f, 0f, 0f), FacesPlayer = true },
            new CoverOption { Position = new Vector3(8f, 0f, 0f), FacesPlayer = true },
        };
        int left = EnemyTactics.ChooseCover(options, self, player, 9f, 3f, CoverMode.Flank, ally, null, 1);
        int right = EnemyTactics.ChooseCover(options, self, player, 9f, 3f, CoverMode.Flank, ally, null, -1);
        Assert.AreNotEqual(left, right, "a pincer: one flanker each side");
    }

    [Test]
    public void Squad_EagerGrenadierThrowsSooner()
    {
        var calm = new SquadMember { Attack = EnemyAttack.Hitscan, GrenadeReady = true, Distance = 12f };
        var eager = calm;
        eager.GrenadeEagerness = 0.75f;
        var roles = new SquadRole[2];
        EnemySquad.Assign(new[] { calm }, 1f, false, true, roles);
        Assert.AreNotEqual(SquadRole.Grenadier, roles[0], "the squad's patience: not after 1 s");
        EnemySquad.Assign(new[] { eager }, 1f, false, true, roles);
        Assert.AreEqual(SquadRole.Grenadier, roles[0], "the Topçu barely waits");
    }

    [Test]
    public void Leap_ArcStartsAndEndsOnTheGround_AndPeaks()
    {
        Vector3 a = Vector3.zero, b = new Vector3(10f, 2f, 0f);
        Assert.AreEqual(a, AbilityMotion.Arc(a, b, 3f, 0f));
        Assert.AreEqual(b, AbilityMotion.Arc(a, b, 3f, 1f));
        Assert.AreEqual(5f, AbilityMotion.Arc(a, b, 3f, 0.5f).y, 1e-3f, "peaks 3 m above the higher end");
    }

    [Test]
    public void Boosts_Multiply_AndClear()
    {
        var go = new GameObject("Dusman");
        try
        {
            go.AddComponent<Health>();
            var brain = go.AddComponent<EnemyBrain>();
            object aura = new object(), stim = new object();
            brain.SetBoost(aura, new EnemyBrain.Boost { reaction = 0.5f });
            brain.SetBoost(stim, new EnemyBrain.Boost { reaction = 0.8f, speed = 1.5f });
            Assert.AreEqual(0.4f, brain.CurrentBoost.reaction, 1e-4f);
            Assert.AreEqual(1.5f, brain.CurrentBoost.speed, 1e-4f);
            Assert.AreEqual(1f, brain.CurrentBoost.damage, 1e-4f, "an unset field changes nothing");
            brain.ClearBoost(aura);
            brain.ClearBoost(stim);
            Assert.AreEqual(1f, brain.CurrentBoost.reaction, 1e-4f);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void EliteTypes_HaveTheirAbilities()
    {
        Assert.AreEqual(10, JamKitEnemyAssets.Types.Length, "ten elite types");
        Assert.IsNotNull(Ability<AbilityDodge>("Enemy_Asker"));
        Assert.IsNotNull(Ability<AbilityDash>("Enemy_Hucumcu"));
        Assert.AreEqual(LeapMode.Away, Ability<AbilityLeap>("Enemy_KeskinNisanci").mode, "the sniper leaps away");
        Assert.IsTrue(JamKitEnemyAssets.Prefab("Enemy_KeskinNisanci").data.leadTarget, "the sniper leads a steady run");
        Assert.IsNotNull(JamKitEnemyAssets.Prefab("Enemy_Bombaci").GetComponentInChildren<ExplosiveWeakPoint>(true), "the grenade belt blows up");
        Assert.Greater(JamKitEnemyAssets.Prefab("Enemy_Bombaci").data.grenadeVolley, 1, "grenades back to back");
        Assert.IsNotNull(Ability<AbilityShieldCharge>("Enemy_Kalkanli"));
        AbilityMinigun minigun = Ability<AbilityMinigun>("Enemy_Agir");
        Assert.IsNotNull(minigun.cooler, "the back cooler is the weak point");
        Assert.IsTrue(minigun.cooler.weakPoint);
        Assert.IsNotNull(minigun.coolerGlow);
        AbilityCloak cloak = Ability<AbilityCloak>("Enemy_Kosucu");
        Assert.AreEqual(2, cloak.glints.Length, "eye glints stay visible");
        Assert.IsNotNull(Ability<AbilityKamikaze>("Enemy_Patlayan"));
        Assert.IsNotNull(Ability<AbilityCommandAura>("Enemy_Komutan"));
        Assert.AreEqual(LeapMode.Flank, Ability<AbilityLeap>("Enemy_Sicrayan").mode);
    }

    private static T Ability<T>(string prefab) where T : EnemyAbility
    {
        EnemyBrain brain = JamKitEnemyAssets.Prefab(prefab);
        Assert.IsNotNull(brain, prefab + ": run Tools → Hadebameyi → Kurulum → Düşman prefab'larını yeniden kur");
        T ability = brain.GetComponent<T>();
        Assert.IsNotNull(ability, $"{prefab} has {typeof(T).Name}");
        return ability;
    }
}
