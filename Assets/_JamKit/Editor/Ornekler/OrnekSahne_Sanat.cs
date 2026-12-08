using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Art example: an AssetPack prop gallery laid out from the pack's folders, the ready-made rooms,
/// a greybox room next to its dressed twin, and a dark room with faulty lamps, an alarm and decals.
/// </summary>
public static class OrnekSahne_Sanat
{
    private const string Pack = "Assets/_JamKit/AssetPack/Prefabs/";

    public static void Build(VitrinContext ctx)
    {
        O.Board(ctx, new Vector3(-6f, 0f, -3f), 0f, "GÖRSEL VE SANAT",
            "Palet: bütün renkler tek dosyada (Tools > Hadebameyi > Görünüm); greybox malzemeleri paletten boyanır.",
            "Atmosfer: gökyüzü, sis ve ışık ön ayarları (ATM_ dosyaları). Bu sahne: Alacakaranlık.",
            "Sanat ve Görünüm Stüdyosu: model doktoru, doku işleyici, greybox -> sanat eşlemesi.",
            "Model kuralı: 1 birim = 1 m, pivot tabanda ortada, ön yüz +Z.",
            "Adlar: SM_ model, T_ doku, M_ malzeme. Kendi sanatın: Assets/_Game/Art.");

        // ---- Prop gallery: one row per AssetPack folder ----
        float z = 2f;
        foreach ((string folder, string title) in new[]
                 {
                     ("02_Siper_Endustriyel", "Siper ve endüstriyel"), ("03_Ofis_Etkilesim", "Ofis ve etkileşim"),
                     ("04_DisMekan_Silah", "Dış mekân"), ("06_Tema_Korku_BilimKurgu", "Korku ve bilimkurgu"),
                     ("08_Karakterler", "Karakterler (rig'li)"), ("09_Hareketli_Hazir", "Hareketli nesneler"),
                     ("10_YerIsareti_Detay", "Yer işareti ve detay"), ("11_Tabela_Isaret", "Tabela ve işaret"),
                     ("12_Mimari_Boss_Avlu", "Boss arenası ve avlu"),
                 })
            z = Row(ctx, folder, title, z) + 2.5f;
        O.Board(ctx, new Vector3(6f, 0f, -3f), 0f, "PROP GALERİSİ",
            "AssetPack'teki her prop, klasör klasör (Assets/_JamKit/AssetPack/Prefabs).",
            "Sahneye koymak: Hızlı Yerleştirme Paleti (Tools > Hadebameyi > Level) ya da sürükle bırak.",
            "Siper olanlar 'Otomatik rol ata' ile düşmana da siper olur.",
            "Karakterler ve hareketli nesneler kendi animasyonlarıyla oynar: Animasyon ve Stil Stüdyosu.");

        // ---- Ready-made rooms ----
        z += 4f;
        string[] modules = { "Mod_AP_BilimLab_8x8", "Mod_AP_GuvenlikOdasi_8x8", "Mod_AP_DepoOdasi_8x12", "Mod_AP_Koridor_4x8" };
        float x = -21f;
        foreach (string module in modules)
        {
            GameObject room = ctx.Prefab(Pack + "07_Hazir_Moduller/" + module + ".prefab", new Vector3(x, 0f, z + 7f));
            ctx.Label(module.Replace("Mod_AP_", "").Replace("_", " "), new Vector3(x, 0.6f, z - 0.5f), 0f, 0.04f);
            x += 14f;
        }
        O.Board(ctx, new Vector3(-30f, 0f, z + 2f), -30f, "HAZIR MODÜLLER",
            "Tek parça döşenmiş odalar (Mod_AP_). Greybox bitince yerine konur.",
            "İçlerine girip ışığa ve ölçeğe bak.");
        z += 20f;

        // ---- Greybox next to its dressed twin ----
        // The greybox twin stays greybox on purpose (art: false).
        ctx.Library("12_Hazir_Oda_Koridor/ODA_8x8_TekKapi", new Vector3(-9f, 0f, z + 5f), 0f, false);
        ctx.Library("07_Siper/KSA_Kasa_1", new Vector3(-10.5f, 0f, z + 6f), 0f, false);
        ctx.Library("07_Siper/SPR_Alcak_2m", new Vector3(-8f, 0f, z + 3.5f), 0f, false);
        ctx.Prefab(Pack + "07_Hazir_Moduller/Mod_AP_GuvenlikOdasi_8x8.prefab", new Vector3(9f, 0f, z + 5f));
        ctx.Label("Greybox (Prefab Kütüphanesi)", new Vector3(-9f, 0.6f, z - 0.5f), 0f, 0.04f);
        ctx.Label("Sanat (AssetPack)", new Vector3(9f, 0.6f, z - 0.5f), 0f, 0.04f);
        O.Board(ctx, new Vector3(0f, 0f, z + 1f), 0f, "GREYBOX -> SANAT",
            "Aynı ölçü (8 x 8 m): solda kütüphane odası, sağda AssetPack modülü.",
            "Önce oynanış greybox'ta oturur, sonra sanat giydirilir; ölçüler değişmez.",
            "Sanat Stüdyosu > Greybox -> Sanat: parçaları eşleyip toptan değiştirir.");
        z += 14f;

        // ---- Light and dark ----
        float roomZ = z + 6f;
        O.Wall(ctx, "Karanlik_Sol", new Vector3(-8f, 0f, z), new Vector3(-8f, 0f, z + 12f));
        O.Wall(ctx, "Karanlik_Sag", new Vector3(8f, 0f, z), new Vector3(8f, 0f, z + 12f));
        O.Wall(ctx, "Karanlik_Arka", new Vector3(-8f, 0f, z + 12f), new Vector3(8f, 0f, z + 12f));
        O.WallWithDoorway(ctx, "Karanlik_On", new Vector3(-8f, 0f, z), new Vector3(8f, 0f, z), 0.5f, 2.4f);
        ctx.Box("Karanlik_Tavan", new Vector3(0f, 3.6f, roomZ), new Vector3(16.4f, 0.2f, 12.4f));
        var dark = O.Volume<LightingZone>(ctx, "Karanlik_Bolge", new Vector3(0f, 1.75f, roomZ), new Vector3(15.6f, 3.4f, 11.6f));
        dark.once = false;
        ctx.Prefab(Pack + "05_Etkilesimli_Hazir/Pref_AP_TavanLambasi_Arizali.prefab", new Vector3(-3f, 3.5f, roomZ - 2f));
        ctx.Prefab(Pack + "03_Ofis_Etkilesim/AP_ISK_TavanFloresan.prefab", new Vector3(3f, 3.5f, roomZ + 2f));
        ctx.Prefab(Pack + "05_Etkilesimli_Hazir/Pref_AP_Alarm_Duvar.prefab", new Vector3(7.8f, 2.6f, roomZ), -90f);
        ctx.Prefab(Pack + "05_Etkilesimli_Hazir/Pref_AP_Terminal_Etkilesim.prefab", new Vector3(5f, 0f, roomZ + 4.5f));
        ctx.Prefab(Pack + "06_Tema_Korku_BilimKurgu/AP_BLG_Kapsul_Stasis.prefab", new Vector3(-5f, 0f, roomZ + 4f));
        ctx.Prefab(Pack + "03_Ofis_Etkilesim/AP_ISK_SokakLambasi.prefab", new Vector3(-6f, 0f, z - 3f));
        var decals = new GameObject("Leke_Ornekleri").AddComponent<VitrinDecalSamples>();
        decals.transform.SetParent(ctx.Root, false);
        decals.transform.localPosition = new Vector3(0f, 1.6f, z + 11.85f);
        O.Board(ctx, new Vector3(4.5f, 0f, z - 3f), 0f, "IŞIK VE KARANLIK",
            "Işık Bölgesi: içeride ortam ışığını ve güneşi kısar (geçiş yumuşak).",
            "Arızalı tavan lambası titrer ve cızırdar; duvar alarmı şalterle döner.",
            "Karanlıkta T ile fener. Arka duvarda mermi izi, yanık ve kan lekesi örneği.",
            "Işık ayarı: Işık ve Atmosfer Stüdyosu (Tools > Hadebameyi > Stüdyolar).");

        float end = z + 16f;
        O.Floor(ctx, "Zemin", new Vector3(0f, 0f, (end - 12f) * 0.5f), new Vector2(76f, end + 12f));
    }

