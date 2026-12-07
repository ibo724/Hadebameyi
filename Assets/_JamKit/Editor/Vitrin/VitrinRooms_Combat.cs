using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase rooms for weapons, practice targets and an enemy encounter.</summary>
public static class VitrinRooms_Combat
{
    [VitrinRoom(50, "SİLAHLAR\nEn fazla 3 silah taşınır: doluyken F ile değiştir · 1-3 / tekerlek · sağ tık: nişan · R: şarjör · V: bıçak (basılı tut: saplama) · G: bomba")]
    public static void Room_Silahlar(VitrinContext ctx)
    {
        (string id, string file)[] guns =
        {
            ("Tabanca", "WPN_Tabanca"), ("Magnum", "WPN_Magnum"), ("Pompali", "WPN_Pompali"),
            ("Taramali", "WPN_Taramali"), ("Sniper", "WPN_Sniper"), ("Roketatar", "WPN_Roketatar"),
        };
        for (int i = 0; i < guns.Length; i++)
        {
            WeaponData w = JamKitWeaponAssets.Get(guns[i].file);
            Vector3 at = new Vector3(-6.5f + i * 1.85f, 0f, -4.5f);
            Pickup(ctx, guns[i].id, at, PickupKind.Weapon, w);
            if (w != null) ctx.Label(w.displayName, at + new Vector3(0f, 1.75f, -0.45f), 0f, 0.035f);
        }
        Pickup(ctx, "Cephane", new Vector3(4.6f, 0f, -4.5f), PickupKind.Ammo, null);
        Pickup(ctx, "Bomba", new Vector3(6.45f, 0f, -4.5f), PickupKind.Grenade, null);
        ctx.Label("Cephane · Bomba", new Vector3(5.5f, 1.75f, -4.95f), 0f, 0.035f);

        for (int i = 0; i < 3; i++)
        {
            var target = new GameObject("Hedef_" + (i + 1));
            target.transform.SetParent(ctx.Root, false);
            target.transform.localPosition = new Vector3(-4f + i * 4f, 0f, 5f + i);
            target.layer = GameLayers.Enemy;
            Transform pivot = new GameObject("Mentese").transform;
            pivot.SetParent(target.transform, false);
            GameObject body = ctx.Box("Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 1.3f, 0.2f), "M_LVL_Siper" + "Yuksek", pivot);
            GameObject head = ctx.Box("Kafa", new Vector3(0f, 1.75f, 0f), new Vector3(0.35f, 0.35f, 0.2f), "M_LVL_Tehlike", pivot);
            var weak = head.AddComponent<Hitbox>();
            weak.multiplier = 2f;
            weak.weakPoint = true;
            body.layer = head.layer = GameLayers.Enemy;
            target.AddComponent<Health>().maximum = 60f;
            target.AddComponent<TargetDummy>().visual = pivot;
        }
        ctx.Label("Hedefler: kafa ×2 hasar, düşünce yeniden kalkar", new Vector3(0f, 2.8f, 6.8f));
    }

    [VitrinRoom(52, "KAN VE TEPKİ\nMankenler saldırmaz: vurulan parça savrulur, bacağa ateş sendeletir · magnum / sniper kafayı parçalar · pompalı uzuv koparır · bomba")]
    public static void Room_Kan(VitrinContext ctx)
    {
        var encounter = new GameObject("Mankenler").AddComponent<Encounter>();
        encounter.transform.SetParent(ctx.Root, false);
        encounter.start = EncounterStart.OnStart;
        encounter.engageOnSpawn = false;
        encounter.avoidPlayerView = false;
        encounter.spawnInterval = 0.05f;
        encounter.loop = true;
        encounter.loopDelay = 4f;
        foreach (float x in new[] { -4.5f, -1.5f, 1.5f, 4.5f })
        {
            var point = new GameObject("Dogma");
            point.transform.SetParent(encounter.transform, false);
            point.transform.localPosition = new Vector3(x, 0f, 3.5f);
            point.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        encounter.waves = new[] { new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Manken"), count = 4, delay = 0.2f } };
        Pickup(ctx, "Cephane_Kan", new Vector3(-1f, 0f, -4.5f), PickupKind.Ammo, null);
        Pickup(ctx, "Bomba_Kan", new Vector3(1f, 0f, -4.5f), PickupKind.Grenade, null);
        ctx.Label("Hepsi ölünce 4 sn sonra yeniden gelirler · cesetler kalır", new Vector3(0f, 2.9f, ctx.Half - 0.3f));
    }

    private static void Pickup(VitrinContext ctx, string name, Vector3 position, PickupKind kind, WeaponData weapon)
    {
        ctx.Box("Masa_" + name, position + new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 0.7f), "M_LVL_Metal");
        var root = new GameObject("Al_" + name);
        root.transform.SetParent(ctx.Root, false);
        root.transform.localPosition = position + new Vector3(0f, 1.15f, 0f);
        bool small = kind == PickupKind.Ammo || kind == PickupKind.Grenade;
        GameObject visual = ctx.Box("Gorsel", Vector3.zero, small ? new Vector3(0.3f, 0.2f, 0.2f) : new Vector3(0.12f, 0.12f, 0.7f),
            kind == PickupKind.Grenade ? "M_LVL_Tehlike" : small ? "M_LVL_Tirmanma" : "M_LVL_Pervaz", root.transform);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        root.AddComponent<SphereCollider>().radius = 0.7f;
        var pickup = root.AddComponent<Pickup>();
        pickup.kind = kind;
        pickup.weapon = weapon;
        pickup.ammo = 60;
        // Weapons wait to be taken with F when the hands are full; ammo and grenades on touch.
        pickup.collectOnTouch = true;
        if (kind == PickupKind.Grenade) pickup.amount = 2;
        pickup.respawnSeconds = small ? 8f : 0f;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
    }

    [VitrinRoom(60, "ÇATIŞMA ARENASI\nİçeri gir: 2 asker siper alıp kuşatır, sonra koşucu ve patlayan gelir")]
    public static void Room_Arena(VitrinContext ctx)
    {
        // Cover from the prefab library; the builder gives it LD roles and cover points afterwards.
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(-4f, 0f, -1f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(3.5f, 0f, 0f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(0f, 0f, 2.5f));
        ctx.Library("07_Siper/KSA_Kasa_2", new Vector3(-5.5f, 0f, 4.5f));
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(5.5f, 0f, 4f));
        ctx.Library("07_Siper/KSA_Yigin_2Kat", new Vector3(0f, 0f, -4.5f));

        var trigger = new GameObject("Tetik_Giris");
        trigger.transform.SetParent(ctx.Root, false);
        trigger.transform.localPosition = new Vector3(0f, 1.5f, -6.5f);
        trigger.AddComponent<BoxCollider>().size = new Vector3(6f, 3f, 2f);
        var volume = trigger.AddComponent<TriggerVolume>();

        var encounter = new GameObject("Catisma").AddComponent<Encounter>();
        encounter.transform.SetParent(ctx.Root, false);
        encounter.transform.localPosition = new Vector3(0f, 0f, 6f);
        encounter.start = EncounterStart.OnTrigger;
        encounter.trigger = volume;
        foreach (Vector3 p in new[] { new Vector3(-6f, 0f, 1.5f), new Vector3(0f, 0f, 1.5f), new Vector3(6f, 0f, 1.5f) })
        {
            var point = new GameObject("Dogma");
            point.transform.SetParent(encounter.transform, false);
            point.transform.localPosition = p;
            point.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        encounter.waves = new[]
        {
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Asker"), count = 2, delay = 0.5f },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Kosucu"), count = 1, delay = 1.5f, waitForClear = false },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Patlayan"), count = 1, delay = 1f },
        };
        var cleared = encounter.gameObject.AddComponent<Feedback>();
        cleared.sound = JamKitAudioSetup.Cue("Kazanma");
        cleared.flashColor = new Color(1f, 0.9f, 0.6f, 0.3f);
        UnityEventTools.AddPersistentListener(encounter.onCleared, cleared.Play);

        // Explosive barrels near the spawn side: shoot one and the next goes too.
        ctx.Prefab(JamKitWeaponAssets.BarrelPath, new Vector3(-2.5f, 0f, 6.5f));
        ctx.Prefab(JamKitWeaponAssets.BarrelPath, new Vector3(-1.7f, 0f, 6.9f));
        ctx.Label("Patlayan variller", new Vector3(-2f, 2f, 6f));

        GameObject turret = ctx.Prefab($"{JamKitEnemyAssets.PrefabFolder}/Enemy_Taret.prefab", new Vector3(6.5f, 0f, 7f), 200f);
        if (turret != null) turret.name = "Taret";
        ctx.Label("Taret: göz (kırmızı) zayıf nokta", new Vector3(6.5f, 2.6f, 6f));
    }
}
