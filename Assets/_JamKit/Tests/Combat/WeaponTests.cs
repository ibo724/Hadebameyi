using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class WeaponTests
{
    private readonly List<Object> made = new List<Object>();

    [TearDown]
    public void Clean()
    {
        foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
        made.Clear();
    }

    private WeaponData Gun(float damage = 100f, int penetration = 0, float penetrationDamage = 0.5f, float depth = 0f)
    {
        var d = ScriptableObject.CreateInstance<WeaponData>();
        made.Add(d);
        d.damage = damage;
        d.range = 50f;
        d.force = 0f;
        d.falloffStart = 100f;
        d.falloffEnd = 200f;
        d.headshotMultiplier = 1.5f;
        d.penetration = penetration;
        d.penetrationDamage = penetrationDamage;
        d.penetrationDepth = depth;
        return d;
    }

    private Health Body(float z)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        made.Add(go);
        go.transform.position = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(0.6f, 1.6f, 0.3f);
        var health = go.AddComponent<Health>();
        health.maximum = 1000f;
        return health;
    }

    private void Wall(float z, float thickness)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        made.Add(go);
        go.transform.position = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(3f, 3f, thickness);
    }

    private static ShotResult Shoot(WeaponData d)
    {
        Physics.SyncTransforms();
        return WeaponBallistics.Fire(d, null, Vector3.zero, Vector3.forward);
    }

    [Test]
    public void Falloff_FullUpToStart_ThenLerpsToMinimum()
    {
        WeaponData d = Gun();
        d.falloffStart = 10f;
        d.falloffEnd = 30f;
        d.falloffMinimum = 0.5f;
        Assert.AreEqual(1f, d.FalloffAt(5f), 1e-4f);
        Assert.AreEqual(0.75f, d.FalloffAt(20f), 1e-4f);
        Assert.AreEqual(0.5f, d.FalloffAt(80f), 1e-4f);
    }

    [Test]
    public void Bullet_WithoutPenetration_StopsAtFirstBody()
    {
        Health front = Body(3f), back = Body(6f);
        ShotResult r = Shoot(Gun());
        Assert.AreEqual(1, r.Hits);
        Assert.AreEqual(900f, front.Current, 0.01f);
        Assert.AreEqual(1000f, back.Current, 0.01f);
    }

    [Test]
    public void Penetration_PassesBody_AndLosesDamage()
    {
        Health front = Body(3f), back = Body(6f);
        ShotResult r = Shoot(Gun(penetration: 1, penetrationDamage: 0.5f));
        Assert.AreEqual(2, r.Hits);
        Assert.AreEqual(900f, front.Current, 0.01f);
        Assert.AreEqual(950f, back.Current, 0.01f, "second body takes half");
    }

    [Test]
    public void Penetration_GoesThroughThinCover_NotThickCover()
    {
        Wall(3f, 0.1f);
        Health behindThin = Body(6f);
        Shoot(Gun(penetration: 1, penetrationDamage: 0.5f, depth: 0.3f));
        Assert.AreEqual(950f, behindThin.Current, 0.01f, "a 10 cm crate is shot through");

        Clean();
        Wall(3f, 1f);
        Health behindThick = Body(6f);
        Shoot(Gun(penetration: 1, penetrationDamage: 0.5f, depth: 0.3f));
        Assert.AreEqual(1000f, behindThick.Current, 0.01f, "a 1 m wall stops the bullet");
    }

    [Test]
    public void Headshot_UsesWeaponBonus_AndHitsTheBodyOnce()
    {
        Health body = Body(3f);
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.transform.SetParent(body.transform, false);
        head.transform.localPosition = new Vector3(0f, 0f, -0.8f); // in front of the torso on the bullet's path
        head.transform.localScale = Vector3.one * 0.5f;
        var box = head.AddComponent<Hitbox>();
        box.multiplier = 2f;
        box.weakPoint = true;

        ShotResult r = Shoot(Gun(penetration: 3));
        Assert.IsTrue(r.Headshot);
        Assert.AreEqual(1, r.Hits, "head and torso of one body take one bullet once");
        Assert.AreEqual(1000f - 100f * 1.5f * 2f, body.Current, 0.01f);
    }

    [Test]
    public void Swap_HandsFull_DropsActive_AndOwnedWeaponIsNotDuplicated()
    {
        var player = new GameObject("Player");
        made.Add(player);
        player.AddComponent<CharacterController>();
        var weapons = player.AddComponent<PlayerWeapons>();
        WeaponData a = Gun(), b = Gun(), c = Gun(), extra = Gun();
        Assert.IsTrue(weapons.Give(a));
        Assert.IsTrue(weapons.Give(b));
        Assert.IsTrue(weapons.Give(c));
        Assert.IsTrue(weapons.IsFull);
        Assert.IsFalse(weapons.Give(extra), "a fourth gun needs a swap");

        PlayerWeapons.Slot dropped = weapons.Swap(extra);
        Assert.AreSame(c, dropped.data, "the gun in hand is left behind");
        Assert.AreSame(extra, weapons.Active.data);

        int reserve = weapons.Slots[0].reserve;
        Assert.IsNull(weapons.Swap(a, 5, 10));
        Assert.AreEqual(3, weapons.Slots.Count);
        Assert.AreSame(a, weapons.Active.data, "taking an owned gun switches to it");
        Assert.AreEqual(Mathf.Min(a.maxReserve, reserve + 15), weapons.Slots[0].reserve);
    }

    [Test]
    public void SetSlots_ReplacesTheLoadout_KeepsOrderAmmoAndHand()
    {
        var player = new GameObject("Player");
        made.Add(player);
        player.AddComponent<CharacterController>();
        var weapons = player.AddComponent<PlayerWeapons>();
        WeaponData start = Gun(), a = Gun(), b = Gun(), c = Gun();
        Assert.IsTrue(weapons.Give(start));

        weapons.SetSlots(new[]
        {
            new PlayerWeapons.Slot { data = a, magazine = 5, reserve = 30 },
            new PlayerWeapons.Slot { data = b, magazine = 7, reserve = 40 },
            new PlayerWeapons.Slot { data = c, magazine = 9, reserve = 50 },
        }, 1);

        Assert.AreEqual(3, weapons.Slots.Count);
        Assert.IsFalse(weapons.Owns(start), "the starting gun does not come back");
        Assert.AreSame(a, weapons.Slots[0].data, "the order is kept");
        Assert.AreSame(c, weapons.Slots[2].data);
        Assert.AreEqual(5, weapons.Slots[0].magazine);
        Assert.AreEqual(30, weapons.Slots[0].reserve);
        Assert.AreSame(b, weapons.Active.data, "the gun that was in hand");
    }

    [Test]
    public void Recoil_FirstShotKicksHarder_AimAndCrouchSoften()
    {
        WeaponData d = Gun();
        d.magazine = 30;
        d.recoilUp = 1f;
        d.recoilSide = 1f;
        d.firstShotRecoil = 1.5f;
        d.aimRecoil = 0.5f;
        d.recoilPattern = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, -1f));

        Assert.AreEqual(1.5f, PlayerWeapons.RecoilKick(d, 0, 0f, false, 0f).x, 1e-4f);
        Assert.AreEqual(1f, PlayerWeapons.RecoilKick(d, 5, 0f, false, 0f).x, 1e-4f);
        Assert.AreEqual(0.5f, PlayerWeapons.RecoilKick(d, 5, 1f, false, 0f).x, 1e-4f);
        Assert.AreEqual(0.85f, PlayerWeapons.RecoilKick(d, 5, 0f, true, 0f).x, 1e-4f);
        Assert.AreEqual(-1f, PlayerWeapons.RecoilKick(d, 29, 0f, false, 0f).y, 1e-4f, "the pattern sets the side drift");
    }

    [Test]
    public void Backstab_OnlyUnawareAndFromBehind()
    {
        Vector3 facing = Vector3.forward;
        Assert.IsTrue(PlayerWeapons.IsBackstab(EnemyState.Patrol, facing, Vector3.back));
        Assert.IsTrue(PlayerWeapons.IsBackstab(EnemyState.Investigate, facing, new Vector3(0.5f, 0.3f, -1f)));
        Assert.IsFalse(PlayerWeapons.IsBackstab(EnemyState.Patrol, facing, Vector3.right), "from the side");
        Assert.IsFalse(PlayerWeapons.IsBackstab(EnemyState.Combat, facing, Vector3.back), "it already knows");
    }

    [Test]
    public void Spread_StaysInsideTheCone()
    {
        Assert.AreEqual(Vector3.forward, PlayerWeapons.SpreadDirection(Vector3.forward, Vector3.up, Vector3.right, 0f, 0.3f, 0.7f));
        var random = new System.Random(7);
        for (int i = 0; i < 200; i++)
        {
            Vector3 dir = PlayerWeapons.SpreadDirection(Vector3.forward, Vector3.up, Vector3.right, 4f,
                (float)random.NextDouble(), (float)random.NextDouble());
            Assert.LessOrEqual(Vector3.Angle(Vector3.forward, dir), 4.01f);
        }
    }
}