    /// <summary>Lays out one AssetPack folder in a row centred on x = 0, starting at depth z. Returns the far edge.</summary>
    private static float Row(VitrinContext ctx, string folder, string title, float z)
    {
        var prefabs = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Pack + folder }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab != null && !prefab.name.StartsWith("AP_WPN")) prefabs.Add(prefab);
        }
        prefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var sizes = new List<Bounds>();
        float total = 0f, depth = 1f;
        foreach (GameObject prefab in prefabs)
        {
            Bounds b = BoundsOf(prefab);
            sizes.Add(b);
            total += Mathf.Max(1f, b.size.x) + 1.2f;
            depth = Mathf.Max(depth, b.size.z);
        }
        float x = -total * 0.5f;
        ctx.Label(title.ToUpperInvariant(), new Vector3(x - 3f, 1f, z + depth * 0.5f), 0f, 0.05f);
        for (int i = 0; i < prefabs.Count; i++)
        {
            Bounds b = sizes[i];
            float width = Mathf.Max(1f, b.size.x);
            Vector3 at = new Vector3(x + width * 0.5f - b.center.x, 0f, z + depth * 0.5f - b.center.z);
            ctx.Prefab(AssetDatabase.GetAssetPath(prefabs[i]), at);
            ctx.Label(prefabs[i].name.Replace("AP_", "").Replace("Pref_", "").Replace("_", " "),
                new Vector3(x + width * 0.5f, b.size.y + 0.35f, z + depth * 0.5f - b.size.z * 0.5f - 0.1f), 0f, 0.018f);
            x += width + 1.2f;
        }
        return z + depth;
    }

    private static Bounds BoundsOf(GameObject prefab)
    {
        // Measured on a temporary copy at the origin: bounds relative to the pivot.
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }
}
