using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Level design example: a safe start with a metrics garden and AssetPack cover samples, a choke
/// corridor, a cover arena with a flank lane and a raised sniper platform, enemy entries out of
/// sight. Built from the prefab library and AssetPack; roles, cover points and NavMesh are generated.
/// </summary>
public static class OrnekSahne_LevelTasarim
{
    private const string AP = "Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/";

    /// <summary>A dark room east of the start with a patrolling soldier: hide in the dark, the torch gives you away.</summary>
    private static void DarkRoom(VitrinContext ctx)
    {
        O.Floor(ctx, "Zemin_Karanlik", new Vector3(30f, 0f, -4f), new Vector2(20f, 16f));
        O.Wall(ctx, "Karanlik_Arka", new Vector3(20f, 0f, -12f), new Vector3(40f, 0f, -12f));
        O.Wall(ctx, "Karanlik_On", new Vector3(20f, 0f, 4f), new Vector3(40f, 0f, 4f));
        O.Wall(ctx, "Karanlik_Dis", new Vector3(40f, 0f, -12f), new Vector3(40f, 0f, 4f));
        ctx.Box("Karanlik_Tavan", new Vector3(30f, 3.6f, -4f), new Vector3(20.4f, 0.2f, 16.4f));
        var dark = O.Volume<LightingZone>(ctx, "Karanlik_Bolge", new Vector3(30f, 1.75f, -4f), new Vector3(19.6f, 3.4f, 15.6f));
        dark.once = false;
        dark.ambient = 0.06f;
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(25f, 0f, -2f));
        ctx.Library("07_Siper/KSA_Yigin_2Kat", new Vector3(31f, 0f, -8f));
        ctx.Library("07_Siper/SPR_Alcak_2m", new Vector3(34f, 0f, 0f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(37f, 0f, -5f));

        var route = new GameObject("Devriye_Yolu").AddComponent<PatrolRoute>();
        route.transform.SetParent(ctx.Root, false);
        route.waitSeconds = 1.5f;
        foreach (Vector3 p in new[] { new Vector3(23f, 0f, -10f), new Vector3(38f, 0f, -10f), new Vector3(38f, 0f, 2f), new Vector3(28f, 0f, 2f) })
        {
            var point = new GameObject("Nokta");
            point.transform.SetParent(route.transform, false);
            point.transform.localPosition = p;
        }
        GameObject guard = ctx.Prefab(JamKitEnemyAssets.PrefabFolder + "/Enemy_Asker.prefab", new Vector3(23f, 0f, -10f), 90f);
        if (guard != null)
        {
            guard.name = "Devriye_Asker";
            guard.GetComponent<EnemyBrain>().patrol = route;
        }

        O.Board(ctx, new Vector3(17.5f, 0f, -9f), 90f, "KARANLIK VE FENER",
            "Sağdaki karanlık oda (Işık Bölgesi) devriye gezen bir askerle dolu.",
            "Karanlıkta feneri kapalı oyuncuyu düşman ancak 7 m'den görür.",
            "Feneri (T) açarsan uzaktan görür; yüzüne tutarsan ışığa doğru gelir.",
            "Arkasına sessizce geç: V'yi basılı tut, arkadan saplama tek vuruş.",
            "Ayar: düşman dosyası > Algı > Karanlıkta görme, Feneri fark eder.");
    }

