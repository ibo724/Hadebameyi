using UnityEditor.Events;
using UnityEngine;
using O = OrnekSahneler;

/// <summary>
/// Playtest example: a test course for the rookie and QA. Each station says what to do and what
/// should happen; the expected numbers come from the player's data (jump height, speeds, falls).
/// When something is off: F8 writes a bug row with a screenshot.
/// </summary>
public static class OrnekSahne_OyunTesti
{
    public static void Build(VitrinContext ctx)
    {
        PlayerData p = PlayerData.Default;
        JamCombatMath.PlayerMetrics m = JamCombatMath.EvaluatePlayer(p);

        // Hall with a pit cut out of the floor for the jump station.
        O.Floor(ctx, "Zemin_1", new Vector3(0f, 0f, 8f), new Vector2(16f, 28f));
        O.Floor(ctx, "Zemin_2", new Vector3(0f, 0f, 55f), new Vector2(16f, 50f));
        O.Wall(ctx, "Duvar_Sol", new Vector3(-8f, 0f, -6f), new Vector3(-8f, 0f, 80f));
        O.Wall(ctx, "Duvar_Sag", new Vector3(8f, 0f, -6f), new Vector3(8f, 0f, 80f));
        O.Wall(ctx, "Duvar_Arka", new Vector3(-8f, 0f, -6f), new Vector3(8f, 0f, -6f));
        O.Wall(ctx, "Duvar_On", new Vector3(-8f, 0f, 80f), new Vector3(8f, 0f, 80f));
        ctx.Label(ctx.Title, new Vector3(0f, 3.1f, 79.7f), 0f, 0.08f);

        O.Board(ctx, new Vector3(0f, 0f, -1f), 0f, "OYUN TESTİ: PARKUR",
            "Her istasyonda 'Ne yap' ve 'Beklenen' yazar. Beklenen olmazsa F8'e bas:",
            "  bir satır yaz (ne yaptın, ne oldu, ne bekliyordun), Enter. Ekran görüntüsü de alınır.",
            "  Kayıt: Documents/Jam/Hata_Listesi.md (fotoğraflar Documents/Jam/Hatalar).",
            "Her yeni sürümde parkuru baştan sona koş (5 dakika). Bir hata = bir satır.",
            "F1: geliştirici paneli (ölümsüzlük, ışınlanma), F3: kare hızı ve durum.");

        // 1. Run.
        for (int i = 0; i <= 5; i++)
        {
            ctx.Box("Cizgi_" + i * 2, new Vector3(3f, 0.01f, 6f + i * 2f), new Vector3(5f, 0.02f, 0.08f), i == 0 || i == 5 ? "M_LVL_Tehlike" : "M_LVL_Pervaz");
            ctx.Label($"{i * 2} m", new Vector3(6.2f, 0.4f, 6f + i * 2f), 0f, 0.025f);
        }
        Station(ctx, 9f, "1. YÜRÜ, KOŞ",
            $"Ne yap: çizgiler arasında yürü, sonra Shift ile koş (10 m).",
            $"Beklenen: yürüme {p.walkSpeed:0.0} m/sn (~{10f / p.walkSpeed:0.0} sn), koşma {p.sprintSpeed:0.0} m/sn (~{10f / p.sprintSpeed:0.0} sn).",
            "Kamera hafif sallanır, koşunca görüş açısı biraz genişler, adım sesi gelir.");

        // 2. Jump gaps over a pit (checkpoint on the ledge).
        float walkGap = m.WalkJumpGapMeters, sprintGap = m.SprintJumpGapMeters;
        float[] gaps = { Mathf.Floor(walkGap * 0.8f * 2f) / 2f, Mathf.Floor((walkGap + sprintGap) * 0.5f * 2f) / 2f, Mathf.Ceil((sprintGap + 0.8f) * 2f) / 2f };
        string[] verdict = { "yürüyerek geçilir", "koşarak geçilir", "geçilmez (düşersin)" };
        O.Floor(ctx, "Cukur_Taban", new Vector3(0f, -5f, 26f), new Vector2(16f, 8f), "M_LVL_Pervaz");
        O.Volume<KillVolume>(ctx, "Cukur_Olum", new Vector3(0f, -3.5f, 26f), new Vector3(16f, 2.5f, 8f));
        O.Volume<CheckpointVolume>(ctx, "Kontrol_Noktasi", new Vector3(0f, 1.5f, 19f), new Vector3(16f, 3f, 4f));
        for (int i = 0; i < 3; i++)
        {
            float x = -5f + i * 5f, land = 22f + gaps[i];
            O.Floor(ctx, "Inis_" + (i + 1), new Vector3(x, 0f, (land + 30f) * 0.5f), new Vector2(4f, 30f - land));
            ctx.Label($"{gaps[i]:0.0} m: {verdict[i]}", new Vector3(x, 1.2f, 21.6f), 0f, 0.03f);
        }
        Station(ctx, 17f, "2. ZIPLAMA BOŞLUKLARI",
            $"Ne yap: üç boşluğu dene. Hesap: yürüyerek {walkGap:0.0} m, koşarak {sprintGap:0.0} m.",
            "Beklenen: soldaki yürüyerek, ortadaki koşarak geçilir, sağdaki geçilmez.",
            "Düşersen kontrol noktasında (bu kenarda) yeniden doğarsın, can dolar.");

        // 3. Climb blocks.
        float[] heights = { 0.5f, 1f, 1.25f, 1.6f };
        for (int i = 0; i < heights.Length; i++)
        {
            float x = -5.25f + i * 3.5f;
            ctx.Box("Blok_" + heights[i], new Vector3(x, heights[i] * 0.5f, 36f), new Vector3(2f, heights[i], 2f), "M_LVL_Tirmanma");
            bool climbs = heights[i] <= p.jumpHeight + p.stepOffset; // the controller steps up the last bit
            ctx.Label($"{heights[i]:0.00} m: {(climbs ? "çıkılır" : "çıkılmaz")}", new Vector3(x, heights[i] + 0.5f, 34.9f), 0f, 0.025f);
        }
        Station(ctx, 33f, "3. TIRMANMA",
            $"Ne yap: bloklara zıplayarak çık. Sınır: zıplama {p.jumpHeight:0.00} m + basamak {p.stepOffset:0.0} m = {p.jumpHeight + p.stepOffset:0.00} m.",
            "Beklenen: etiketlerdeki gibi. Kenara takılma ya da titreme hatadır.");

        // 4. Crouch tunnels.
        Tunnel(ctx, "Tunel_110", -4f, 1.1f);
        Tunnel(ctx, "Tunel_090", 3f, Mathf.Min(0.9f, p.crouchHeight - 0.1f));
        Station(ctx, 41f, "4. ÇÖMELME TÜNELİ",
            $"Ne yap: C ile çömel, tünellerden geç. Çömelik boy {p.crouchHeight:0.0} m.",
            "Beklenen: soldaki 1,1 m tünelden geçilir; sağdakinden geçilmez.",
            "Tünelin ortasında C'yi bırak: kafa tavana çarpıp çömelik kalmalı.");

        // 5. Ramps and a stair tower.
        ctx.Box("Teras", new Vector3(-2f, 1f, 60f), new Vector3(10f, 2f, 4f), "M_LVL_SiperYuksek");
        Ramp(ctx, "Rampa_20", new Vector3(-4.5f, 0f, 58f), 2f, 20f, 3f);
        Ramp(ctx, "Rampa_50", new Vector3(1.5f, 0f, 58f), 2f, 50f, 2f);
        ctx.Label("20°: çıkılır", new Vector3(-4.5f, 0.5f, 51.8f), 0f, 0.025f);
        ctx.Label($"50°: çıkılmaz (sınır {p.slopeLimit:0}°)", new Vector3(1.5f, 0.5f, 55.6f), 0f, 0.025f);
        for (int i = 0; i < 20; i++)
        {
            float h = (i + 1) * 0.25f;
            ctx.Box("Basamak_" + (i + 1), new Vector3(6f, h * 0.5f, 52.6f + i * 0.4f), new Vector3(2f, h, 0.4f), "M_LVL_Tirmanma");
        }
        ctx.Box("Kule", new Vector3(6f, 2.5f, 62f), new Vector3(3f, 5f, 3f), "M_LVL_SiperYuksek");
        ctx.Label("Kule 5 m: buradan atla", new Vector3(6f, 5.8f, 61f), 0f, 0.03f);
        Station(ctx, 50f, "5. RAMPA, MERDİVEN, DÜŞME",
            "Ne yap: rampalardan terasa çık, merdivenden kuleye çık, kuleden atla.",
            $"Beklenen: 20° rampa ve 0,25 m basamaklar çıkılır, 50° çıkılmaz.",
            $"Güvenli düşme ≈ {m.SafeFallHeightMeters:0.0} m: terastan (2 m) hasar yok, kuleden (5 m) can azalır.");

        // 6. Interaction, door, weapons.
        O.WallWithDoorway(ctx, "Kapi_Duvari", new Vector3(-8f, 0f, 68f), new Vector3(8f, 0f, 68f), 0.5f, 2.2f);
        Door door = O.SlidingDoor(ctx, "Kapi_Test", new Vector3(0f, 0f, 68f), 0f, 2.2f);
        door.interactable = false;
        door.lockedMessage = "Düğmeye bas";
        Interactable button = O.Button(ctx, "Dugme_Kapi", new Vector3(-3f, 0f, 66f), "Kapıyı aç");
        UnityEventTools.AddPersistentListener(button.onInteract, door.Open);
        Pickup ammo = O.Item(ctx, "Cephane", new Vector3(3f, 0.6f, 66f), PickupKind.Ammo, "M_LVL_Tirmanma", new Vector3(0.3f, 0.2f, 0.2f));
        ammo.ammo = 60;
        ammo.respawnSeconds = 6f;
        Encounter targets = O.Fight(ctx, "Mankenler", new Vector3(0f, 0f, 75f), null,
            new[] { new Vector3(-4f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f) }, ("Enemy_Manken", 3, 0.2f, true));
        targets.engageOnSpawn = false;
        targets.avoidPlayerView = false;
        targets.loop = true;
        targets.loopDelay = 3f;
        Station(ctx, 65f, "6. ETKİLEŞİM VE SİLAH",
            "Ne yap: düğmeye bas (F), kapıdan geç, cephaneyi al, mankenleri vur (bacak, kafa, gövde).",
            "Beklenen: kapı kayar, cephane sayısı artar, isabet işareti görünür, mankenler ölünce",
            "3 sn sonra yeniden gelir. R: şarjör, V: bıçak, G: bomba, Q / E: eğil.");
        O.Board(ctx, new Vector3(0f, 0f, 78.5f), 0f, "PARKUR BİTTİ",
            "Hata_Listesi.md'yi aç: her satıra sürümü (commit) ve sahne adını ekle.",
            "Aynı hatayı iki kez yazma: önce listede ara.",
            "Önemli olanı en üste: oyunu durduran > yanlış çalışan > görüntü.");
    }

