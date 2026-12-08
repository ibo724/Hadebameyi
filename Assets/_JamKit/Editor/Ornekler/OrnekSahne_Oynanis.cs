using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Game dev example: a whole quest loop without code. Take the card, open the door, clear the arena,
/// reach the exit. A counter puzzle opens a supply closet. Boards explain every connection.
/// </summary>
public static class OrnekSahne_Oynanis
{
    public static void Build(VitrinContext ctx)
    {
        // ---- A: start room ----
        O.Floor(ctx, "Zemin_Baslangic", Vector3.zero, new Vector2(14f, 14f));
        O.Wall(ctx, "Duvar_Arka", new Vector3(-7f, 0f, -7f), new Vector3(7f, 0f, -7f));
        O.Wall(ctx, "Duvar_Sol", new Vector3(-7f, 0f, -7f), new Vector3(-7f, 0f, 7f));
        O.Wall(ctx, "Duvar_Sag", new Vector3(7f, 0f, -7f), new Vector3(7f, 0f, 7f));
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
