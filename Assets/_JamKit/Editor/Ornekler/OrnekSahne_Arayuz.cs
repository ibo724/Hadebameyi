using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// UI example: a hall of stations that each drive one part of the HUD: interaction prompts (press,
/// hold, locked), objective and marker, toasts and subtitles, health and damage feedback, the weapon
/// HUD with hit markers, and the menus.
/// </summary>
public static class OrnekSahne_Arayuz
{
    public static void Build(VitrinContext ctx)
    {
        O.Floor(ctx, "Zemin", new Vector3(0f, 0f, 24f), new Vector2(20f, 60f));
        O.Wall(ctx, "Duvar_Sol", new Vector3(-10f, 0f, -6f), new Vector3(-10f, 0f, 54f));
        O.Wall(ctx, "Duvar_Sag", new Vector3(10f, 0f, -6f), new Vector3(10f, 0f, 54f));
        O.Wall(ctx, "Duvar_Arka", new Vector3(-10f, 0f, -6f), new Vector3(10f, 0f, -6f));
        O.Wall(ctx, "Duvar_On", new Vector3(-10f, 0f, 54f), new Vector3(10f, 0f, 54f));
        ctx.Label(ctx.Title, new Vector3(0f, 3.1f, 53.7f), 0f, 0.08f);

        O.Board(ctx, new Vector3(-5f, 0f, -1.5f), 0f, "ARAYÜZ: HUD NEREDE, NASIL ÇAĞRILIR",
            "HUD prefab'ı: Assets/_JamKit/Prefabs/UI/UI_HUD (Arayüz kurulumu yeniden üretir).",
            "Koddan: HudController.Toast(\"yazı\"), ShowSubtitle(\"Telsiz\", \"yazı\", 3), SetObjective(\"yazı\").",
            "Kodsuz: HUD Mesajı bileşeni (Hadebameyi > Arayüz), Show() olaya bağlanır.",
            "UI Stüdyosu: renk kontrastı denetimi, Türkçe yazı tipi, hazır ekranlar.",
            "Renkler paletten gelir (uiAccent); yazılar her zaman Türkçe.");

        // 1. Prompts: press, hold, locked.
        Station(ctx, 2f, "1. ETKİLEŞİM İSTEMİ",
            "Butona bakınca alt ortada 'F Bas' istemi çıkar (Etkileşim bileşeni, 'İstem').",
            "Basılı tutulan: istemin altında dolum çubuğu (Basılı tutma süresi).",
            "Kilitli: 'Kilitli İstem' yazısı görünür, tuş çalışmaz.");
        Interactable press = O.Button(ctx, "Dugme_Bas", new Vector3(1f, 0f, 2f), "Bildirim göster");
        UnityEventTools.AddPersistentListener(press.onInteract, Message(ctx, "Bildirim", HudMessageKind.Toast, "Bu bir bildirim (Toast)").Show);
        Interactable hold = O.Button(ctx, "Dugme_Tut", new Vector3(4f, 0f, 2f), "Kasayı aç", 1.5f);
        UnityEventTools.AddPersistentListener(hold.onInteract, Message(ctx, "Kasa", HudMessageKind.Toast, "Kasa açıldı: basılı tutma bitti").Show);
        Interactable locked = O.Button(ctx, "Dugme_Kilitli", new Vector3(7f, 0f, 2f), "Kullan");
        locked.locked = true;
        locked.lockedPrompt = "Kilitli: elektrik yok";

        // 2. Objective and marker.
        Station(ctx, 10f, "2. HEDEF VE İŞARET",
            "Görev Zinciri sol üstte hedefi yazar, ekranda işaret ve mesafe gösterir.",
            "Adımlar: 3 belge topla (F), terminali kullan, çizgiye yürü.",
            "Adım bitince 'Yeni hedef' bildirimi ve ses.");
        ItemDefinition paper = VitrinRooms_Puzzle.Item("ITM_Belge", "Gizli belge");
        Pickup first = null;
        for (int i = 0; i < 3; i++)
        {
            Pickup p = O.Item(ctx, "Belge_" + (i + 1), new Vector3(1f + i * 3f, 1f, 9f + i * 1.5f), PickupKind.Item, "M_LVL_Esya", new Vector3(0.3f, 0.02f, 0.4f));
            p.item = paper;
            ctx.Box("Masa_Belge_" + (i + 1), new Vector3(1f + i * 3f, 0.45f, 9f + i * 1.5f), new Vector3(0.9f, 0.9f, 0.7f), "M_LVL_Metal");
            if (first == null) first = p;
        }
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/03_Ofis_Etkilesim/AP_ETK_KontrolTerminali.prefab", new Vector3(7.5f, 0f, 14.5f), 180f);
        Interactable terminal = O.Button(ctx, "Terminal_Dugme", new Vector3(6f, 0f, 14.5f), "Terminale giriş yap", 1f);
        TriggerVolume line = O.Volume<TriggerVolume>(ctx, "Hedef_Cizgi", new Vector3(0f, 1.5f, 16.5f), new Vector3(18f, 3f, 1f));
        ctx.Box("Cizgi", new Vector3(0f, 0.02f, 16.5f), new Vector3(18f, 0.04f, 0.3f), "M_LVL_Tirmanma");
        var objectives = new GameObject("Gorevler").AddComponent<ObjectiveSequence>();
        objectives.transform.SetParent(ctx.Root, false);
        objectives.winWhenDone = false;
        objectives.stepSound = JamKitAudioSetup.Cue("Gorev_Tamam");
        objectives.steps = new[]
        {
            new ObjectiveSequence.Step { text = "Gizli belgeleri topla ({0} / 3)", kind = ObjectiveKind.Collect, item = paper, count = 3, marker = first.transform },
            new ObjectiveSequence.Step { text = "Terminale giriş yap", kind = ObjectiveKind.Interact, interactable = terminal, marker = terminal.transform },
            new ObjectiveSequence.Step { text = "Sarı çizgiye yürü", kind = ObjectiveKind.ReachArea, area = line, marker = line.transform },
        };

        // 3. Toasts and subtitles.
        Station(ctx, 20f, "3. BİLDİRİM VE ALTYAZI",
            "Sarı alana girince telsiz konuşması altyazıyla akar (3 satır, sırayla).",
            "Düğme: kısa bildirim. İkisi de HUD Mesajı bileşeni, kod yok.",
            "Konuşan adı ve satır süresi Inspector'dan.");
        TriggerVolume radio = O.Volume<TriggerVolume>(ctx, "Tetik_Telsiz", new Vector3(3f, 1.5f, 21f), new Vector3(8f, 3f, 3f));
        radio.once = false;
        ctx.Box("Telsiz_Alani", new Vector3(3f, 0.02f, 21f), new Vector3(8f, 0.04f, 3f), "M_LVL_Tirmanma");
        HudMessage talk = Message(ctx, "Telsiz", HudMessageKind.Subtitle,
            "Merkez, beni duyuyor musun?", "Binanın doğu kanadında hareket var.", "Dikkatli ol, siper al.");
        talk.sound = JamKitAudioSetup.Cue("Elektrik");
        talk.seconds = 2.5f;
        UnityEventTools.AddPersistentListener(radio.onEnter, talk.Show);
        Interactable toastButton = O.Button(ctx, "Dugme_Bildirim", new Vector3(8f, 0f, 24f), "Görev bildirimi");
        UnityEventTools.AddPersistentListener(toastButton.onInteract, Message(ctx, "Gorev", HudMessageKind.Toast, "+ 100 PUAN").Show);

        // 4. Health and damage.
        Station(ctx, 28f, "4. CAN VE HASAR",
            "Ateşe gir: can çubuğu iner, ekran kenarı kızarır, hasar yönü gösterilir.",
            "Can %30'un altında: kalp atışı ve nabız gibi atan kenar.",
            "Yeşil paket canı doldurur. Güç: Vuruş Hissi Profili > Oyuncu.");
        GameObject fire = ctx.Box("Ates_Zemini", new Vector3(3f, 0.01f, 29f), new Vector3(5f, 0.02f, 4f), "M_LVL_Tehlike");
        Object.DestroyImmediate(fire.GetComponent<Collider>());
        var burn = O.Volume<DamageZone>(ctx, "Ates", new Vector3(3f, 0.75f, 29f), new Vector3(5f, 1.5f, 4f));
        burn.damagePerSecond = 18f;
        Pickup pack = O.Item(ctx, "Can_Paketi", new Vector3(8f, 0.6f, 29f), PickupKind.Health, "M_LVL_Bitki", new Vector3(0.45f, 0.3f, 0.45f));
        pack.healAmount = 100f;
        pack.respawnSeconds = 5f;

        // 5. Weapon HUD.
        Station(ctx, 37f, "5. SİLAH ARAYÜZÜ",
            "Silahları al: sağ altta yuvalar (en çok 3) ve cephane; dördüncüyü F ile değiştir.",
            "Nişangâh yayılmaya göre açılır; isabet işareti: beyaz, kafa: kırmızı, öldürme: büyük.",
            "Keskin nişancı: sağ tık dürbün, Shift nefes. Bomba G, bıçak V.");
        O.WeaponPickup(ctx, "WPN_Taramali", new Vector3(1f, 1.1f, 36f));
        O.WeaponPickup(ctx, "WPN_Sniper", new Vector3(3.5f, 1.1f, 36f));
        O.WeaponPickup(ctx, "WPN_Pompali", new Vector3(6f, 1.1f, 36f));
        Pickup ammo = O.Item(ctx, "Cephane", new Vector3(8.5f, 0.6f, 36f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
        ammo.ammo = 90;
        ammo.respawnSeconds = 6f;
        Pickup grenade = O.Item(ctx, "Bomba", new Vector3(8.5f, 0.6f, 38f), PickupKind.Grenade, "M_LVL_Tehlike", new Vector3(0.25f, 0.25f, 0.25f));
        grenade.amount = 2;
        grenade.respawnSeconds = 8f;
        for (int i = 0; i < 3; i++) Target(ctx, new Vector3(-4f + i * 4f, 0f, 45f + i));

        // 6. Menus.
        O.Board(ctx, new Vector3(0f, 0f, 51f), 0f, "6. MENÜ VE AYARLAR",
            "Esc: duraklatma menüsü (devam, ayarlar, yeniden başla, çık). Müzik kısılır.",
            "Ayarlar: fare hassasiyeti, görüş açısı, ses düzeyleri; kalıcı kaydedilir.",
            "F8: hata bildir (ekran görüntüsü + satır). F1 geliştirici paneli, F3 durum.",
            "Yeni ekran: UI Stüdyosu > Hazır ekranlar (kazandın / kaybettin / krediler).");
    }

    private static void Station(VitrinContext ctx, float z, string title, params string[] lines)
    {
        O.Board(ctx, new Vector3(-6f, 0f, z), -30f, title, lines);
        ctx.Box("Ayirici_" + z, new Vector3(0f, 0.01f, z - 3.5f), new Vector3(20f, 0.02f, 0.12f), "M_LVL_Pervaz");
    }

    private static HudMessage Message(VitrinContext ctx, string name, HudMessageKind kind, params string[] lines)
    {
        var message = new GameObject("Mesaj_" + name).AddComponent<HudMessage>();
        message.transform.SetParent(ctx.Root, false);
        message.kind = kind;
        message.lines = lines;
        message.seconds = 2.5f;
        return message;
    }

    /// <summary>A practice target with a head weak spot that falls and stands up again.</summary>
    private static void Target(VitrinContext ctx, Vector3 at)
    {
        var target = new GameObject("Hedef");
        target.transform.SetParent(ctx.Root, false);
        target.transform.localPosition = at;
        target.layer = GameLayers.Enemy;
        Transform pivot = new GameObject("Mentese").transform;
        pivot.SetParent(target.transform, false);
        GameObject body = ctx.Box("Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 1.3f, 0.2f), "M_LVL_SiperYuksek", pivot);
        GameObject head = ctx.Box("Kafa", new Vector3(0f, 1.75f, 0f), new Vector3(0.35f, 0.35f, 0.2f), "M_LVL_Tehlike", pivot);
        var weak = head.AddComponent<Hitbox>();
        weak.multiplier = 2f;
        weak.weakPoint = true;
        weak.part = BodyPart.Head;
        body.layer = head.layer = GameLayers.Enemy;
        target.AddComponent<Health>().maximum = 60f;
        target.AddComponent<TargetDummy>().visual = pivot;
    }
}
