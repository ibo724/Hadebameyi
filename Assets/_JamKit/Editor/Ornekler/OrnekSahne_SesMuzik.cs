using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Sound and music example: footstep surfaces, ambience zones (windy garden, water tank room), a sound
/// bench that plays every key cue in the world, a far speaker for distance, and music that rises
/// with tension and combat.
/// </summary>
public static class OrnekSahne_SesMuzik
{
    public static void Build(VitrinContext ctx)
    {
        O.Floor(ctx, "Zemin", new Vector3(0f, 0f, 10f), new Vector2(36f, 40f));
        O.Wall(ctx, "Duvar_Arka", new Vector3(-18f, 0f, -10f), new Vector3(18f, 0f, -10f));
        O.Wall(ctx, "Duvar_On", new Vector3(-18f, 0f, 30f), new Vector3(18f, 0f, 30f));
        O.Wall(ctx, "Duvar_Sol", new Vector3(-18f, 0f, -10f), new Vector3(-18f, 0f, 30f));
        O.Wall(ctx, "Duvar_Sag", new Vector3(18f, 0f, -10f), new Vector3(18f, 0f, 30f));
        ctx.Label(ctx.Title, new Vector3(0f, 3.1f, 29.7f), 0f, 0.08f);

        O.Board(ctx, new Vector3(-4.5f, 0f, -3f), 0f, "SES VE MÜZİK: SESLER NEREDEN GELİR",
            "Her ses bir SoundCue dosyası: klip(ler), ses düzeyi, perde oynaması, 3B uzaklık.",
            "Kit sesleri: Assets/_JamKit/Audio. Kendi seslerin: Assets/_Game/Audio (SFX_, MUS_).",
            "Ses ve Müzik Stüdyosu: Tools > Hadebameyi > Stüdyolar.",
            "SFX Lab: kodla yer tutucu ses üret, beğenince kendi kaydınla değiştir.",
            "Yeni klibi var olan cue'ya sürükle: oyunda o ses her yerde değişir.");

        // Footstep strips.
        (SurfaceType type, string id, string label, string material)[] strips =
        {
            (SurfaceType.Concrete, "Beton", "Beton", "M_LVL_Duvar"), (SurfaceType.Metal, "Metal", "Metal", "M_LVL_Metal"),
            (SurfaceType.Wood, "Ahsap", "Ahşap", "M_LVL_Esya"), (SurfaceType.Grass, "Cim", "Çim", "M_LVL_Tirmanma"),
            (SurfaceType.Water, "Su", "Su", "M_LVL_Pervaz"), (SurfaceType.Soft, "Hali", "Halı", "M_LVL_SiperAlcak"),
        };
        for (int i = 0; i < strips.Length; i++)
        {
            float x = -6f + i * 2.4f;
            GameObject strip = ctx.Box("Serit_" + strips[i].id, new Vector3(x, 0.02f, 3f), new Vector3(2.2f, 0.04f, 6f), strips[i].material);
            strip.AddComponent<Surface>().type = strips[i].type;
            ctx.Label(strips[i].label, new Vector3(x, 0.6f, -0.2f), 0f, 0.04f);
        }
        O.Board(ctx, new Vector3(4.5f, 0f, -3f), 0f, "ZEMİN SESLERİ",
            "Şeritlerde yürü ve koş: adım sesi zemine göre değişir, mermi isabeti de.",
            "Yüzey bileşeni türü seçer; yoksa malzeme adından tahmin edilir",
            "(M_LVL_Metal -> metal). Sesler: Ses Kurulumu'ndaki Yüzey Sesleri dosyası.");

        // Windy garden (left): ambience zone.
        GameObject grass = ctx.Box("Bahce_Cim", new Vector3(-12.5f, 0.02f, 16f), new Vector3(10f, 0.04f, 16f), "M_LVL_Tirmanma");
        grass.AddComponent<Surface>().type = SurfaceType.Grass;
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/04_DisMekan_Silah/AP_DIS_Agac_Genis.prefab", new Vector3(-15f, 0f, 12f));
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/04_DisMekan_Silah/AP_DIS_Agac_Cam.prefab", new Vector3(-10f, 0f, 20f));
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/04_DisMekan_Silah/AP_DIS_Bank.prefab", new Vector3(-13f, 0f, 17f), 90f);
        var wind = O.Volume<AudioZone>(ctx, "Ses_Bolgesi_Ruzgar", new Vector3(-12.5f, 2f, 16f), new Vector3(10f, 4f, 16f));
        wind.ambience = JamKitAudioSetup.Cue("Amb_Ruzgar");
        wind.once = false;
        O.Board(ctx, new Vector3(-12.5f, 0f, 7.5f), 0f, "ORTAM BÖLGESİ: RÜZGÂRLI BAHÇE",
            "Ses Bölgesi (AudioZone): içine girince döngülü ortam sesi yavaşça açılır,",
            "çıkınca kapanır. Bölgeler üst üste binerse en son girilen çalar.",
            "Çim zemin: adımlar da değişir.");

        // Water tank room (right): enclosed, its own ambience.
        O.Wall(ctx, "Depo_Sol", new Vector3(8f, 0f, 8f), new Vector3(8f, 0f, 24f));
        O.WallWithDoorway(ctx, "Depo_On", new Vector3(8f, 0f, 8f), new Vector3(18f, 0f, 8f), 0.35f, 2.2f);
        O.Wall(ctx, "Depo_Arka", new Vector3(8f, 0f, 24f), new Vector3(18f, 0f, 24f));
        ctx.Box("Depo_Tavan", new Vector3(13f, 3.6f, 16f), new Vector3(10f, 0.2f, 16f));
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_TNK_Yatay_Tank.prefab", new Vector3(14f, 0f, 18f), 90f);
        ctx.Prefab("Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_BRU_Boru_4m.prefab", new Vector3(10f, 0f, 21f));
        GameObject puddle = ctx.Box("Depo_Su", new Vector3(12f, 0.02f, 12f), new Vector3(6f, 0.04f, 4f), "M_LVL_Pervaz");
        puddle.AddComponent<Surface>().type = SurfaceType.Water;
        var water = O.Volume<AudioZone>(ctx, "Ses_Bolgesi_Su", new Vector3(13f, 1.75f, 16f), new Vector3(9.6f, 3.4f, 15.6f));
        water.ambience = JamKitAudioSetup.Cue("Amb_Su");
        water.once = false;
        ctx.Box("Lamba_Depo", new Vector3(13f, 3.45f, 14f), new Vector3(0.6f, 0.06f, 0.6f), "M_LVL_Tirmanma");
        var lamp = new GameObject("Isik_Depo").AddComponent<Light>();
        lamp.transform.SetParent(ctx.Root, false);
        lamp.transform.localPosition = new Vector3(13f, 3.2f, 14f);
        lamp.type = LightType.Point;
        lamp.range = 10f;
        lamp.intensity = 2f;
        O.Board(ctx, new Vector3(16.8f, 0f, 11f), 90f, "SU DEPOSU",
            "İçeride su sesi, dışarıda rüzgâr: kapı eşiğinde biri söner, öteki açılır.",
            "Su birikintisinde adımlar sıçrar.");

        // Sound bench: every key cue, played where the button is.
        string[] cues =
        {
            "Atis_Tabanca", "Atis_Magnum", "Atis_Pompali", "Atis_Taramali", "Atis_Sniper", "Patlama",
            "Isabet_Kafa", "Oldurme", "Parcalanma", "Kapi", "Dusman_Uyari", "Kalp_Atisi",
        };
        for (int i = 0; i < cues.Length; i++)
        {
            Vector3 at = new Vector3(-5.5f + (i % 6) * 2.2f, 0f, 11f + (i / 6) * 2.6f);
            Interactable button = O.Button(ctx, "Tezgah_" + cues[i], at, "Çal: " + cues[i]);
            var emitter = button.gameObject.AddComponent<SoundEmitter>();
            emitter.cue = JamKitAudioSetup.Cue(cues[i]);
            UnityEventTools.AddPersistentListener(button.onInteract, emitter.Play);
            ctx.Label(cues[i].Replace("_", " "), at + new Vector3(0f, 1.55f, -0.35f), 0f, 0.025f);
        }
        O.Board(ctx, new Vector3(0f, 0f, 8.3f), 0f, "SES TEZGÂHI",
            "Her düğme bir SoundCue çalar (Ses Kaynağı + Etkileşim, F).",
            "Cue dosyasını Play'deyken değiştir, düğmeye tekrar bas: anında duyarsın.",
            "Ses 3B: düğmenin etrafında dolaş, sağ ve sol kulağı dinle.");

        // Far speaker in the garden corner: distance falloff.
        GameObject speaker = ctx.Box("Hoparlor_Uzak", new Vector3(-16f, 0.6f, 23f), new Vector3(0.8f, 1.2f, 0.8f), "M_LVL_Pervaz");
        var far = speaker.AddComponent<SoundEmitter>();
        far.cue = JamKitAudioSetup.Cue("Patlama");
        Interactable farButton = O.Button(ctx, "Dugme_Uzak", new Vector3(-7f, 0f, 9f), "Bahçedeki hoparlörü çal");
        UnityEventTools.AddPersistentListener(farButton.onInteract, far.Play);
        ctx.Label("Uzaklık testi (~18 m)", new Vector3(-7f, 1.65f, 8.65f), 0f, 0.025f);
        ctx.Label("Hoparlör", new Vector3(-16f, 1.6f, 22.5f), 0f, 0.035f);

        // Music: a tension zone and a fight that pushes it to combat.
        var director = new GameObject("Muzik_Yonetmeni").AddComponent<MusicDirector>();
        director.transform.SetParent(ctx.Root, false);
        director.set = AssetDatabase.LoadAssetAtPath<MusicSet>(JamKitAudioSetup.MusicSetPath);
        var tension = O.Volume<MusicZone>(ctx, "Muzik_Bolgesi_Gerilim", new Vector3(0f, 2f, 24f), new Vector3(14f, 4f, 11f));
        tension.level = 1;
        tension.once = false;
        ctx.Box("Gerilim_Cizgisi", new Vector3(0f, 0.02f, 18.6f), new Vector3(14f, 0.04f, 0.2f), "M_LVL_Tehlike");
        TriggerVolume fightStart = O.Volume<TriggerVolume>(ctx, "Tetik_Catisma", new Vector3(0f, 1.5f, 24f), new Vector3(6f, 3f, 2f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(-3f, 0f, 22f));
        ctx.Library("07_Siper/SPR_AlcakInce_2m", new Vector3(3f, 0f, 22f));
        Encounter fight = O.Fight(ctx, "Muzik_Catisma", new Vector3(0f, 0f, 28.5f), fightStart,
            new[] { new Vector3(-4f, 0f, 0f), new Vector3(4f, 0f, 0f) }, ("Enemy_Asker", 1, 0.3f, false), ("Enemy_Kosucu", 1, 1f, true));
        fight.loop = true;
        fight.loopDelay = 8f;
        fightStart.once = false;
        O.Board(ctx, new Vector3(-9.5f, 0f, 19.5f), -30f, "MÜZİK KATMANLARI",
            "Müzik Yönetmeni katmanları açıp kapar: 0 keşif, 1 gerilim, 2 çatışma.",
            "Kırmızı çizgiyi geç: Müzik Bölgesi en az 1 (gerilim) verir.",
            "İleri yürü: düşmanlar gelir, savaş sürerken müzik 2'ye çıkar,",
            "bitince birkaç saniye bekleyip iner. Katmanlar: MusicSet dosyası.",
            "Kendi müziğin: aynı tempo ve tonda katmanlar (zemin, gerilim, çatışma).");
    }
}
