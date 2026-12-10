using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Level example: one mission through seven rooms against the elite squads. Each room teaches one
/// enemy type (its board says the tell and the counter), the later rooms mix them, the command
/// centre at the end is the exam. Rooms lock behind a door until cleared; the corridors between
/// them hold a checkpoint, supplies and the weapon that answers the next room.
/// </summary>
public static class OrnekSahne_Operasyon
{
    private const float DoorWidth = 2.2f, WallHeight = 5f;
    private const string Industrial = "Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/";

    public static void Build(VitrinContext ctx)
    {
        // ---- Start ----
        O.Floor(ctx, "Zemin_Baslangic", new Vector3(0f, 0f, -5f), new Vector2(10f, 10f));
        O.Wall(ctx, "Baslangic_Arka", new Vector3(-5f, 0f, -10f), new Vector3(5f, 0f, -10f), WallHeight);
        O.Wall(ctx, "Baslangic_Sol", new Vector3(-5f, 0f, -10f), new Vector3(-5f, 0f, 0f), WallHeight);
        O.Wall(ctx, "Baslangic_Sag", new Vector3(5f, 0f, -10f), new Vector3(5f, 0f, 0f), WallHeight);
        O.WallWithDoorway(ctx, "Baslangic_Cikis", new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), 0.5f, DoorWidth, WallHeight);
        O.Board(ctx, new Vector3(-2.6f, 0f, -1.2f), 0f, "OPERASYON: SEÇKİN TİMLER",
            "Yedi oda. Her oda yeni bir düşman türü öğretir; panosu uyarısını ve çaresini söyler.",
            "Oda temizlenmeden kapısı açılmaz. Aradaki koridorda kontrol noktası ve malzeme var.",
            "Hareket et: duran oyuncu vurulur. Nişanı uzun tutma: düşman fark eder.",
            "Silahlar 1-6, bomba Q, yakın dövüş V, fener L, eğilme Q / E.");
        O.Item(ctx, "Bomba_Baslangic", new Vector3(2.5f, 0.5f, -3f), PickupKind.Grenade, "M_LVL_Tehlike", new Vector3(0.25f, 0.25f, 0.25f)).amount = 2;

        // ---- 1. Contact: elite troopers ----
        Corridor(ctx, 0f, 4f);
        var temas = Room(ctx, "Temas", 4f, 30f, 11f,
            new[] { new Vector3(-8f, 0f, 27f), new Vector3(0f, 0f, 28f), new Vector3(8f, 0f, 27f) },
            ("Enemy_Asker", 3, 0.3f, true));
        Cover(ctx, ("07_Siper/KSA_Kasa_1.5", 0f, 13f), ("07_Siper/SPR_AlcakInce_4m", -7f, 18f), ("07_Siper/KSA_Yigin_2Kat", 7f, 17f),
            ("07_Siper/SPR_Alcak_2m", -5f, 25f), ("07_Siper/SPR_Alcak_2m", 5f, 25f));
        Props(ctx, ("AP_SPR_KumTorbasi_2m", -6f, 10f, 0f), ("AP_SPR_TaktikSiper_2m", 6f, 10f, 0f), ("AP_KSA_Uzun_2x1x1", 0f, 21f, 0f),
            ("AP_VRL_Varil", -10f, 28.5f, 0f), ("AP_PLT_Palet_Yuklu", 9.5f, 7f, 30f));
        RoomBoard(ctx, 4f, 11f, "1. TEMAS: TİM ASKERİ",
            "Siper alır, kuşatır, baskı ateşi açar. Nişan alınca yana yuvarlanır.",
            "Nişanı uzatma: ani ateş et ya da yuvarlanmayı harcatıp vur.",
            "Siperde başını kaldırmıyorsa bomba at (Q).");