    private static void Station(VitrinContext ctx, float z, string title, params string[] lines) =>
        O.Board(ctx, new Vector3(-5.2f, 0f, z), -25f, title, lines);

    private static void Tunnel(VitrinContext ctx, string name, float x, float clearance)
    {
        ctx.Box(name + "_Tavan", new Vector3(x, clearance + 0.5f, 46f), new Vector3(2.4f, 1f, 5f), "M_LVL_SiperAlcak");
        ctx.Box(name + "_Sol", new Vector3(x - 1.3f, (clearance + 1f) * 0.5f, 46f), new Vector3(0.2f, clearance + 1f, 5f));
        ctx.Box(name + "_Sag", new Vector3(x + 1.3f, (clearance + 1f) * 0.5f, 46f), new Vector3(0.2f, clearance + 1f, 5f));
        ctx.Label($"{clearance:0.00} m", new Vector3(x, clearance + 1.25f, 43.4f), 0f, 0.03f);
    }

    /// <summary>A ramp of the given angle rising height metres, its top edge at z = topZ.</summary>
    private static void Ramp(VitrinContext ctx, string name, Vector3 top, float height, float angle, float width)
    {
        float length = height / Mathf.Sin(angle * Mathf.Deg2Rad);
        float run = height / Mathf.Tan(angle * Mathf.Deg2Rad);
        GameObject ramp = ctx.Box(name, new Vector3(top.x, height * 0.5f - 0.1f, top.z - run * 0.5f), new Vector3(width, 0.25f, length), "M_LVL_Tirmanma");
        ramp.transform.localRotation = Quaternion.Euler(-angle, 0f, 0f);
    }
}
