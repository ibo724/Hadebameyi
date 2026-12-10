using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Enemy example: a gallery of the ten elite types (standing still, each with its tell and its
/// counter written above it), a button in front of each that sends two of them into the arena, four
/// combination buttons (the "combat puzzles"), and a covered arena with a perch only leapers reach.
/// </summary>
public static class OrnekSahne_Dusmanlar
{
    private const float ArenaFar = 50f;

    /// <summary>Type combinations that make a fight a puzzle: (title, how to solve it, waves).</summary>
    private static readonly (string title, string solve, (string prefab, int count)[] waves)[] Recipes =
    {
        ("KOMUTAN + 3 TİM ASKERİ", "Önce komutan: arkadan yönetir, ölünce kalanlar bozguna uğrar.",
            new[] { ("Enemy_Komutan", 1), ("Enemy_Asker", 3) }),
        ("KALKAN ÖNCÜSÜ + TOPÇU", "Kalkan seni yerinde tutar, bombalar üstüne yağar: hücumdan yana kaç, kemeri vur.",
            new[] { ("Enemy_Kalkanli", 1), ("Enemy_Bombaci", 1) }),
        ("KESKİN NİŞANCI + GÖLGE", "Lazerden saklanırken arkandan Gölge gelir: feneri aç, siperini sırtını koruyacak seç.",
            new[] { ("Enemy_KeskinNisanci", 1), ("Enemy_Kosucu", 1) }),
        ("AĞIR + SIÇRAYAN + FANATİK", "Ağır seni siperde tutar, diğerleri yandan gelir: havadakini vur, fanatiği uzaktan patlat.",
            new[] { ("Enemy_Agir", 1), ("Enemy_Sicrayan", 2), ("Enemy_Patlayan", 1) }),
    };

    public static void Build(VitrinContext ctx)
    {
        // Gallery hall (z -9..11), a wall with a wide doorway, the arena (z 11..53).
        O.Floor(ctx, "Zemin", new Vector3(0f, 0f, 22f), new Vector2(32f, 64f));
        O.Wall(ctx, "Duvar_Sol", new Vector3(-16f, 0f, -10f), new Vector3(-16f, 0f, 54f), 5f);
        O.Wall(ctx, "Duvar_Sag", new Vector3(16f, 0f, -10f), new Vector3(16f, 0f, 54f), 5f);
        O.Wall(ctx, "Duvar_Arka", new Vector3(-16f, 0f, -10f), new Vector3(16f, 0f, -10f), 5f);
        O.Wall(ctx, "Duvar_On", new Vector3(-16f, 0f, 54f), new Vector3(16f, 0f, 54f), 5f);
        O.WallWithDoorway(ctx, "Duvar_Arena", new Vector3(-16f, 0f, 11f), new Vector3(16f, 0f, 11f), 0.5f, 6f, 5f);
        ctx.Label(ctx.Title, new Vector3(0f, 4.3f, 53.7f), 0f, 0.08f);

        O.Board(ctx, new Vector3(-9.5f, 0f, -1.5f), 0f, "DÜŞMANLAR: SEÇKİN TİMLER",
            "Her düşmanın bir yeteneği, bir uyarısı (önce görürsün ya da duyarsın) ve bir çaresi var.",
            "Heykelin önündeki düğmeye bas (F): o türden iki tane arenaya girer.",
            "Hepsi: nişan alınca fark eder, hareket edeni zor vurur, dibine gireni dipçikler,",
            "  açıkta yana kayar, kaçtığın yöne avlanır, bombayı gideceğin yere atar.",
            "Silahlar 1-6, bomba Q, yakın dövüş V, fener L. F1: geliştirici paneli (ölümsüzlük).");

        Gallery(ctx);
        RecipeButtons(ctx);
        Supplies(ctx);
        Arena(ctx);
    }

    /// <summary>The ten types standing still in two rows, their tell and counter above them, a spawn button in front.</summary>
    private static void Gallery(VitrinContext ctx)
    {
        var types = JamKitEnemyAssets.Types;
        for (int i = 0; i < types.Length; i++)
        {
            int row = i / 5, column = i % 5;
            Vector3 at = new Vector3(-10f + column * 5f, 0f, 2f + row * 5.5f);
            GameObject statue = ctx.Prefab($"{JamKitEnemyAssets.PrefabFolder}/{types[i].prefab}.prefab", at, 180f);
            if (statue == null) continue;
            statue.name = "Galeri_" + types[i].prefab;
            statue.GetComponent<EnemyBrain>().dormant = true;
            ctx.Label(types[i].title, at + new Vector3(0f, 2.7f, -0.5f), 0f, 0.05f);
            ctx.Label(Wrap(types[i].tip, 30), at + new Vector3(0f, 2.25f, -0.5f), 0f, 0.02f);

            Encounter fight = ArenaFight(ctx, "Arena_" + types[i].prefab, (types[i].prefab, 2));
            Interactable button = O.Button(ctx, "Dugme_" + types[i].prefab, at + new Vector3(1.4f, 0f, -1.2f), $"{types[i].title}: arenaya iki tane gönder");
            UnityEventTools.AddPersistentListener(button.onInteract, fight.Restart);
        }
    }

    private static void RecipeButtons(VitrinContext ctx)
    {
        for (int i = 0; i < Recipes.Length; i++)
        {
            float z = -6.5f + i * 4.2f;
            Vector3 at = new Vector3(14.2f, 0f, z);
            Encounter fight = ArenaFight(ctx, "Tarif_" + (i + 1), Recipes[i].waves);
            Interactable button = O.Button(ctx, "Dugme_Tarif_" + (i + 1), at, $"Karışık tim: {Recipes[i].title}");
            UnityEventTools.AddPersistentListener(button.onInteract, fight.Restart);
            ctx.Label(Recipes[i].title, at + new Vector3(-0.6f, 2.2f, 0f), 90f, 0.03f);
            ctx.Label(Wrap(Recipes[i].solve, 34), at + new Vector3(-0.6f, 1.75f, 0f), 90f, 0.018f);
        }
    }

    /// <summary>Health, ammo, grenades and the flashlight (the Gölge's counter) by the spawn.</summary>
    private static void Supplies(VitrinContext ctx)
    {
        O.Item(ctx, "Fener", new Vector3(-3f, 0.6f, -6f), PickupKind.Flashlight, "M_LVL_Esya", new Vector3(0.15f, 0.15f, 0.35f));
        for (int i = 0; i < 3; i++)
        {
            float x = 2f + i * 1.2f;
            O.Item(ctx, "Can_" + i, new Vector3(x, 0.5f, -6f), PickupKind.Health, "M_LVL_Bitki", new Vector3(0.4f, 0.3f, 0.4f));
            O.Item(ctx, "Cephane_" + i, new Vector3(x, 0.5f, -7.2f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
            O.Item(ctx, "Bomba_" + i, new Vector3(x, 0.5f, -8.2f), PickupKind.Grenade, "M_LVL_Tehlike", new Vector3(0.25f, 0.25f, 0.25f));
        }
        ctx.Label("Can · cephane · bomba · fener (Gölge'ye karşı)", new Vector3(1f, 1.6f, -7f), 0f, 0.025f);
    }

    /// <summary>Low and high cover in three bands, and a raised perch only leapers reach.</summary>
    private static void Arena(VitrinContext ctx)
    {
        (string piece, float x, float z, float yaw)[] cover =
        {
            ("07_Siper/SPR_Alcak_2m", -7f, 15f, 0f), ("07_Siper/SPR_Alcak_2m", 7f, 15f, 0f), ("07_Siper/KSA_Kasa_1.5", 0f, 17f, 0f),
            ("07_Siper/SPR_AlcakInce_4m", -10f, 23f, 0f), ("07_Siper/KSA_Yigin_2Kat", -3f, 24f, 0f), ("07_Siper/SPR_BetonBariyer_3m", 4f, 22f, 0f),
            ("07_Siper/SPR_Alcak_L_2x2", 11f, 25f, 90f), ("07_Siper/KSA_Kasa_1", -12.5f, 30f, 0f), ("07_Siper/SPR_AlcakInce_2m", 0f, 31f, 0f),
            ("07_Siper/SPR_AlcakInce_4m", 8f, 33f, 0f), ("07_Siper/KSA_Yigin_2Kat", -7f, 37f, 0f), ("07_Siper/SPR_Alcak_2m", 3f, 39f, 0f),
            ("07_Siper/SPR_BetonBariyer_3m", -2f, 44f, 0f), ("07_Siper/KSA_Kasa_1.5", 10f, 43f, 0f), ("07_Siper/SPR_Alcak_2m", -10f, 45f, 0f),
        };
        foreach ((string piece, float x, float z, float yaw) in cover) ctx.Library(piece, new Vector3(x, 0f, z), yaw);

        // A perch with no stairs: snipers and leapers jump up, the player has to shoot them down.
        ctx.Box("Yuksek_Nokta", new Vector3(12f, 0.9f, 47f), new Vector3(5f, 1.8f, 5f), "M_LVL_Metal");
        ctx.Label("Yüksek nokta: yalnız sıçrayanlar çıkar", new Vector3(12f, 2.6f, 44.3f), 180f, 0.025f);
        O.Board(ctx, new Vector3(-12.5f, 0f, 9.8f), 0f, "ARENA",
            "Düşmanlar uzak uçtan girer ve yerini bilerek gelir.",
            "Siperde oyalanırsan Topçu üç bomba atar; açıkta durursan isabet alırsın.",
            "Komutan yaşadıkça takım hızlı düşünür ve iyi nişan alır.");
    }

    /// <summary>A manual encounter that sends the given types in from the far end of the arena.</summary>
    private static Encounter ArenaFight(VitrinContext ctx, string name, params (string prefab, int count)[] waves)
    {
        Vector3[] points = { new Vector3(-11f, 0f, ArenaFar), new Vector3(0f, 0f, ArenaFar), new Vector3(11f, 0f, ArenaFar - 1f) };
        var list = new (string prefab, int count, float delay, bool waitForClear)[waves.Length];
        for (int i = 0; i < waves.Length; i++) list[i] = (waves[i].prefab, waves[i].count, i == 0 ? 0.2f : 0.4f, false);
        Encounter encounter = O.Fight(ctx, name, Vector3.zero, null, points, list);
        encounter.start = EncounterStart.Manual;
        encounter.avoidPlayerView = false;
        encounter.resetOnPlayerDeath = true; // dying clears the arena: press the button again
        return encounter;
    }

    private static string Wrap(string text, int width)
    {
        var result = new System.Text.StringBuilder();
        int line = 0;
        foreach (string word in text.Split(' '))
        {
            if (line > 0 && line + 1 + word.Length > width)
            {
                result.Append('\n');
                line = 0;
            }
            else if (line > 0)
            {
                result.Append(' ');
                line++;
            }
            result.Append(word);
            line += word.Length;
        }
        return result.ToString();
    }
}
