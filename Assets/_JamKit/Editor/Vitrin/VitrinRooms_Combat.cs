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

    [VitrinRoom(51, "UZUN ATIŞ POLİGONU\nSağdaki şeritte 10, 25 ve 50 m'de mankenler · keskin nişancıda sağ tık dürbün, Shift nefes tut · tabela son isabeti yazar · ayar: Silah ve Vuruş Atölyesi")]
    public static void Room_Poligon(VitrinContext ctx)
    {
        // The right wall opens onto a long lane.
        float h = ctx.Half, wall = 3.5f, t = 0.25f, laneHalf = 2.5f, laneLength = 56f;
        Transform right = ctx.Root.Find("Duvar_Sag");
        if (right != null) Object.DestroyImmediate(right.gameObject);
        float piece = h - laneHalf;
        ctx.Box("Duvar_Sag_On", new Vector3(h, wall * 0.5f, laneHalf + piece * 0.5f), new Vector3(t, wall, piece));
        ctx.Box("Duvar_Sag_Arka", new Vector3(h, wall * 0.5f, -laneHalf - piece * 0.5f), new Vector3(t, wall, piece));
        float center = h + laneLength * 0.5f;
        ctx.Box("Serit_Zemin", new Vector3(center, -0.1f, 0f), new Vector3(laneLength, 0.2f, laneHalf * 2f), "M_LVL_Zemin");
        ctx.Box("Serit_Sol", new Vector3(center, wall * 0.5f, laneHalf), new Vector3(laneLength, wall, t));
        ctx.Box("Serit_Sag", new Vector3(center, wall * 0.5f, -laneHalf), new Vector3(laneLength, wall, t));
        ctx.Box("Serit_Son", new Vector3(h + laneLength, wall * 0.75f, 0f), new Vector3(t, wall * 1.5f, laneHalf * 2f));

        // Firing line with a waist-high bench; the workshop's "Poligona git" lands here.
        const float line = 4f;
        var marker = new GameObject(WeaponWorkshopWindow.RangeMarker);
        marker.transform.SetParent(ctx.Root, false);
        marker.transform.localPosition = new Vector3(line, 0f, 0f);
        marker.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        ctx.Box("Tezgah", new Vector3(line + 0.9f, 0.45f, 0f), new Vector3(0.5f, 0.9f, 3f), "M_LVL_Metal");

        (float distance, float z)[] targets = { (10f, -1.2f), (25f, 0f), (50f, 1.2f) };
        foreach ((float distance, float z) in targets)
        {
            var encounter = new GameObject($"Manken_{distance:0}m").AddComponent<Encounter>();
            encounter.transform.SetParent(ctx.Root, false);
            encounter.transform.localPosition = new Vector3(line + distance, 0f, z);
            encounter.start = EncounterStart.OnStart;
            encounter.engageOnSpawn = false;
            encounter.avoidPlayerView = false;
            encounter.loop = true;
            encounter.loopDelay = 2.5f;
            var point = new GameObject("Dogma");
            point.transform.SetParent(encounter.transform, false);
            point.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            encounter.waves = new[] { new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Manken"), count = 1, delay = 0.2f } };
            // AssetPack distance sign over the target (its face looks down the lane, back towards the firing line).
            float scale = 1f + distance / 40f;
            GameObject sign = ctx.Prefab($"{KitArt.Pack}Prefabs/11_Tabela_Isaret/AP_SGN_Mesafe_{distance:0}m.prefab", new Vector3(line + distance, 2.25f + 0.47f * scale, z), 90f);
            if (sign != null) sign.transform.localScale = Vector3.one * scale;
            else ctx.Label($"{distance:0} m", new Vector3(line + distance, 2.5f, z), 90f, 0.04f * (1f + distance / 12f));
        }

        GameObject board = ctx.Label("Mankenlerden birini vur", new Vector3(line + 6f, 3f, 0f), 90f, 0.025f);
        board.name = "Poligon_Tabela";
        var readout = board.AddComponent<RangeReadout>();
        readout.text = board.GetComponent<TextMesh>();
        readout.area = new Bounds(new Vector3(laneLength * 0.5f - 1f, -2f, 0f), new Vector3(laneLength + 4f, 4f, laneHalf * 2f));

        (string id, string file)[] guns = { ("Sniper_Poligon", "WPN_Sniper"), ("Magnum_Poligon", "WPN_Magnum"), ("Taramali_Poligon", "WPN_Taramali") };
        for (int i = 0; i < guns.Length; i++)
        {
            WeaponData w = JamKitWeaponAssets.Get(guns[i].file);
            Vector3 at = new Vector3(-5.5f + i * 2.2f, 0f, 4.5f);
            Pickup(ctx, guns[i].id, at, PickupKind.Weapon, w);
            if (w != null) ctx.Label(w.displayName, at + new Vector3(0f, 1.75f, -0.45f), 0f, 0.035f);
        }
        Pickup(ctx, "Cephane_Poligon", new Vector3(1.1f, 0f, 4.5f), PickupKind.Ammo, null);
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

    [VitrinRoom(60, "ÇATIŞMA ARENASI\nİçeri gir: 2 Tim Askeri siper alıp kuşatır, sonra görünmez Gölge ve Fanatik gelir · Gölge'ye fener, Fanatik'e uzaktan ateş")]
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

    [VitrinRoom(61, "DÜŞMAN TÜRLERİ\nOn seçkin tim türü: saldırmazlar, vurulunca tepki verir · kalkanı, zırhı, bomba kemerini ve soğutucuyu burada dene · tam rehber: Ornek_Dusmanlar")]
    public static void Room_Galeri(VitrinContext ctx)
    {
        var types = JamKitEnemyAssets.Types;
        for (int i = 0; i < types.Length; i++)
        {
            int row = i / 5, column = i % 5;
            Vector3 at = new Vector3(-5.8f + column * 2.9f, 0f, 0.5f + row * 4.5f);
            GameObject enemy = ctx.Prefab($"{JamKitEnemyAssets.PrefabFolder}/{types[i].prefab}.prefab", at, 180f);
            if (enemy == null) continue;
            enemy.GetComponent<EnemyBrain>().dormant = true;
            ctx.Label(types[i].title, at + new Vector3(0f, 2.55f, -0.4f), 0f, 0.05f);
            ctx.Label(Wrap(types[i].tip, 22), at + new Vector3(0f, 2.15f, -0.4f), 0f, 0.022f);
        }
    }

    [VitrinRoom(62, "TAKIM SAVAŞI\nİçeri gir: Tim Askerleri, Kapı Kırıcı, Topçu ve Keskin Nişancı birlikte plan yapar; sonra Kalkan Öncüsü ve Ağır Makineli gelir · başlarının üstündeki yazılar planı söyler")]
    public static void Room_TakimSavasi(VitrinContext ctx)
    {
        // Player side, middle and enemy side cover from the prefab library.
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(-3.2f, 0f, -3.5f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(3.2f, 0f, -3.5f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(0f, 0f, 0f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(-5.2f, 0f, 1f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(5.2f, 0f, 1.5f));
        ctx.Library("07_Siper/SPR_AlcakInce_4m", new Vector3(0f, 0f, 4f));
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(-5.6f, 0f, 5.2f));
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(5.8f, 0f, 5.6f));
        ctx.Library("07_Siper/KSA_Yigin_2Kat", new Vector3(-2.6f, 0f, 6.6f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(3f, 0f, 6.8f));

        var trigger = new GameObject("Tetik_Giris");
        trigger.transform.SetParent(ctx.Root, false);
        trigger.transform.localPosition = new Vector3(0f, 1.5f, -6f);
        trigger.AddComponent<BoxCollider>().size = new Vector3(8f, 3f, 2f);
        var volume = trigger.AddComponent<TriggerVolume>();

        var encounter = new GameObject("Takim").AddComponent<Encounter>();
        encounter.transform.SetParent(ctx.Root, false);
        encounter.transform.localPosition = new Vector3(0f, 0f, 7f);
        encounter.start = EncounterStart.OnTrigger;
        encounter.trigger = volume;
        encounter.spawnInterval = 0.3f;
        foreach (Vector3 p in new[] { new Vector3(-6.4f, 0f, 0.4f), new Vector3(-1f, 0f, 0.6f), new Vector3(1.5f, 0f, 0.6f), new Vector3(6.4f, 0f, 0.4f) })
        {
            var point = new GameObject("Dogma");
            point.transform.SetParent(encounter.transform, false);
            point.transform.localPosition = p;
            point.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        encounter.waves = new[]
        {
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Asker"), count = 2, delay = 0.5f, waitForClear = false },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Hucumcu"), count = 1, delay = 0.4f, waitForClear = false },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Bombaci"), count = 1, delay = 0.4f, waitForClear = false },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_KeskinNisanci"), count = 1, delay = 0.4f },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Kalkanli"), count = 1, delay = 2f, waitForClear = false },
            new Encounter.Wave { prefab = JamKitEnemyAssets.Prefab("Enemy_Agir"), count = 1, delay = 1f },
        };
        var cleared = encounter.gameObject.AddComponent<Feedback>();
        cleared.sound = JamKitAudioSetup.Cue("Kazanma");
        cleared.flashColor = new Color(1f, 0.9f, 0.6f, 0.3f);
        UnityEventTools.AddPersistentListener(encounter.onCleared, cleared.Play);

        Pickup(ctx, "Cephane_Takim", new Vector3(-6.4f, 0f, -6.2f), PickupKind.Ammo, null);
        Pickup(ctx, "Bomba_Takim", new Vector3(6.4f, 0f, -6.2f), PickupKind.Grenade, null);
        ctx.Label("Aynı siperde oyalanma: Topçu seni oradan bombayla çıkarır", new Vector3(0f, 2.9f, -4.6f), 0f, 0.035f);
    }

    private static string Wrap(string text, int width)
    {
        var lines = new System.Text.StringBuilder();
        int column = 0;
        foreach (string word in text.Split(' '))
        {
            if (column > 0 && column + word.Length > width)
            {
                lines.Append('\n');
                column = 0;
            }
            else if (column > 0)
            {
                lines.Append(' ');
                column++;
            }
            lines.Append(word);
            column += word.Length;
        }
        return lines.ToString();
    }
}
