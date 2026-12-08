using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class EnemyBodyTests
{
    [Test]
    public void Puppet_EveryBoneIsAHitboxWithKinematicBodyAndJoint()
    {
        EnemyBrain prefab = JamKitEnemyAssets.Prefab("Enemy_Asker");
        Assert.IsNotNull(prefab, "run Tools → Hadebameyi → Kurulum → Düşman prefab'larını yeniden kur");
        var body = prefab.GetComponent<EnemyBody>();
        Assert.IsNotNull(body);
        Transform[] bones =
        {
            body.hips, body.spine, body.head, body.upperArmLeft, body.lowerArmLeft, body.upperArmRight, body.lowerArmRight,
            body.thighLeft, body.shinLeft, body.thighRight, body.shinRight,
        };
        foreach (Transform bone in bones)
        {
            Assert.IsNotNull(bone);
            Assert.IsNotNull(bone.GetComponent<Collider>(), bone.name);
            var rb = bone.GetComponent<Rigidbody>();
            Assert.IsTrue(rb != null && rb.isKinematic, bone.name + " is driven by animation while alive");
            Assert.IsNotNull(bone.GetComponent<Hitbox>(), bone.name);
            if (bone == body.hips) continue;
            var joint = bone.GetComponent<CharacterJoint>();
            Assert.IsNotNull(joint, bone.name);
            Assert.AreSame(bone.parent.GetComponent<Rigidbody>(), joint.connectedBody, bone.name + " hangs on its parent bone");
        }
        Hitbox head = body.head.GetComponent<Hitbox>();
        Assert.AreEqual(BodyPart.Head, head.part);
        Assert.IsTrue(head.weakPoint);
        Assert.AreEqual(2f, head.multiplier);
        Assert.AreEqual(BodyPart.Leg, body.shinLeft.GetComponent<Hitbox>().part);
        Assert.AreEqual(BodyPart.Arm, body.lowerArmRight.GetComponent<Hitbox>().part);
        Assert.IsNotNull(body.gun, "the soldier holds a gun that drops on death");
        Assert.IsTrue(prefab.muzzle.IsChildOf(body.gun), "shots leave from the held gun");
    }

    [Test]
    public void Hitbox_TellsWhichPartWasHit()
    {
        var root = new GameObject("Body");
        try
        {
            var health = root.AddComponent<Health>();
            health.maximum = 100f;
            var leg = new GameObject("Leg").AddComponent<Hitbox>();
            leg.transform.SetParent(root.transform, false);
            leg.part = BodyPart.Leg;
            leg.multiplier = 0.75f;
            DamageInfo seen = default;
            health.Damaged += i => seen = i;
            leg.ApplyDamage(new DamageInfo(40f, DamageType.Bullet, null, Vector3.zero, Vector3.forward));
            Assert.AreSame(leg, seen.HitPart);
            Assert.AreEqual(30f, seen.Amount, 1e-4f);
            Assert.AreEqual(70f, health.Current, 1e-4f);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void Explosion_HitsTheWholeBodyOnce_WithoutHeadshotBonus()
    {
        var root = new GameObject("Body");
        try
        {
            root.transform.position = new Vector3(0f, 0f, 2f);
            var health = root.AddComponent<Health>();
            health.maximum = 1000f;
            foreach ((string name, float y, float multiplier, BodyPart part) in new[] { ("Head", 1.7f, 2f, BodyPart.Head), ("Torso", 1.1f, 1f, BodyPart.Torso) })
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = name;
                piece.transform.SetParent(root.transform, false);
                piece.transform.localPosition = new Vector3(0f, y, 0f);
                piece.transform.localScale = Vector3.one * 0.4f;
                var box = piece.AddComponent<Hitbox>();
                box.multiplier = multiplier;
                box.part = part;
                box.weakPoint = part == BodyPart.Head;
            }
            DamageInfo seen = default;
            int hits = 0;
            health.Damaged += i => { seen = i; hits++; };
            Physics.SyncTransforms();
            Damage.Radial(new Vector3(0f, 1.4f, 0f), 6f, 100f, DamageType.Explosion, null, 8f, false);
            Assert.AreEqual(1, hits);
            Assert.IsFalse(seen.WeakPoint, "a blast is not a headshot");
            Assert.IsNotNull(seen.HitPart, "the body still learns which part was nearest");
            Assert.Greater(seen.Gore, 0f);
            Assert.Greater(seen.Stagger, 0f);
            Assert.Less(seen.Amount, 100f, "falloff with distance");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void HitFeelProfile_ShipsInResources_WithSounds()
    {
        var profile = AssetDatabase.LoadAssetAtPath<HitFeelProfile>(JamKitVfxAssets.HitFeelPath);
        Assert.IsNotNull(profile);
        Assert.AreSame(profile, Resources.Load<HitFeelProfile>(HitFeelProfile.ResourcePath));
        Assert.IsNotNull(profile.heartbeat);
        Assert.IsNotNull(profile.gibSound);
        var vfx = Resources.Load<VfxConfig>(VfxConfig.ResourcePath);
        Assert.IsNotNull(vfx.blood);
        Assert.IsNotNull(vfx.bloodSpray);
        Assert.IsNotNull(vfx.bloodPool);
    }

    [Test]
    public void Puppets_WearAssetPackCharacters_WithoutExtraColliders()
    {
        foreach (string name in new[] { "Enemy_Asker", "Enemy_Hucumcu", "Enemy_KeskinNisanci", "Enemy_Bombaci", "Enemy_Kalkanli", "Enemy_Agir", "Enemy_Kosucu" })
        {
            EnemyBrain prefab = JamKitEnemyAssets.Prefab(name);
            var dress = prefab.GetComponent<EnemyRigVisual>();
            Assert.IsNotNull(dress, name);
            Assert.IsNotNull(dress.rig, name);
            Assert.AreEqual(0, dress.rig.GetComponentsInChildren<Collider>(true).Length, name + ": hits must land on the puppet's hitboxes");
            Assert.Greater(dress.puppetParts.Length, 10, name);
            foreach (Renderer r in dress.puppetParts) Assert.IsFalse(r.enabled, name + ": puppet boxes hidden under the character");
            Assert.IsTrue(dress.rig.Find("Hips") != null, name + ": the character has the shared skeleton");
        }
    }
}