        // ---- 2. Breachers ----
        Corridor(ctx, 30f, 34f, ("Can", PickupKind.Health), ("Cephane", PickupKind.Ammo));
        var kirici = Room(ctx, "Kirici", 34f, 56f, 8f,
            new[] { new Vector3(-5f, 0f, 53f), new Vector3(5f, 0f, 53f), new Vector3(0f, 0f, 54f) },
            ("Enemy_Hucumcu", 2, 0.3f, false), ("Enemy_Asker", 1, 0.6f, true));
        Pillars(ctx, new Vector2(-4f, 40f), new Vector2(4f, 40f), new Vector2(0f, 45f), new Vector2(-5f, 50f), new Vector2(5f, 50f));
        RoomBoard(ctx, 34f, 8f, "2. KAPI KIRICI",
            "Çömelip parlar, sonra 17 m/sn hızla üstüne atılıp pompalıyla vurur.",
            "Parlarken vur: vurulan atılamaz, sendeler. Ya da son anda yana adım at.",
            "Sütunlar atılma çizgisini keser.");

        // ---- 3. Sniper courtyard ----
        Corridor(ctx, 56f, 60f, ("Cephane", PickupKind.Ammo));
        O.WeaponPickup(ctx, "WPN_Sniper", new Vector3(-0.9f, 0.6f, 57.2f));
        O.WeaponPickup(ctx, "WPN_Magnum", new Vector3(0.9f, 0.6f, 57.2f));
        ctx.Box("Kule_Sol", new Vector3(-10f, 1.3f, 104f), new Vector3(4.5f, 2.6f, 4.5f), "M_LVL_Metal");
        ctx.Box("Kule_Sag", new Vector3(10f, 1.3f, 101f), new Vector3(4.5f, 2.6f, 4.5f), "M_LVL_Metal");
        var avlu = Room(ctx, "Avlu", 60f, 110f, 14f,
            new[] { new Vector3(-10f, 2.6f, 104f), new Vector3(10f, 2.6f, 101f), new Vector3(-4f, 0f, 92f), new Vector3(5f, 0f, 90f) },
            ("Enemy_KeskinNisanci", 2, 0.2f, false), ("Enemy_Asker", 2, 0.5f, true));
        avlu.fight.avoidPlayerView = false; // snipers on the towers, troopers on the ground
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = new Vector3(i % 2 == 0 ? -5f : 5f, 0f, 67f + i * 5.5f);
            if (i % 2 == 0) ctx.Prefab(Industrial + "AP_SPR_KumTorbasi_2m.prefab", at);
            else ctx.Library("07_Siper/SPR_AlcakInce_4m", at);
        }
        Props(ctx, ("AP_ARC_Kamyonet", 9.5f, 70f, 0f), ("AP_KNT_Konteyner_6m", -10.5f, 92f, 0f), ("AP_TNK_Yatay_Tank", 9f, 85f, 0f));
        Cover(ctx, ("07_Siper/KSA_Kasa_1.5", 0f, 75f), ("07_Siper/KSA_Yigin_2Kat", -11f, 82f), ("07_Siper/KSA_Yigin_2Kat", 11f, 78f), ("07_Siper/SPR_BetonBariyer_3m", 0f, 97f));
        ctx.Label("Kuleye merdiven yok: keskin nişancı sıçrayarak iner", new Vector3(0f, 3.2f, 108f), 0f, 0.03f);
        RoomBoard(ctx, 60f, 14f, "3. KESKİN NİŞANCI AVLUSU",
            "Kırmızı lazer kilitlenince ateş eder; düz koşanı önden vurur.",
            "Lazer kayarken siper al, zikzak koş, siperden sipere ilerle.",
            "Yaklaşınca geriye sıçrar. Koridordaki keskin nişancı tüfeğiyle karşılık ver.");

        // ---- 4. Grenadier bunker ----
        Corridor(ctx, 110f, 114f, ("Can", PickupKind.Health), ("Bomba", PickupKind.Grenade));
        O.WeaponPickup(ctx, "WPN_Roketatar", new Vector3(0.9f, 0.6f, 111.2f));
        var siginak = Room(ctx, "Siginak", 114f, 140f, 10f,
            new[] { new Vector3(-6f, 0f, 137f), new Vector3(6f, 0f, 137f), new Vector3(0f, 0f, 138f) },
            ("Enemy_Bombaci", 2, 0.3f, false), ("Enemy_Kalkanli", 1, 1.5f, true));
        Cover(ctx, ("07_Siper/SPR_BetonBariyer_3m", -6f, 134f), ("07_Siper/SPR_BetonBariyer_3m", 0f, 135f), ("07_Siper/SPR_BetonBariyer_3m", 6f, 134f),
            ("07_Siper/KSA_Kasa_1", -4f, 121f), ("07_Siper/KSA_Kasa_1.5", 5f, 123f), ("07_Siper/SPR_Alcak_L_2x2", -6f, 127f), ("07_Siper/SPR_Alcak_2m", 3f, 129f));
        RoomBoard(ctx, 114f, 10f, "4. TOPÇU SIĞINAĞI",
            "Topçu üç bombayı üst üste atar; bir yerde oyalanana hemen atar. Durma.",
            "Göğsündeki bomba kemerini vur: patlar, yanındakini de götürür.",
            "Kalkan Öncüsü kalkanla hücum eder: yana kaç, kalkan açıkken vur. Roket kalkanı açar.");

        // ---- 5. Dark warehouse: shadows and fanatics ----
        Corridor(ctx, 140f, 144f, ("Fener", PickupKind.Flashlight), ("Pil", PickupKind.Battery));
        ctx.Label("FENERİ AL (L): içerisi karanlık", new Vector3(0f, 2.6f, 143.6f), 0f, 0.03f);
        var depo = Room(ctx, "Depo", 144f, 170f, 10f,
            new[] { new Vector3(-7f, 0f, 167f), new Vector3(7f, 0f, 167f), new Vector3(0f, 0f, 168f) },
            ("Enemy_Kosucu", 2, 0.3f, true), ("Enemy_Patlayan", 2, 1f, true));
        ctx.Box("Depo_Tavan", new Vector3(0f, WallHeight, 157f), new Vector3(20.4f, 0.2f, 26.4f));
        var dark = O.Volume<LightingZone>(ctx, "Depo_Karanlik", new Vector3(0f, 2.4f, 157f), new Vector3(19.6f, 4.6f, 25.6f));
        dark.once = false;
        dark.ambient = 0.05f;
        // Warehouse aisles: shelves along the room, a forklift and pallets in the middle.
        for (int row = 0; row < 3; row++)
        for (int col = 0; col < 2; col++)
            ctx.Prefab(Industrial + "AP_RAF_Depo_3m_Y3.5.prefab", new Vector3(col == 0 ? -5.5f : 5.5f, 0f, 150f + row * 6.5f), 90f);
        Cover(ctx, ("07_Siper/KSA_Kasa_1", 0f, 153f), ("07_Siper/KSA_Kasa_1.5", -1f, 161f));
        Props(ctx, ("AP_FRK_Forklift", 1.5f, 157f, 20f), ("AP_PLT_Palet_Yuklu", -8.5f, 166f, 0f), ("AP_PLT_Palet_Yuklu", 8.5f, 147.5f, 90f));
        RoomBoard(ctx, 144f, 10f, "5. KARANLIK DEPO: GÖLGE VE FANATİK",
            "Gölge görünmez: kırmızı göz parıltısı ve ayak sesi ele verir.",
            "Fener ışığında görünür, saldırmadan bir an önce belirir: pompalı.",
            "Fanatik bip sesiyle sıçrayıp patlar: uzaktan vur, kalabalıkta patlat.");

        // ---- 6. Rooftops: leapers ----
        Corridor(ctx, 170f, 174f, ("Can", PickupKind.Health), ("Cephane", PickupKind.Ammo));
        var catilar = Room(ctx, "Catilar", 174f, 200f, 12f,
            new[] { new Vector3(-8f, 0f, 197f), new Vector3(8f, 0f, 197f), new Vector3(0f, 0f, 198f) },
            ("Enemy_Sicrayan", 2, 0.3f, false), ("Enemy_Asker", 1, 0.8f, true));
        ctx.Box("Cati_1", new Vector3(-7f, 0.75f, 182f), new Vector3(5f, 1.5f, 5f), "M_LVL_SiperYuksek");
        ctx.Box("Cati_2", new Vector3(7.5f, 1.5f, 188f), new Vector3(5f, 3f, 5f), "M_LVL_SiperYuksek");
        ctx.Box("Cati_3", new Vector3(-6f, 1.5f, 195f), new Vector3(6f, 3f, 4f), "M_LVL_SiperYuksek");
        Cover(ctx, ("07_Siper/SPR_Alcak_2m", 2f, 181f), ("07_Siper/KSA_Kasa_1", 4f, 195f));
        Props(ctx, ("AP_SPR_KumTorbasi_2m", 0f, 190f, 0f), ("AP_MKN_Jenerator", 9f, 196f, 0f), ("AP_VRL_Varil", -10.5f, 176.5f, 0f));
        RoomBoard(ctx, 174f, 12f, "6. ÇATILAR: SIÇRAYAN",
            "Yandan ve tepeden sıçrayarak gelir, iner inmez tarar.",
            "Havadayken yön değiştiremez ve ateş edemez: havada vur.",
            "Havada vurulan kötü iner ve sendeler.");

        // ---- 7. Command centre: the exam ----
        Corridor(ctx, 200f, 204f, ("Can", PickupKind.Health), ("Cephane", PickupKind.Ammo), ("Bomba", PickupKind.Grenade));
        var merkez = Room(ctx, "Merkez", 204f, 244f, 15f,
            new[] { new Vector3(0f, 0f, 241f), new Vector3(-9f, 0f, 236f), new Vector3(9f, 0f, 236f), new Vector3(-4f, 0f, 238f), new Vector3(4f, 0f, 238f) },
            ("Enemy_Komutan", 1, 0.2f, false), ("Enemy_Agir", 1, 0.3f, false), ("Enemy_Asker", 2, 0.3f, true),
            ("Enemy_Sicrayan", 2, 1.5f, false), ("Enemy_Patlayan", 2, 0.8f, false), ("Enemy_Kalkanli", 1, 0.5f, true));
        merkez.fight.avoidPlayerView = false; // the commander at the back, the heavy in front of him
        Cover(ctx, ("07_Siper/SPR_BetonBariyer_3m", -4f, 238f), ("07_Siper/SPR_BetonBariyer_3m", 4f, 238f), ("07_Siper/KSA_Yigin_2Kat", 0f, 233f),
            ("07_Siper/KSA_Kasa_1.5", 0f, 216f), ("07_Siper/SPR_AlcakInce_4m", -6f, 222f), ("07_Siper/SPR_AlcakInce_4m", 6f, 224f));
        Props(ctx, ("AP_SPR_KumTorbasi_2m", -9f, 212f, 0f), ("AP_SPR_KumTorbasi_2m", 9f, 212f, 0f), ("AP_KNT_Konteyner_6m", -12f, 227f, 0f),
            ("AP_KNT_Konteyner_6m", 12f, 225f, 0f), ("AP_TNK_Yatay_Tank", 0f, 228f, 90f), ("AP_MKN_Jenerator", 8f, 241.5f, 0f),
            ("AP_SPR_YuksekBariyer_2m", -9f, 240f, 0f));
        RoomBoard(ctx, 204f, 15f, "7. KOMUTA MERKEZİ",
            "Komutan yaşadıkça takım hızlı düşünür ve isabetli vurur: önce onu indir.",
            "Ağır'ın namlusu dönerken saklan; ısınınca sırtındaki soğutucuyu vur.",
            "Sonra sıçrayanlar, fanatikler ve kalkan gelir: hepsini birlikte çöz.");

        // ---- Exit ----
        O.Floor(ctx, "Zemin_Cikis", new Vector3(0f, 0f, 250f), new Vector2(10f, 12f));
        O.Wall(ctx, "Cikis_Sol", new Vector3(-5f, 0f, 244f), new Vector3(-5f, 0f, 256f), WallHeight);
        O.Wall(ctx, "Cikis_Sag", new Vector3(5f, 0f, 244f), new Vector3(5f, 0f, 256f), WallHeight);
        O.Wall(ctx, "Cikis_Son", new Vector3(-5f, 0f, 256f), new Vector3(5f, 0f, 256f), WallHeight);
        TriggerVolume goal = O.Volume<TriggerVolume>(ctx, "Hedef_Cikis", new Vector3(0f, 1.5f, 252f), new Vector3(8f, 3f, 4f));
        ctx.Box("Hedef_Isareti", new Vector3(0f, 0.02f, 252f), new Vector3(3f, 0.04f, 3f), "M_LVL_Tirmanma");
        ctx.Label(ctx.Title, new Vector3(0f, 4.3f, 255.7f), 0f, 0.08f);

        var objectives = new GameObject("Gorevler").AddComponent<ObjectiveSequence>();
        objectives.transform.SetParent(ctx.Root, false);
        objectives.winWhenDone = true;
        objectives.winReason = "Operasyon tamamlandı";
        objectives.stepSound = JamKitAudioSetup.Cue("Gorev_Tamam");
        objectives.steps = new[]
        {
            Step("Temas: tim askerlerini temizle", temas.cleared),
            Step("Kapı kırıcıları durdur", kirici.cleared),
            Step("Avluyu geç: keskin nişancıları indir", avlu.cleared),
            Step("Sığınağı temizle", siginak.cleared),
            Step("Karanlık depoyu temizle", depo.cleared),
            Step("Çatıları temizle", catilar.cleared),
            Step("Komuta merkezini düşür", merkez.cleared),
            new ObjectiveSequence.Step { text = "Çıkışa ulaş", kind = ObjectiveKind.ReachArea, area = goal, marker = goal.transform },
        };
    }

    private static ObjectiveSequence.Step Step(string text, GameSignal signal) =>
        new ObjectiveSequence.Step { text = text, kind = ObjectiveKind.Signal, signal = signal };

    /// <summary>
    /// One room from z0 to z1, ±halfWidth wide: open doorway in, doorway out (with a door that opens when
    /// the room is cleared), an entry trigger that starts the room's waves, a signal for the objectives.
    /// </summary>
    private static (Encounter fight, GameSignal cleared) Room(VitrinContext ctx, string id, float z0, float z1, float halfWidth,
        Vector3[] spawns, params (string prefab, int count, float delay, bool waitForClear)[] waves)
    {
        O.Floor(ctx, "Zemin_" + id, new Vector3(0f, 0f, (z0 + z1) * 0.5f), new Vector2(halfWidth * 2f, z1 - z0));
        O.Wall(ctx, id + "_Sol", new Vector3(-halfWidth, 0f, z0), new Vector3(-halfWidth, 0f, z1), WallHeight);
        O.Wall(ctx, id + "_Sag", new Vector3(halfWidth, 0f, z0), new Vector3(halfWidth, 0f, z1), WallHeight);
        O.WallWithDoorway(ctx, id + "_Giris", new Vector3(-halfWidth, 0f, z0), new Vector3(halfWidth, 0f, z0), 0.5f, DoorWidth, WallHeight);
        O.WallWithDoorway(ctx, id + "_Cikis", new Vector3(-halfWidth, 0f, z1), new Vector3(halfWidth, 0f, z1), 0.5f, DoorWidth, WallHeight);

        // The fight starts a few steps in, after the room's board.
        TriggerVolume entry = O.Volume<TriggerVolume>(ctx, "Tetik_" + id, new Vector3(0f, 1.5f, z0 + 6.5f), new Vector3(halfWidth * 2f - 1f, 3f, 2f));
        Encounter fight = O.Fight(ctx, "Catisma_" + id, Vector3.zero, entry, spawns, waves);
        fight.resetOnPlayerDeath = true; // dying resets the room (Doom-style): respawn in the corridor, walk in, try again
        GameSignal cleared = O.Signal("SIG_Operasyon_" + id);
        O.OnCleared(fight, cleared.Raise);
        var feedback = fight.gameObject.AddComponent<Feedback>();
        feedback.sound = JamKitAudioSetup.Cue("Gorev_Tamam");
        feedback.flashColor = new Color(1f, 0.9f, 0.6f, 0.25f);
        O.OnCleared(fight, feedback.Play);
        Door exit = O.SlidingDoor(ctx, "Kapi_" + id, new Vector3(0f, 0f, z1), 0f, DoorWidth);
        exit.interactable = false;
        exit.lockedMessage = "Önce odayı temizle";
        O.OnCleared(fight, exit.Open);
        return (fight, cleared);
    }

    /// <summary>A short corridor between rooms: checkpoint and supplies.</summary>
    private static void Corridor(VitrinContext ctx, float z0, float z1, params (string name, PickupKind kind)[] supplies)
    {
        O.Floor(ctx, $"Zemin_Koridor_{z0:0}", new Vector3(0f, 0f, (z0 + z1) * 0.5f), new Vector2(3.6f, z1 - z0));
        O.Wall(ctx, $"Koridor_{z0:0}_Sol", new Vector3(-1.8f, 0f, z0), new Vector3(-1.8f, 0f, z1), WallHeight);
        O.Wall(ctx, $"Koridor_{z0:0}_Sag", new Vector3(1.8f, 0f, z0), new Vector3(1.8f, 0f, z1), WallHeight);
        O.Volume<CheckpointVolume>(ctx, $"Kontrol_{z0:0}", new Vector3(0f, 1.5f, (z0 + z1) * 0.5f), new Vector3(3.4f, 3f, z1 - z0 - 0.4f));
        for (int i = 0; i < supplies.Length; i++)
        {
            Vector3 at = new Vector3(i % 2 == 0 ? -1.1f : 1.1f, 0.5f, z0 + 1.2f + (i / 2) * 1.4f);
            (string name, PickupKind kind) = supplies[i];
            string material = kind == PickupKind.Health ? "M_LVL_Bitki" : kind == PickupKind.Grenade ? "M_LVL_Tehlike" : kind == PickupKind.Ammo ? "M_LVL_Tirmanma" : "M_LVL_Esya";
            Vector3 size = kind == PickupKind.Health ? new Vector3(0.4f, 0.3f, 0.4f) : kind == PickupKind.Flashlight ? new Vector3(0.15f, 0.15f, 0.35f) : new Vector3(0.28f, 0.22f, 0.22f);
            Pickup pickup = O.Item(ctx, $"{name}_{z0:0}", at, kind, material, size);
            if (kind == PickupKind.Health) pickup.healAmount = 50f;
            if (kind == PickupKind.Grenade) pickup.amount = 2;
        }
    }

    private static void Cover(VitrinContext ctx, params (string piece, float x, float z)[] pieces)
    {
        foreach ((string piece, float x, float z) in pieces) ctx.Library(piece, new Vector3(x, 0f, z));
    }

    /// <summary>AssetPack industrial props (cover, vehicles, tanks) at (x, z) with a yaw.</summary>
    private static void Props(VitrinContext ctx, params (string prefab, float x, float z, float yaw)[] props)
    {
        foreach ((string prefab, float x, float z, float yaw) in props) ctx.Prefab($"{Industrial}{prefab}.prefab", new Vector3(x, 0f, z), yaw);
    }

    private static void Pillars(VitrinContext ctx, params Vector2[] at)
    {
        for (int i = 0; i < at.Length; i++)
            ctx.Box("Sutun_" + i, new Vector3(at[i].x, 1.6f, at[i].y), new Vector3(1.2f, 3.2f, 1.2f), "M_LVL_SiperYuksek");
    }

    /// <summary>The room's lesson on a board a few steps inside, facing the player coming in (before the fight starts).</summary>
    private static void RoomBoard(VitrinContext ctx, float z0, float halfWidth, string title, params string[] lines) =>
        O.Board(ctx, new Vector3(-Mathf.Min(halfWidth - 2.5f, 5f), 0f, z0 + 4.5f), 0f, title, lines);
}
