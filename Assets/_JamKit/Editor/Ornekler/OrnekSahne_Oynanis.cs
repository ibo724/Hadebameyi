using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Game dev example: a whole quest loop without code. Take the card, open the door, clear the arena,
/// reach the exit. A counter puzzle opens a supply closet. Boards explain every connection.
/// </summary>
public static class OrnekSahne_Oynanis
{
    private const string Moving = "Assets/_JamKit/AssetPack/Prefabs/09_Hareketli_Hazir/";

    /// <summary>
    /// East wing: AssetPack moving props driven by Animatör Parametresi from buttons and triggers:
    /// a barrier, a laser door guarding grenades, a chest that opens when you come close, a lift to a ledge.
    /// </summary>
    private static void MovingProps(VitrinContext ctx)
    {
        O.Floor(ctx, "Zemin_Kanat", new Vector3(13f, 0f, 0f), new Vector2(12f, 14f));
        O.Wall(ctx, "Kanat_Arka", new Vector3(7f, 0f, -7f), new Vector3(19f, 0f, -7f));
        O.Wall(ctx, "Kanat_On", new Vector3(11f, 0f, 7f), new Vector3(19f, 0f, 7f));
        O.Wall(ctx, "Kanat_Dis", new Vector3(19f, 0f, -7f), new Vector3(19f, 0f, 7f));

        // Barrier arm on a button.
        AnimatorParameter barrier = Animated(ctx, "ANM_AP_Bariyer_Kollu", new Vector3(8f, 0f, -5.5f), 0f, "Acik");
        Interactable barrierButton = O.Button(ctx, "Dugme_Bariyer", new Vector3(8.2f, 0f, -2.5f), "Bariyeri aç / kapa");
        UnityEventTools.AddPersistentListener(barrierButton.onInteract, barrier.Toggle);

        // Laser door in a niche: grenades behind the beams.
        O.Wall(ctx, "Nis_Sol", new Vector3(14.6f, 0f, -7f), new Vector3(14.6f, 0f, -4.6f));
        O.Wall(ctx, "Nis_Sag", new Vector3(17.4f, 0f, -7f), new Vector3(17.4f, 0f, -4.6f));
        AnimatorParameter laser = Animated(ctx, "ANM_AP_LazerKapi", new Vector3(16f, 0f, -4.6f), 0f, "Acik");
        var beams = new System.Collections.Generic.List<Collider>();
        foreach (Collider c in laser.GetComponentsInChildren<Collider>()) if (c.name == "Beams") beams.Add(c);
        laser.blockWhileFalse = beams.ToArray();
        laser.onSound = JamKitAudioSetup.Cue("Elektrik");
        Interactable laserButton = O.Button(ctx, "Dugme_Lazer", new Vector3(13f, 0f, -3f), "Lazeri kapat / aç");
        UnityEventTools.AddPersistentListener(laserButton.onInteract, laser.Toggle);
        Pickup grenades = O.Item(ctx, "Bomba_Lazer", new Vector3(16f, 0.5f, -6f), PickupKind.Grenade, "M_LVL_Tehlike", new Vector3(0.25f, 0.25f, 0.25f));
        grenades.amount = 2;

        // A chest that opens when the player comes close, with a health pack that appears then.
        AnimatorParameter chest = Animated(ctx, "ANM_AP_HazineSandigi", new Vector3(17.5f, 0f, 0.5f), -90f, "Acik");
        TriggerVolume near = O.Volume<TriggerVolume>(ctx, "Sandik_Yakini", new Vector3(16.8f, 1f, 0.5f), new Vector3(3f, 2f, 3f));
        near.once = false;
        UnityEventTools.AddPersistentListener(near.onEnter, chest.SetTrue);
        UnityEventTools.AddPersistentListener(near.onExit, chest.SetFalse);
        Pickup health = O.Item(ctx, "Can_Sandik", new Vector3(16.3f, 0.5f, 0.5f), PickupKind.Health, "M_LVL_Bitki", new Vector3(0.4f, 0.3f, 0.4f));
        health.healAmount = 50f;
        health.gameObject.SetActive(false);
        UnityEventTools.AddBoolPersistentListener(near.onEnter, health.gameObject.SetActive, true);

        // A lift: stand on it a second and it rises 4 m to the ledge; the button up there sends it down.
        AnimatorParameter lift = Animated(ctx, "ANM_AP_Asansor_Platform", new Vector3(10.5f, 0f, 4f), 0f, "Yukari");
        TriggerVolume ride = O.Volume<TriggerVolume>(ctx, "Asansor_Bin", new Vector3(10.5f, 1f, 4f), new Vector3(3.4f, 2f, 3.4f));
        ride.once = false;
        ride.staySeconds = 1f;
        UnityEventTools.AddPersistentListener(ride.onStay, lift.SetTrue);
        ctx.Box("Cikinti", new Vector3(15.75f, 2f, 4.5f), new Vector3(6.5f, 4f, 5f), "M_LVL_SiperYuksek");
        Interactable down = O.Button(ctx, "Dugme_Asansor_Asagi", new Vector3(14f, 4f, 3f), "Asansörü indir");
        UnityEventTools.AddPersistentListener(down.onInteract, lift.SetFalse);
        Interactable call = O.Button(ctx, "Dugme_Asansor", new Vector3(8f, 0f, 1.2f), "Asansör");
        UnityEventTools.AddPersistentListener(call.onInteract, lift.Toggle);
        Pickup ammo = O.Item(ctx, "Cephane_Cikinti", new Vector3(17.5f, 4.6f, 5.5f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
        ammo.ammo = 60;

        O.Board(ctx, new Vector3(13f, 0f, -1.2f), 0f, "HAREKETLİ PROP'LAR (AssetPack 09)",
            "Her birinde bir Animator ve tek parametre var: lazer kapı, bariyer, sandık 'Acik'; asansör 'Yukari'.",
            "Animatör Parametresi bileşeni olaylardan sürer: SetTrue, SetFalse, Toggle, Fire.",
            "Düğme -> Toggle; yakınlık tetiği -> SetTrue / SetFalse; platformda 1 sn dur -> SetTrue.",
            "Lazer kapıda 'Yanlışken engelle': ışınlar açıkken geçilmez, kapanınca geçilir.",
            "Hepsi: Assets/_JamKit/AssetPack/Prefabs/09_Hareketli_Hazir.");
    }

    /// <summary>
    /// South corridor behind the spawn: the second set of AssetPack moving props. A spinning laser trap
    /// (Acik, starts on, hurts on touch), a bridge over a trench that gives way when you stand on it
    /// (trigger Coktu; a button repairs it with Animator.Rebind) and a shutter gate (Acik) to the reward.
    /// </summary>
    private static void TrapCorridor(VitrinContext ctx)
    {
        const float half = 3f, start = -7f, end = -25f, pitNear = -12.7f, pitFar = -16.3f, pitDepth = 0.9f;
        float pitMid = (pitNear + pitFar) * 0.5f;
        O.Floor(ctx, "Zemin_Tuzak_1", new Vector3(0f, 0f, (start + pitNear) * 0.5f), new Vector2(half * 2f, start - pitNear));
        O.Floor(ctx, "Zemin_Hendek", new Vector3(0f, -pitDepth, pitMid), new Vector2(half * 2f, pitNear - pitFar));
        O.Floor(ctx, "Zemin_Tuzak_2", new Vector3(0f, 0f, (pitFar + end) * 0.5f), new Vector2(half * 2f, pitFar - end));
        ctx.Box("Hendek_On", new Vector3(0f, -pitDepth * 0.5f, pitNear + 0.1f), new Vector3(half * 2f, pitDepth, 0.2f), "M_LVL_Duvar");
        ctx.Box("Hendek_Arka", new Vector3(0f, -pitDepth * 0.5f, pitFar - 0.1f), new Vector3(half * 2f, pitDepth, 0.2f), "M_LVL_Duvar");
        ctx.Box("Hendek_Sol", new Vector3(-half, -pitDepth * 0.5f, pitMid), new Vector3(0.25f, pitDepth, pitNear - pitFar), "M_LVL_Duvar");
        ctx.Box("Hendek_Sag", new Vector3(half, -pitDepth * 0.5f, pitMid), new Vector3(0.25f, pitDepth, pitNear - pitFar), "M_LVL_Duvar");
        O.Wall(ctx, "Tuzak_Sol", new Vector3(-half, 0f, start), new Vector3(-half, 0f, end));
        O.Wall(ctx, "Tuzak_Sag", new Vector3(half, 0f, start), new Vector3(half, 0f, end));
        O.Wall(ctx, "Tuzak_Son", new Vector3(-half, 0f, end), new Vector3(half, 0f, end));
        ctx.Label("TUZAK KORİDORU\nlazer · çöken köprü · kepenk", new Vector3(0f, 2.95f, start + 0.15f), 180f, 0.04f);

        // Spinning laser: the beam sweeps at 1.1 m, so time the gap; touching it hurts (Hasar Hacmi on the beam).
        AnimatorParameter laser = Animated(ctx, "ANM_AP_LazerTuzak", new Vector3(0f, 0f, -9.8f), 0f, "Acik");
        laser.startValue = true;
        laser.onSound = JamKitAudioSetup.Cue("Elektrik");
        foreach (BoxCollider beam in laser.GetComponentsInChildren<BoxCollider>())
        {
            if (beam.name != "Beams") continue;
            // The beam hurts instead of blocking. The hurt box is a child (a trigger lives on the Trigger layer,
            // which the camera does not draw), thicker than the drawn beam so a fast sweep still touches.
            beam.enabled = false;
            var hurt = new GameObject("Isin_Hasar");
            hurt.transform.SetParent(beam.transform, false);
            var box = hurt.AddComponent<BoxCollider>();
            box.center = beam.center;
            box.size = new Vector3(beam.size.x, 0.4f, 0.3f);
            hurt.AddComponent<Rigidbody>().isKinematic = true; // a moving trigger
            var burn = hurt.AddComponent<DamageZone>();
            burn.filter = TriggerFilter.Player;
            burn.type = DamageType.Environment;
            burn.damagePerSecond = 60f; // about 15–30 per pass
            burn.tick = 0.25f;
        }
        Interactable laserButton = O.Button(ctx, "Dugme_Lazer_Tuzak", new Vector3(-2.3f, 0f, -7.7f), "Lazer tuzağını kapat / aç");
        UnityEventTools.AddPersistentListener(laserButton.onInteract, laser.Toggle);

        // Bridge over the trench: stand on it half a second and it gives way (0.9 m drop, jump out at the far end).
        AnimatorParameter bridge = Animated(ctx, "ANM_AP_CokenKopru", new Vector3(0f, 0f, pitMid), 90f, "Coktu");
        bridge.onSound = JamKitAudioSetup.Cue("Isabet_Metal");
        TriggerVolume onBridge = O.Volume<TriggerVolume>(ctx, "Kopru_Ustu", new Vector3(0f, 1f, pitMid), new Vector3(2f, 2f, 3f));
        onBridge.once = false;
        onBridge.staySeconds = 0.5f;
        UnityEventTools.AddPersistentListener(onBridge.onStay, bridge.Fire);
        Interactable repair = O.Button(ctx, "Dugme_Kopru_Onar", new Vector3(2.3f, 0f, pitNear + 0.9f), "Köprüyü onar");
        Animator bridgeAnimator = bridge.GetComponentInChildren<Animator>();
        if (bridgeAnimator != null) UnityEventTools.AddPersistentListener(repair.onInteract, bridgeAnimator.Rebind);

        // Shutter gate to the reward: a button on each side.
        const float gate = -19f;
        AnimatorParameter shutter = Animated(ctx, "ANM_AP_KepenkKapi", new Vector3(0f, 0f, gate), 0f, "Acik");
        shutter.onSound = shutter.offSound = JamKitAudioSetup.Cue("Kapi");
        O.Wall(ctx, "Kepenk_Sol", new Vector3(-half, 0f, gate), new Vector3(-1.64f, 0f, gate));
        O.Wall(ctx, "Kepenk_Sag", new Vector3(1.64f, 0f, gate), new Vector3(half, 0f, gate));
        ctx.Box("Kepenk_Lento", new Vector3(0f, 3.35f, gate), new Vector3(3.28f, 0.3f, 0.25f));
        Interactable open = O.Button(ctx, "Dugme_Kepenk", new Vector3(2.3f, 0f, gate + 1.2f), "Kepengi aç / kapa");
        UnityEventTools.AddPersistentListener(open.onInteract, shutter.Toggle);
        Interactable back = O.Button(ctx, "Dugme_Kepenk_Ic", new Vector3(-2.3f, 0f, gate - 1.2f), "Kepengi aç / kapa");
        UnityEventTools.AddPersistentListener(back.onInteract, shutter.Toggle);

        Pickup health = O.Item(ctx, "Can_Tuzak", new Vector3(-1f, 0.5f, -23.5f), PickupKind.Health, "M_LVL_Bitki", new Vector3(0.4f, 0.3f, 0.4f));
        health.healAmount = 50f;
        Pickup ammo = O.Item(ctx, "Cephane_Tuzak", new Vector3(1f, 0.6f, -23.5f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
        ammo.ammo = 60;

        O.Board(ctx, new Vector3(0f, 0f, -21.6f), 180f, "TUZAKLAR (AssetPack 09, ikinci set)",
            "Lazer tuzağı: 'Acik' başta doğru, ışın döner. Işında Hasar Hacmi ve kinematik Rigidbody var.",
            "Çöken köprü: üstünde 0,5 sn dur -> Tetik Hacmi onStay -> Animatör Parametresi Fire ('Coktu').",
            "Onar düğmesi -> Animator.Rebind: Animator baştaki durumuna döner, köprü yeniden sağlam.",
            "Kepenk: iki düğme de Toggle ('Acik'); kepenk çarpıştırıcısı animasyonla birlikte kalkar.",
            "Hendek 0,9 m: düşersen zıplayıp çıkarsın (zıplama 1,1 m + basamak 0,3 m).");
    }

    private static AnimatorParameter Animated(VitrinContext ctx, string prefab, Vector3 position, float yaw, string parameter)
    {
        GameObject go = ctx.Prefab(Moving + prefab + ".prefab", position, yaw);
        var driver = go.AddComponent<AnimatorParameter>();
        driver.parameter = parameter;
        return driver;
    }

    public static void Build(VitrinContext ctx)
    {
        // ---- A: start room ----
        O.Floor(ctx, "Zemin_Baslangic", Vector3.zero, new Vector2(14f, 14f));
        O.WallWithDoorway(ctx, "Duvar_Arka", new Vector3(-7f, 0f, -7f), new Vector3(7f, 0f, -7f), 0.5f, 2.4f);
        TrapCorridor(ctx);
        O.Wall(ctx, "Duvar_Sol", new Vector3(-7f, 0f, -7f), new Vector3(-7f, 0f, 7f));
        O.WallWithDoorway(ctx, "Duvar_Sag", new Vector3(7f, 0f, -7f), new Vector3(7f, 0f, 7f), 0.35f, 2.4f);
        MovingProps(ctx);
        O.WallWithDoorway(ctx, "Duvar_Arena_Giris", new Vector3(-11f, 0f, 7f), new Vector3(11f, 0f, 7f), 0.5f, 2.2f);
        ctx.Label(ctx.Title, new Vector3(0f, 3.1f, 6.7f), 0f, 0.08f);

        ItemDefinition card = VitrinRooms_Puzzle.Item("ITM_Kart_Mavi", "Mavi anahtar kartı");
        ctx.Box("Kaide_Kart", new Vector3(4f, 0.5f, 3f), new Vector3(0.8f, 1f, 0.8f), "M_LVL_Metal");
        Pickup cardPickup = O.Item(ctx, "Kart_Mavi", new Vector3(4f, 1.2f, 3f), PickupKind.Item, "M_LVL_Tirmanma", new Vector3(0.35f, 0.04f, 0.22f));
        cardPickup.item = card;
        ctx.Label("Kart (F)", new Vector3(4f, 1.9f, 2.6f), 0f, 0.04f);

        Pickup ammo = O.Item(ctx, "Cephane", new Vector3(-2.5f, 0.6f, -1f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
        ammo.ammo = 60;
        ammo.respawnSeconds = 10f;

        Door entry = O.SlidingDoor(ctx, "Kapi_Arena", new Vector3(0f, 0f, 7f), 0f, 2.2f);
        entry.requiredItem = card;
        entry.lockedMessage = "Mavi kart gerekli";

        O.Board(ctx, new Vector3(-3.6f, 0f, 3.5f), -20f, "GÖREV DÖNGÜSÜ: KOD YOK, YALNIZ BAĞLANTI",
            "1. Görevler (Görev Zinciri): 4 adım sırayla; HUD hedefi ve işareti kendisi gösterir.",
            "2. Kart: Toplanabilir, türü Eşya, ITM_Kart_Mavi (Assets/_JamKit/Items).",
            "3. Kapı: Kapı bileşeni, 'Gereken eşya' = kart. Kart yoksa kilitli yazar.",
            "4. Arena girişindeki Tetik Hacmi, Çatışma Dalgaları'nı başlatır.",
            "5. Temizlenince onCleared: çıkış kapısı açılır, SIG_Ornek_ArenaTemiz yayınlanır.",
            "6. Son adım bitince oyun kazanılır (Görev Zinciri: 'Bitince kazan').",
            "Bağlamak için: Inspector'da olay listesinde +, nesneyi sürükle, işlevi seç.");

        // Counter puzzle: three buttons open the supply closet.
        O.Wall(ctx, "Dolap_Yan", new Vector3(-4.6f, 0f, 4.6f), new Vector3(-4.6f, 0f, 7f), 3.5f);
        O.WallWithDoorway(ctx, "Dolap_On", new Vector3(-7f, 0f, 4.6f), new Vector3(-4.6f, 0f, 4.6f), 0.5f, 1.6f);
        Door closet = O.SlidingDoor(ctx, "Kapi_Dolap", new Vector3(-5.8f, 0f, 4.6f), 0f, 1.6f);
        closet.interactable = false;
        closet.lockedMessage = "Üç düğmeye bas";
        var counter = new GameObject("Sayac_Dugmeler").AddComponent<Counter>();
        counter.transform.SetParent(ctx.Root, false);
        counter.target = 3;
        counter.toast = "Düğme {0} / {1}";
        UnityEventTools.AddPersistentListener(counter.onReached, closet.Open);
        for (int i = 0; i < 3; i++)
        {
            Interactable button = O.Button(ctx, "Dugme_" + (i + 1), new Vector3(-6f + i * 1.4f, 0f, -5.5f), "Düğmeye bas");
            button.singleUse = true;
            UnityEventTools.AddPersistentListener(button.onInteract, counter.Add);
        }
        Pickup grenades = O.Item(ctx, "Bomba_Dolap", new Vector3(-6.2f, 0.5f, 5.8f), PickupKind.Grenade, "M_LVL_Tehlike", new Vector3(0.25f, 0.25f, 0.25f));
        grenades.amount = 2;
        Pickup health = O.Item(ctx, "Can_Dolap", new Vector3(-5.2f, 0.5f, 5.8f), PickupKind.Health, "M_LVL_Bitki", new Vector3(0.4f, 0.3f, 0.4f));
        health.healAmount = 50f;
        O.Board(ctx, new Vector3(-6.8f, 0f, -2f), -90f, "SAYAÇ",
            "Üç düğme -> Sayaç (hedef 3) -> dolap kapısı açılır.",
            "Aynı kalıp: 5 jeneratörü onar, 3 anahtarı topla, 4 düşmanı öldür.",
            "VE / VEYA için Mantık Kapısı: Vitrin'deki Bulmaca odası.");

        // ---- B: arena ----
        O.Floor(ctx, "Zemin_Arena", new Vector3(0f, 0f, 18f), new Vector2(22f, 22f));
        O.Wall(ctx, "Arena_Sol", new Vector3(-11f, 0f, 7f), new Vector3(-11f, 0f, 29f));
        O.Wall(ctx, "Arena_Sag", new Vector3(11f, 0f, 7f), new Vector3(11f, 0f, 29f));
        O.WallWithDoorway(ctx, "Arena_Cikis", new Vector3(-11f, 0f, 29f), new Vector3(11f, 0f, 29f), 0.5f, 2.2f);
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(-4f, 0f, 12.5f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(4f, 0f, 12.5f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(0f, 0f, 16.5f));
        ctx.Library("07_Siper/KSA_Kasa_2", new Vector3(-7.5f, 0f, 18f));
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(7.5f, 0f, 19f));
        ctx.Library("07_Siper/SPR_AlcakInce_4m", new Vector3(0f, 0f, 21.5f));
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_SPR_TaktikSiper_2m.prefab", new Vector3(-4f, 0f, 25f));
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_KSA_Kasa_1m.prefab", new Vector3(4.5f, 0f, 25f));

        TriggerVolume arenaEntry = O.Volume<TriggerVolume>(ctx, "Tetik_Arena", new Vector3(0f, 1.5f, 9f), new Vector3(8f, 3f, 2f));
        Encounter fight = O.Fight(ctx, "Arena_Dalgalar", new Vector3(0f, 0f, 27.2f), arenaEntry,
            new[] { new Vector3(-8f, 0f, 0f), new Vector3(-3f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(8f, 0f, 0f) },
            ("Enemy_Asker", 2, 0.5f, false), ("Enemy_Hucumcu", 1, 0.6f, false), ("Enemy_Bombaci", 1, 0.6f, true));
        Door exit = O.SlidingDoor(ctx, "Kapi_Cikis", new Vector3(0f, 0f, 29f), 0f, 2.2f);
        exit.interactable = false;
        exit.lockedMessage = "Önce arenayı temizle";
        GameSignal cleared = O.Signal("SIG_Ornek_ArenaTemiz");
        O.OnCleared(fight, exit.Open);
        O.OnCleared(fight, cleared.Raise);
        var clearedFeedback = fight.gameObject.AddComponent<Feedback>();
        clearedFeedback.sound = JamKitAudioSetup.Cue("Kazanma");
        clearedFeedback.flashColor = new Color(1f, 0.9f, 0.6f, 0.3f);
        O.OnCleared(fight, clearedFeedback.Play);

        O.Board(ctx, new Vector3(-8.6f, 0f, 9.6f), -35f, "ÇATIŞMA DALGALARI",
            "Dalgalar sırayla gelir; 'Temizlenmeyi bekle' kapalıysa hemen arkasından.",
            "Türler: Assets/_JamKit/Enemies (ENM_), prefab'lar Prefabs/Enemies.",
            "Siperler LD rolü alır, düşman siper noktalarına koşar.",
            "  Tools > Hadebameyi > Level > Otomatik rol ata, Siper noktalarını üret",
            "AssetPack siperleri (AP_SPR, AP_KSA) de siper sayılır.",
            "Denge ve öldürme süreleri: Silah ve Vuruş Atölyesi.");

        // ---- C: exit ----
        O.Floor(ctx, "Zemin_Cikis", new Vector3(0f, 0f, 33f), new Vector2(10f, 8f));
        O.Wall(ctx, "Cikis_Sol", new Vector3(-5f, 0f, 29f), new Vector3(-5f, 0f, 37f));
        O.Wall(ctx, "Cikis_Sag", new Vector3(5f, 0f, 29f), new Vector3(5f, 0f, 37f));
        O.Wall(ctx, "Cikis_Son", new Vector3(-5f, 0f, 37f), new Vector3(5f, 0f, 37f));
        TriggerVolume goal = O.Volume<TriggerVolume>(ctx, "Hedef_Cikis", new Vector3(0f, 1.5f, 34.5f), new Vector3(6f, 3f, 3f));
        ctx.Box("Hedef_Isareti", new Vector3(0f, 0.02f, 34.5f), new Vector3(3f, 0.04f, 3f), "M_LVL_Tirmanma");
        O.Board(ctx, new Vector3(0f, 0f, 36.4f), 0f, "KENDİ OYUNUN İÇİN",
            "Bu sahneyi Assets/_Game/Scenes/Sandbox'a kopyala ve orada dene.",
            "Kendi prefab'ların: Assets/_Game/Prefabs; kodun: Assets/_Game/Scripts.",
            "Olaylar yetmezse küçük bir bileşen yaz: public void Metot() olay listesinde çıkar.",
            "Örnek sinyaller: Assets/_JamKit/Ornekler/Sinyaller.");

        var objectives = new GameObject("Gorevler").AddComponent<ObjectiveSequence>();
        objectives.transform.SetParent(ctx.Root, false);
        objectives.winWhenDone = true;
        objectives.winReason = "Örnek görev tamamlandı";
        objectives.stepSound = JamKitAudioSetup.Cue("Gorev_Tamam");
        objectives.steps = new[]
        {
            new ObjectiveSequence.Step { text = "Mavi kartı al", kind = ObjectiveKind.Collect, item = card, marker = cardPickup.transform },
            new ObjectiveSequence.Step { text = "Kartla kapıyı aç ve arenaya gir", kind = ObjectiveKind.ReachArea, area = arenaEntry, marker = entry.transform },
            new ObjectiveSequence.Step { text = "Arenayı temizle", kind = ObjectiveKind.Signal, signal = cleared },
            new ObjectiveSequence.Step { text = "Çıkışa ulaş", kind = ObjectiveKind.ReachArea, area = goal, marker = goal.transform },
        };
    }
}
