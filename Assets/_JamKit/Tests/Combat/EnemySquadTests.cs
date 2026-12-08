using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemySquadTests
{
    private static SquadMember Gunman(float distance, bool sees = false) => new SquadMember
    {
        Attack = EnemyAttack.Hitscan, CanFlank = true, CanSuppress = true, Distance = distance, SeesPlayer = sees,
    };

    private static SquadRole[] Assign(List<SquadMember> squad, float pinned = 0f, bool hidden = false, bool grenadeAllowed = true)
    {
        var roles = new SquadRole[squad.Count];
        EnemySquad.Assign(squad, pinned, hidden, grenadeAllowed, roles);
        return roles;
    }

    [Test]
    public void Roles_OneSuppressesOneFlanksRushersRush()
    {
        var squad = new List<SquadMember> { Gunman(10f, true), Gunman(8f), Gunman(14f), new SquadMember { Attack = EnemyAttack.Melee, Distance = 6f } };
        SquadRole[] roles = Assign(squad);
        Assert.AreEqual(SquadRole.Suppress, roles[0], "the one that sees the player pins them down");
        Assert.AreEqual(SquadRole.Flank, roles[1], "the nearest free gunman flanks");
        Assert.AreEqual(SquadRole.Hold, roles[2]);
        Assert.AreEqual(SquadRole.Rush, roles[3]);
    }

    [Test]
    public void Roles_HeavyWeaponsSuppressFirst_SnipersWatch()
    {
        var heavy = Gunman(15f);
        heavy.PrefersSuppress = true;
        var sniper = Gunman(20f, true);
        sniper.Sniper = true;
        SquadRole[] roles = Assign(new List<SquadMember> { Gunman(9f, true), heavy, sniper });
        Assert.AreEqual(SquadRole.Suppress, roles[1]);
        Assert.AreEqual(SquadRole.Overwatch, roles[2]);
        Assert.AreEqual(SquadRole.Flank, roles[0]);
    }

    [Test]
    public void Roles_GrenadierOnlyWhenThePlayerCamps()
    {
        var thrower = Gunman(12f);
        thrower.GrenadeReady = true;
        var squad = new List<SquadMember> { Gunman(10f, true), thrower };
        Assert.AreNotEqual(SquadRole.Grenadier, Assign(squad, 1f)[1], "not camping yet");
        Assert.AreEqual(SquadRole.Grenadier, Assign(squad, EnemySquad.GrenadePinSeconds + 0.1f)[1]);
        Assert.AreEqual(SquadRole.Grenadier, Assign(squad, EnemySquad.GrenadePinSeconds * 0.7f, true)[1], "hiding in cover brings it sooner");
        Assert.AreNotEqual(SquadRole.Grenadier, Assign(squad, 10f, false, false)[1], "one grenade in the air at a time");
        var tooClose = thrower;
        tooClose.Distance = 3f;
        Assert.AreNotEqual(SquadRole.Grenadier, Assign(new List<SquadMember> { Gunman(10f), tooClose }, 10f)[1], "never at its own feet");
    }

    private static TacticContext Base() => new TacticContext
    {
        Role = SquadRole.Hold, Current = Tactic.Engage, UsesCover = true, HasCover = true, Health01 = 1f, RetreatHealth = 0.35f,
        Distance = 10f, PreferredRange = 9f, BlindFire = true,
    };

    [Test]
    public void Tactics_FollowTheSituation()
    {
        TacticContext c = Base();
        c.CanSee = true;
        Assert.AreEqual(Tactic.TakeCover, EnemyTactics.Choose(c, EnemyTactics.Defaults), "seen in the open: get to cover");

        c.InCover = true;
        Assert.AreEqual(Tactic.Engage, EnemyTactics.Choose(c, EnemyTactics.Defaults), "in cover: peek and shoot");

        c.Flanked = true;
        Assert.AreEqual(Tactic.Relocate, EnemyTactics.Choose(c, EnemyTactics.Defaults), "the player got around the cover");
        c.Flanked = false;

        c.Suppression01 = 0.9f;
        c.CanSee = false;
        Assert.AreEqual(Tactic.BlindFire, EnemyTactics.Choose(c, EnemyTactics.Defaults), "pinned down: fire over the top without looking");
        c.Suppression01 = 0f;

        c.MagazineEmpty = true;
        Assert.AreEqual(Tactic.Reload, EnemyTactics.Choose(c, EnemyTactics.Defaults), "reload in cover");
        c.InCover = false;
        Assert.AreEqual(Tactic.TakeCover, EnemyTactics.Choose(c, EnemyTactics.Defaults), "empty in the open: cover first, then reload");
        c.MagazineEmpty = false;

        c.Health01 = 0.2f;
        Assert.AreEqual(Tactic.Retreat, EnemyTactics.Choose(c, EnemyTactics.Defaults));
        c.Retreated = true;
        Assert.AreNotEqual(Tactic.Retreat, EnemyTactics.Choose(c, EnemyTactics.Defaults), "falls back only once");

        c.GrenadeThreat = true;
        Assert.AreEqual(Tactic.EvadeGrenade, EnemyTactics.Choose(c, EnemyTactics.Defaults), "a grenade at its feet beats everything");
    }

    [Test]
    public void Tactics_FollowTheSquadRole()
    {
        TacticContext c = Base();
        c.InCover = true;
        c.Role = SquadRole.Suppress;
        Assert.AreEqual(Tactic.Suppress, EnemyTactics.Choose(c, EnemyTactics.Defaults), "player hidden: keep their head down");
        c.SecondsSinceSeen = 8f;
        Assert.AreNotEqual(Tactic.Suppress, EnemyTactics.Choose(c, EnemyTactics.Defaults), "no point pinning a spot nobody has seen for long");

        c = Base();
        c.InCover = true;
        c.Role = SquadRole.Grenadier;
        c.GrenadeReady = true;
        Assert.AreEqual(Tactic.ThrowGrenade, EnemyTactics.Choose(c, EnemyTactics.Defaults));

        c = Base();
        c.InCover = true;
        c.Role = SquadRole.Flank;
        c.WantsFlank = true;
        Assert.AreEqual(Tactic.Flank, EnemyTactics.Choose(c, EnemyTactics.Defaults));

        c = Base();
        c.Advancer = true;
        c.InCover = true;
        c.Distance = 15f;
        c.PreferredRange = 4.5f;
        Assert.AreEqual(Tactic.Advance, EnemyTactics.Choose(c, EnemyTactics.Defaults), "the assault closes in cover to cover");

        c = Base();
        c.SecondsSinceSeen = EnemyTactics.Defaults.huntAfter + 2f;
        Assert.AreNotEqual(Tactic.TakeCover, EnemyTactics.Choose(c, EnemyTactics.Defaults), "lost the player: hunt instead of hiding");
    }

    [Test]
    public void Cover_ModesPickTheRightSpot()
    {
        Vector3 player = Vector3.zero, self = new Vector3(0f, 0f, 10f);
        CoverOption Option(Vector3 p) => new CoverOption { Position = p, Facing = (player - p).normalized, FacesPlayer = true };
        var options = new List<CoverOption>
        {
            Option(new Vector3(0f, 0f, 5f)),   // closer, straight ahead
            Option(new Vector3(0f, 0f, 15f)),  // farther back
            Option(new Vector3(9f, 0f, 1f)),   // off to the side, about 90° around the player
        };
        Assert.AreEqual(0, EnemyTactics.ChooseCover(options, self, player, 4f, 2f, CoverMode.Advance, null, null));
        Assert.AreEqual(1, EnemyTactics.ChooseCover(options, self, player, 9f, 2f, CoverMode.Retreat, null, null));
        Assert.AreEqual(2, EnemyTactics.ChooseCover(options, self, player, 9f, 2f, CoverMode.Flank, self, null), "at least 60° from the ally");

        var exposed = options[2];
        exposed.Exposed = true;
        options[2] = exposed;
        Assert.AreNotEqual(2, EnemyTactics.ChooseCover(options, self, player, 9f, 2f, CoverMode.Flank, self, null), "never cover the player can see into");
    }

    [Test]
    public void Armour_WearsDownThenBreaks_ShieldStopsEverything()
    {
        var root = new GameObject("Body");
        try
        {
            var health = root.AddComponent<Health>();
            health.maximum = 100f;
            var plate = new GameObject("Plate").AddComponent<Hitbox>();
            plate.transform.SetParent(root.transform, false);
            plate.armor = 50f;
            plate.armorPassThrough = 0.2f;
            int deflected = 0, broken = 0;
            plate.Deflected += (h, i) => deflected++;
            plate.Broken += h => broken++;
            var hit = new DamageInfo(30f, DamageType.Bullet, null, Vector3.zero, Vector3.forward);

            plate.ApplyDamage(hit);
            Assert.AreEqual(94f, health.Current, 1e-3f, "20% gets through");
            Assert.AreEqual(20f, plate.armor, 1e-3f);
            plate.ApplyDamage(hit);
            Assert.AreEqual(1, broken);
            Assert.IsFalse(plate.Armored);
            plate.ApplyDamage(hit);
            Assert.AreEqual(58f, health.Current, 1e-3f, "bare after the plate breaks");
            Assert.AreEqual(2, deflected);

            var shield = new GameObject("Shield").AddComponent<Hitbox>();
            shield.transform.SetParent(root.transform, false);
            shield.shield = true;
            Assert.AreEqual(0f, shield.ApplyDamage(new DamageInfo(500f, DamageType.Bullet, null, Vector3.zero, Vector3.forward)));
            Assert.AreEqual(58f, health.Current, 1e-3f);
            Assert.IsTrue(shield.Armored, "a shield never breaks");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void Shield_StopsABulletBeforeTheBodyBehindIt()
    {
        var root = new GameObject("ShieldBearer");
        var weapon = ScriptableObject.CreateInstance<WeaponData>();
        try
        {
            root.transform.position = new Vector3(0f, 0f, 5f);
            var health = root.AddComponent<Health>();
            health.maximum = 100f;
            GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            torso.transform.SetParent(root.transform, false);
            torso.transform.localPosition = new Vector3(0f, 1f, 0f);
            torso.transform.localScale = new Vector3(0.5f, 0.6f, 0.3f);
            torso.AddComponent<Hitbox>().part = BodyPart.Torso;
            GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shield.transform.SetParent(root.transform, false);
            shield.transform.localPosition = new Vector3(0f, 1f, -0.5f);
            shield.transform.localScale = new Vector3(0.7f, 1.2f, 0.05f);
            shield.AddComponent<Hitbox>().shield = true;
            Physics.SyncTransforms();

            weapon.penetration = 3;
            ShotResult shot = WeaponBallistics.Fire(weapon, null, new Vector3(0f, 1f, 0f), Vector3.forward);
            Assert.AreEqual(100f, health.Current, "nothing goes through a shield, not even a piercing round");
            Assert.AreEqual(0, shot.Hits, "no hit marker on a shield");
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(weapon);
        }
    }

    [Test]
    public void EnemyTypes_AllBuilt_WithTheirGear()
    {
        foreach ((string prefab, string title, string tip) in JamKitEnemyAssets.Types)
        {
            EnemyBrain brain = JamKitEnemyAssets.Prefab(prefab);
            Assert.IsNotNull(brain, prefab + ": run Tools → Hadebameyi → Kurulum → Düşman prefab'larını yeniden kur");
            Assert.IsNotNull(brain.data, prefab);
            Assert.IsFalse(string.IsNullOrEmpty(tip));
        }
        EnemyBody shielded = JamKitEnemyAssets.Prefab("Enemy_Kalkanli").GetComponent<EnemyBody>();
        Assert.IsNotNull(shielded.shield);
        Assert.IsTrue(shielded.shield.GetComponent<Hitbox>().shield);
        Assert.Greater(shielded.transform.InverseTransformPoint(shielded.shield.position).z,
            shielded.transform.InverseTransformPoint(shielded.spine.position).z, "the shield is in front of the body");

        int plates = 0;
        foreach (Hitbox h in JamKitEnemyAssets.Prefab("Enemy_Agir").GetComponentsInChildren<Hitbox>(true)) if (h.armor > 0f) plates++;
        Assert.AreEqual(2, plates, "chest and helmet plates");
        Assert.Greater(JamKitEnemyAssets.Prefab("Enemy_KeskinNisanci").data.aimTime, 0f, "the sniper telegraphs with a laser");
        Assert.Greater(JamKitEnemyAssets.Prefab("Enemy_Bombaci").data.grenades, 0);
        Assert.Greater(JamKitEnemyAssets.Prefab("Enemy_Hucumcu").data.pellets, 1);
    }

    [Test]
    public void Difficulty_LevelsGetHarderInOrder()
    {
        DifficultyProfile profile = JamKitEnemyAssets.EnsureDifficulty();
        Assert.AreSame(profile, Resources.Load<DifficultyProfile>(DifficultyProfile.ResourcePath));
        Assert.AreEqual(3, profile.levels.Length, "Kolay, Normal, Zor");
        DifficultyProfile.Level easy = profile.levels[0], normal = profile.levels[1], hard = profile.levels[2];
        Assert.Less(easy.enemyDamage, normal.enemyDamage);
        Assert.Less(normal.enemyDamage, hard.enemyDamage);
        Assert.Greater(easy.enemySpread, hard.enemySpread, "easy enemies miss more");
        Assert.Greater(easy.enemyReaction, hard.enemyReaction, "easy enemies react slower");
        Assert.Less(easy.maxAttackers, hard.maxAttackers);
        Assert.AreEqual(1f, normal.enemyDamage, 1e-4f, "Normal is the data as tuned");
    }

    [Test]
    public void Tactics_PushWhenThePlayerIsVulnerable()
    {
        TacticContext c = Base();
        c.Advancer = true;
        c.CanSee = true;
        c.Distance = 12f;
        c.PreferredRange = 4.5f;
        c.Suppression01 = 0.6f;
        Assert.AreEqual(Tactic.TakeCover, EnemyTactics.Choose(c, EnemyTactics.Defaults), "under fire: cover first");
        c.PlayerVulnerable = true;
        Assert.AreEqual(Tactic.Advance, EnemyTactics.Choose(c, EnemyTactics.Defaults), "the player reloads: the assault pushes in");
    }

    [Test]
    public void TacticWeights_ShipInResources_AndDriveTheChoice()
    {
        TacticsProfile profile = JamKitEnemyAssets.EnsureTactics();
        Assert.AreSame(profile, Resources.Load<TacticsProfile>(TacticsProfile.ResourcePath));
        TacticContext c = Base();
        c.CanSee = true;
        var cowards = new TacticWeights { takeCover = 200f };
        var bold = new TacticWeights { takeCover = 0f, coverWhenSeen = 0f };
        Assert.AreEqual(Tactic.TakeCover, EnemyTactics.Choose(c, cowards));
        Assert.AreEqual(Tactic.Engage, EnemyTactics.Choose(c, bold), "weights change habits without code");
    }
}