    public static void Build(VitrinContext ctx)
    {
        O.Floor(ctx, "Zemin", new Vector3(0f, 0f, 16f), new Vector2(40f, 60f));

        // ---- Start: safe, walled ----
        O.Wall(ctx, "Bas_Arka", new Vector3(-20f, 0f, -12f), new Vector3(20f, 0f, -12f));
        O.WallWithDoorway(ctx, "Bas_Sol", new Vector3(-20f, 0f, -12f), new Vector3(-20f, 0f, 4f), 0.45f, 3f);
        ctx.Label("ÖLÇÜ AVLUSU ->", new Vector3(-19.7f, 2.9f, -4.8f), -90f, 0.04f);
        O.WallWithDoorway(ctx, "Bas_Sag", new Vector3(20f, 0f, -12f), new Vector3(20f, 0f, 4f), 0.3f, 2.4f);
        DarkRoom(ctx);
        // Front wall: the corridor door in the middle and a narrow flank door on the right.
        O.Wall(ctx, "On_1", new Vector3(-20f, 0f, 4f), new Vector3(-1.5f, 0f, 4f));
        O.Wall(ctx, "On_2", new Vector3(1.5f, 0f, 4f), new Vector3(15f, 0f, 4f));
        O.Wall(ctx, "On_3", new Vector3(17f, 0f, 4f), new Vector3(20f, 0f, 4f));
        ctx.Box("On_Lento_Koridor", new Vector3(0f, 2.95f, 4f), new Vector3(3f, 1.1f, 0.25f));
        ctx.Box("On_Lento_Yan", new Vector3(16f, 2.95f, 4f), new Vector3(2f, 1.1f, 0.25f));
        ctx.Label(ctx.Title, new Vector3(0f, 3.2f, 3.8f), 0f, 0.08f);

        PlayerData player = PlayerData.Default;
        JamCombatMath.PlayerMetrics m = JamCombatMath.EvaluatePlayer(player);
        O.Board(ctx, new Vector3(0f, 0f, -1.5f), 0f, "LEVEL TASARIMI: BU ALANIN DERSLERİ",
            "1. Güvenli başlangıç: oyuncu kontrolleri dener, düşman yok.",
            "2. Darboğaz (orta kapı): tek koridor, oyuncu arenaya hazırlıklı girer.",
            "3. Arena: alçak ve yüksek siper karışık, 3-5 m arayla, zincir gibi.",
            "4. Yan yol (sağdaki dar kapı): kuşatma ve oyuncuya ikinci seçenek.",
            "5. Yükseklik: rampadan çıkılan platform, keskin nişancı orada.",
            "6. Düşman girişleri arka duvarda, oyuncunun göremediği yerde.",
            "Araçlar: Tools > Level Design > Ders Penceresi, Hızlı Yerleştirme Paleti.",
            "Bitince: Tools > Hadebameyi > Level > NavMesh bake, Otomatik rol ata,",
            "  Siper noktalarını üret. Sahne Doğrulayıcı ile kontrol et.");

        // Metrics yard: through a door in the start room's left wall; the metric pieces are long, laid out one per row.
        O.Floor(ctx, "Zemin_Olcu_Avlusu", new Vector3(-40f, 0f, 18f), new Vector2(40f, 64f));
        O.Wall(ctx, "Avlu_Arka", new Vector3(-60f, 0f, -14f), new Vector3(-20f, 0f, -14f));
        O.Wall(ctx, "Avlu_Sol", new Vector3(-60f, 0f, -14f), new Vector3(-60f, 0f, 50f));
        O.Wall(ctx, "Avlu_On", new Vector3(-60f, 0f, 50f), new Vector3(-20f, 0f, 50f));
        O.Wall(ctx, "Avlu_Sag", new Vector3(-20f, 0f, 4f), new Vector3(-20f, 0f, 50f));
        string[] metrics =
        {
            "GLS_Manken_Oyuncu_1.7m", "GLS_Manken_Dusman_1.8m", "GLS_Metrik_KapiGenisligi", "GLS_Metrik_KapiYuksekligi", "GLS_Metrik_Comelme",
            "GLS_Metrik_Koridor_2-3-4m", "GLS_Metrik_Bosluk", "GLS_Metrik_Egim", "GLS_Metrik_Yukseklik",
        };
        float rowZ = -11f;
        for (int i = 0; i < metrics.Length; i++)
        {
            Bounds b = OrnekSahneler.MeasurePrefab(VitrinContext.LibraryRoot + "00_Gelistirici/" + metrics[i] + ".prefab");
            float x = i < 2 ? -56f + i * 3f : -58f;
            ctx.Library("00_Gelistirici/" + metrics[i], new Vector3(x - b.min.x, 0f, rowZ - b.min.z));
            ctx.Label(metrics[i].Replace("GLS_", "").Replace("_", " "), new Vector3(x + 1.5f, b.size.y + 0.6f, rowZ - 0.2f), -90f, 0.035f);
            if (i != 0) rowZ += b.size.z + 2.5f;
        }
        O.Board(ctx, new Vector3(-24f, 0f, -8f), -135f, "ÖLÇÜLER (Prefab Kütüphanesi > 00_Gelistirici)",
            $"Oyuncu boyu {player.standHeight:0.0} m, çömelince {player.crouchHeight:0.0} m: tünel en az 1,1 m.",
            $"Zıplama {player.jumpHeight:0.00} m + basamak {player.stepOffset:0.0} m: {player.jumpHeight + player.stepOffset:0.00} m'ye kadar bloğa çıkılır.",
            $"Boşluk: yürürken {m.WalkJumpGapMeters:0.0} m, koşarak {m.SprintJumpGapMeters:0.0} m atlanır.",
            $"Güvenli düşme yüksekliği ≈ {m.SafeFallHeightMeters:0.0} m.",
            "Kapı en az 1,5 m geniş, 2,4 m yüksek. Koridor: 2 m tek kişi, 3-4 m çatışma.",
            $"Rampa {player.slopeLimit:0}°'ye kadar çıkılır, basamak {player.stepOffset:0.0} m.",
            "Ölçü parçalarını kendi sahnene koy, işin bitince sil (EditorOnly).");

        // AssetPack cover samples (right).
        (string file, string label)[] cover =
        {
            ("AP_SPR_TaktikSiper_2m", "Taktik siper"), ("AP_SPR_KumTorbasi_2m", "Kum torbası"), ("AP_SPR_BetonBariyer_3m", "Beton bariyer"),
            ("AP_SPR_YuksekBariyer_2m", "Yüksek bariyer"), ("AP_KSA_Kasa_1m", "Kasa"), ("AP_PLT_Palet_Yuklu", "Yüklü palet"),
        };
        for (int i = 0; i < cover.Length; i++)
        {
            Vector3 at = new Vector3(8f + (i % 3) * 4f, 0f, -7f + (i / 3) * 5f);
            ctx.Prefab(AP + cover[i].file + ".prefab", at);
            ctx.Label(cover[i].label, at + new Vector3(0f, 2.4f, -0.8f), 0f, 0.03f);
        }
        O.Board(ctx, new Vector3(12f, 0f, -10.6f), 0f, "ASSETPACK SİPERLERİ",
            "AP_SPR, AP_KSA, konteyner, palet, tank, araçlar: 'Otomatik rol ata' bunlara",
            "alçak ya da yüksek siper rolü verir; düşman siper noktaları onların arkasına düşer.",
            "Oyuncu da arkalarında siper alır (Q / E ile eğil, alçak siperde C + sağ tık).",
            "Taşınabilir kasalar (Pref_AP_) siper sayılmaz: yerleri değişir.");

        // ---- Choke corridor ----
        O.Wall(ctx, "Koridor_Sol", new Vector3(-1.5f, 0f, 4f), new Vector3(-1.5f, 0f, 12f));
        O.Wall(ctx, "Koridor_Sag", new Vector3(1.5f, 0f, 4f), new Vector3(1.5f, 0f, 12f));
        ctx.Box("Koridor_Tavan", new Vector3(0f, 3.6f, 8f), new Vector3(3.2f, 0.2f, 8f));

        // ---- Arena ----
        O.Wall(ctx, "Arena_On_Sol", new Vector3(-14f, 0f, 12f), new Vector3(-1.5f, 0f, 12f));
        O.Wall(ctx, "Arena_On_Sag", new Vector3(1.5f, 0f, 12f), new Vector3(13f, 0f, 12f));
        O.Wall(ctx, "Arena_Sol", new Vector3(-14f, 0f, 12f), new Vector3(-14f, 0f, 40f));
        O.Wall(ctx, "Yan_Yol_Bolme", new Vector3(13f, 0f, 4f), new Vector3(13f, 0f, 33f));
        O.Wall(ctx, "Yan_Yol_Dis", new Vector3(18f, 0f, 4f), new Vector3(18f, 0f, 40f));
        O.Wall(ctx, "Kor_Bolge_Sol", new Vector3(-14f, 0f, 4f), new Vector3(-14f, 0f, 12f));
        O.Wall(ctx, "Kor_Bolge_Sag", new Vector3(13f, 0f, 4f), new Vector3(13f, 0f, 12f));
        // Back wall with two enemy doors into a hidden spawn corridor.
        O.Wall(ctx, "Arka_1", new Vector3(-14f, 0f, 40f), new Vector3(-5.5f, 0f, 40f));
        O.Wall(ctx, "Arka_2", new Vector3(-2.5f, 0f, 40f), new Vector3(6.5f, 0f, 40f));
        O.Wall(ctx, "Arka_3", new Vector3(9.5f, 0f, 40f), new Vector3(18f, 0f, 40f));
        O.Wall(ctx, "Dusman_Koridoru_Arka", new Vector3(-14f, 0f, 44f), new Vector3(18f, 0f, 44f));
        O.Wall(ctx, "Dusman_Koridoru_Sol", new Vector3(-14f, 0f, 40f), new Vector3(-14f, 0f, 44f));
        O.Wall(ctx, "Dusman_Koridoru_Sag", new Vector3(18f, 0f, 40f), new Vector3(18f, 0f, 44f));
        O.Floor(ctx, "Zemin_Dusman_Koridoru", new Vector3(2f, 0f, 45f), new Vector2(32f, 2f));
        ctx.Library("00_Gelistirici/GLS_Isaret_DusmanDogma", new Vector3(-4f, 0f, 42f));
        ctx.Library("00_Gelistirici/GLS_Isaret_DusmanDogma", new Vector3(8f, 0f, 42f));

        ctx.Library("07_Siper/SPR_Alcak_2m", new Vector3(-4f, 0f, 15.5f));
        ctx.Library("07_Siper/SPR_Alcak_2m", new Vector3(4f, 0f, 15.5f));
        ctx.Library("07_Siper/KSA_Kasa_1.5", new Vector3(-8f, 0f, 21f));
        ctx.Library("07_Siper/SPR_Yuksek_2m", new Vector3(0f, 0f, 22f));
        ctx.Library("07_Siper/SPR_AlcakInce_4m", new Vector3(7f, 0f, 24f));
        ctx.Library("07_Siper/KSA_Yigin_2Kat", new Vector3(-6f, 0f, 30f));
        ctx.Library("07_Siper/SPR_Alcak_2m", new Vector3(3f, 0f, 31f));
        ctx.Library("07_Siper/VRL_Grup_3", new Vector3(9f, 0f, 29f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(15.5f, 0f, 18f));
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(15.5f, 0f, 27f));

        // Raised platform with a ramp: height advantage.
        ctx.Box("Platform", new Vector3(-10f, 1f, 36f), new Vector3(4f, 2f, 6f), "M_LVL_SiperYuksek");
        GameObject ramp = ctx.Box("Rampa", new Vector3(-10f, 0.95f, 30f), new Vector3(3f, 0.3f, 6.4f), "M_LVL_Tirmanma");
        ramp.transform.localRotation = Quaternion.Euler(-18.4f, 0f, 0f);
        ctx.Library("07_Siper/SPR_Alcak_1m", new Vector3(-10f, 2f, 34f));

        TriggerVolume entry = O.Volume<TriggerVolume>(ctx, "Tetik_Arena", new Vector3(0f, 1.5f, 11f), new Vector3(3f, 3f, 1.5f));
        O.Fight(ctx, "Arena_Dalgalar", new Vector3(2f, 0f, 42f), entry,
            new[] { new Vector3(-6f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(0f, 0f, 0f) },
            ("Enemy_Asker", 2, 0.3f, false), ("Enemy_Hucumcu", 1, 1f, false), ("Enemy_Asker", 1, 2f, true));
        O.Fight(ctx, "Platform_Nisanci", new Vector3(-10f, 2f, 37.5f), entry, new[] { Vector3.zero }, ("Enemy_KeskinNisanci", 1, 0.5f, true));

        O.Board(ctx, new Vector3(-5f, 0f, 13.5f), -30f, "SİPER DÜZENİ",
            "Giriş siperi -> ortada yüksek siper -> uzakta siper zinciri.",
            "Hiçbir siper oyuncuyu bütün arenadan saklamamalı: düşman kuşatabilsin.",
            "Düşman siper noktaları: Scene görünümünde Gizmos açıkken küçük işaretler.",
            "Bir siperi sil ya da taşı, sonra 'Siper noktalarını üret' ile yenile.");
        O.Board(ctx, new Vector3(15.5f, 0f, 6.5f), 0f, "YAN YOL",
            "Dar, alçak siperli bir koridor arenanın arkasına çıkar.",
            "Oyuncu baskı altındayken kaçış ya da kuşatma yolu;",
            "düşman kuşatıcıları da buradan gelebilir.");
        O.Board(ctx, new Vector3(-7f, 0f, 26.5f), -45f, "YÜKSEKLİK",
            "Platform 2 m, rampa ~18°. Yukarıdaki geniş görür ama açıkta kalır.",
            "Keskin nişancı lazerle uyarır; oyuncu rampadan çıkıp onu indirebilir.");
    }
}
