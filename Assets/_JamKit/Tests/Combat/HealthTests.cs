using NUnit.Framework;
using UnityEngine;

public sealed class HealthTests
{
    private GameObject go;
    private Health health;

    [SetUp]
    public void Make()
    {
        go = new GameObject("H");
        health = go.AddComponent<Health>();
        health.maximum = 100f;
    }

    [TearDown]
    public void Clean() => Object.DestroyImmediate(go);

    private static DamageInfo Hit(float amount, DamageType type = DamageType.Bullet) =>
        new DamageInfo(amount, type, null, Vector3.zero, Vector3.forward);

    [Test]
    public void Damage_ClampsAtZero_AndDiesOnce()
    {
        int deaths = 0;
        health.Died += _ => deaths++;
        Assert.AreEqual(60f, health.ApplyDamage(Hit(60f)));
        Assert.AreEqual(40f, health.ApplyDamage(Hit(60f)));
        Assert.AreEqual(0f, health.ApplyDamage(Hit(10f)));
        Assert.IsFalse(health.Alive);
        Assert.AreEqual(1, deaths);
    }

    [Test]
    public void InvalidAmounts_AreIgnored()
    {
        Assert.AreEqual(0f, health.ApplyDamage(Hit(float.NaN)));
        Assert.AreEqual(0f, health.ApplyDamage(Hit(-5f)));
        Assert.AreEqual(0f, health.ApplyDamage(Hit(float.PositiveInfinity)));
        Assert.AreEqual(100f, health.Current);
    }

    [Test]
    public void TypeMultiplier_Scales()
    {
        health.typeMultipliers = new[] { new Health.TypeMultiplier { type = DamageType.Explosion, multiplier = 2f } };
        Assert.AreEqual(40f, health.ApplyDamage(Hit(20f, DamageType.Explosion)));
        Assert.AreEqual(20f, health.ApplyDamage(Hit(20f)));
    }

    [Test]
    public void Heal_RefusesWhenFullOrDead()
    {
        Assert.IsFalse(health.Heal(10f));
        health.ApplyDamage(Hit(30f));
        Assert.IsTrue(health.Heal(50f));
        Assert.AreEqual(100f, health.Current);
        health.Kill();
        Assert.IsFalse(health.Heal(10f));
    }

    [Test]
    public void Hitbox_MultipliesAndMarksWeakPoint()
    {
        var head = new GameObject("Kafa");
        head.transform.SetParent(go.transform);
        var hitbox = head.AddComponent<Hitbox>();
        hitbox.multiplier = 2f;
        hitbox.weakPoint = true;
        bool weak = false;
        health.Damaged += i => weak = i.WeakPoint;
        Assert.AreEqual(50f, hitbox.ApplyDamage(Hit(25f)));
        Assert.IsTrue(weak);
    }

    [Test]
    public void Invincible_BlocksDamage_KillStillWorks()
    {
        health.Invincible = true;
        Assert.AreEqual(0f, health.ApplyDamage(Hit(50f)));
        health.Kill();
        Assert.IsFalse(health.Alive);
    }

    [Test]
    public void Falloff_IsLinear()
    {
        Assert.AreEqual(1f, Damage.Falloff(0f, 4f));
        Assert.AreEqual(0.5f, Damage.Falloff(2f, 4f), 1e-6f);
        Assert.AreEqual(0f, Damage.Falloff(5f, 4f));
    }

    [Test]
    public void Radial_ScalesDamageToTheSource()
    {
        go.transform.position = new Vector3(500f, 500f, 500f);
        go.AddComponent<SphereCollider>();
        var other = new GameObject("Other");
        try
        {
            other.transform.position = go.transform.position;
            other.AddComponent<SphereCollider>();
            var otherHealth = other.AddComponent<Health>();
            otherHealth.maximum = 100f;
            Physics.SyncTransforms();
            Damage.Radial(go.transform.position, 3f, 50f, DamageType.Explosion, go, 0f, false, 0.4f);
            Assert.AreEqual(80f, health.Current, 1e-3f);
            Assert.AreEqual(50f, otherHealth.Current, 1e-3f);
        }
        finally
        {
            Object.DestroyImmediate(other);
        }
    }
}
