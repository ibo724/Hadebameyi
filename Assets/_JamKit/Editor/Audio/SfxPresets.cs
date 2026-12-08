using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Starting recipes for the SFX Lab (the Villa prototype sounds, a UI set, shooter sounds, ambience
/// loops), the category-aware random generator and mutation. Random patches are built from the same
/// layer recipes as the presets with bounded ranges, so "random" still sounds like the category.
/// </summary>
public static class SfxPresets
{
    public static IEnumerable<(string menu, Func<SfxPatch> make)> All()
    {
        yield return ("Villa/Ateş", VillaShot);
        yield return ("Villa/Şarjör doldurma", VillaReload);
        yield return ("Villa/Hazır (sürgü)", VillaReady);
        yield return ("Villa/Boş tetik", VillaEmpty);
        yield return ("Villa/Hasar alma", VillaHurt);
        yield return ("Villa/Adım", VillaStep);
        yield return ("Villa/Yumuşak adım", VillaSoftStep);
        yield return ("Villa/Muhafız uyarısı", VillaAlert);
        yield return ("Villa/Kapı mekanizması", VillaDoor);
        yield return ("Villa/İsabet onayı", VillaHit);
        yield return ("Villa/Toplama", VillaPickup);
        yield return ("Villa/Veri alındı", VillaData);
        yield return ("Villa/Başarı", VillaSuccess);
        yield return ("Villa/Başarısızlık", VillaFailure);
        yield return ("Arayüz/Tık", UiClick);
        yield return ("Arayüz/Üzerine gelme", UiHover);
        yield return ("Arayüz/Onay", UiConfirm);
        yield return ("Arayüz/Geri", UiBack);
        yield return ("Arayüz/Hata", UiError);
        yield return ("Arayüz/Bildirim", UiNotify);
        yield return ("Arayüz/Panel açılışı", UiPanel);
        yield return ("Nişancı/Tabanca", Pistol);
        yield return ("Nişancı/Magnum", Magnum);
        yield return ("Nişancı/Keskin nişancı", Sniper);
        yield return ("Nişancı/Pompa çekme", PumpRack);
        yield return ("Nişancı/Sürgü çekme", BoltCycle);
        yield return ("Nişancı/Şarjör çıkar", MagOut);
        yield return ("Nişancı/Şarjör tak", MagIn);
        yield return ("Nişancı/Fişek sürme", ShellIn);
        yield return ("Nişancı/Bıçak savurma", KnifeSwing);
        yield return ("Nişancı/Bıçak saplama", KnifeStab);
        yield return ("Nişancı/Kafa vuruşu", HeadshotCrack);
        yield return ("Nişancı/Öldürme onayı", KillConfirm);
        yield return ("Nişancı/Parçalanma", Gib);
        yield return ("Oyuncu/Kalp atışı", Heartbeat);
        yield return ("Düşman/Mermi vızıltısı", Whiz);
        yield return ("Düşman/Telsiz cızırtısı", Radio);
        yield return ("Nişancı/Tüfek", Rifle);
        yield return ("Nişancı/Pompalı", Shotgun);
        yield return ("Nişancı/Roket fırlatma", Rocket);
        yield return ("Nişancı/Patlama", Explosion);
        yield return ("Nişancı/Bomba sekmesi", Bounce);
        yield return ("Nişancı/Dipçik", Melee);
        yield return ("Nişancı/Mermi duvara", BulletWall);
        yield return ("Nişancı/Ete isabet", Flesh);
        yield return ("Nişancı/Can toplama", HealthPickup);
        yield return ("Nişancı/Cephane toplama", AmmoPickup);
        yield return ("Dünya/Kayan kapı", SlidingDoor);
        yield return ("Dünya/Alarm", Alarm);
        yield return ("Dünya/Hırlama", Growl);
        yield return ("Dünya/Fener düğmesi", TorchClick);
        yield return ("Dünya/Elektrik cızırtısı", Zap);
        yield return ("Dünya/Siren döngüsü", SirenLoop);
        yield return ("Ortam döngüsü/Rüzgâr", Wind);
        yield return ("Ortam döngüsü/Su", Water);
        yield return ("Ortam döngüsü/Oda uğultusu", RoomTone);
        yield return ("Yüzey/Adım beton", () => Renamed(VillaStep(), "AdimBeton"));
        yield return ("Yüzey/Adım metal", StepMetal);
        yield return ("Yüzey/Adım ahşap", StepWood);
        yield return ("Yüzey/Adım çim", StepGrass);
        yield return ("Yüzey/Adım su", StepWater);
        yield return ("Yüzey/Adım yumuşak", () => Renamed(VillaSoftStep(), "AdimYumusak"));
        yield return ("Yüzey/İsabet beton", () => Renamed(BulletWall(), "IsabetBeton"));
        yield return ("Yüzey/İsabet metal", HitMetal);
        yield return ("Yüzey/İsabet ahşap", HitWood);
        yield return ("Yüzey/İsabet toprak", HitDirt);
        yield return ("Yüzey/İsabet su", HitWater);
        yield return ("Müzik katmanı/Zemin (100 BPM, Am–F)", () => Stem("Zemin", 0, 100f, 110f, 60));
        yield return ("Müzik katmanı/Gerilim (100 BPM, Am–F)", () => Stem("Gerilim", 1, 100f, 110f, 61));
        yield return ("Müzik katmanı/Çatışma (100 BPM, Am–F)", () => Stem("Catisma", 2, 100f, 110f, 62));
    }

    /// <summary>A preset by its menu path ("Nişancı/Patlama"), or null.</summary>
    public static SfxPatch Get(string menu)
    {
        foreach (var preset in All())
            if (preset.menu == menu) return preset.make();
        return null;
    }

    private static SfxPatch P(string name, SfxCategory category, float duration, int seed = 1) =>
        new SfxPatch { name = name, category = category, duration = duration, seed = seed };

    private static void Clink(SfxPatch p, float at, float pitch, float gain)
    {
        p.Add(SfxSource.Metal, pitch, gain, 0.0008f, 0.021f, at);
        p.Add(SfxSource.Noise, 0f, gain * 0.75f, 0.0005f, 0.009f, at);
    }

    // ---- Villa prototype (same recipes as VillaAudioFactory, rebuilt from layers) ----

    private static SfxPatch VillaShot()
    {
        var p = P("Ates", SfxCategory.Weapon, 0.12f, 1);
        p.Add(SfxSource.Sine, 168f, 0.62f, 0.001f, 0.030f).Glide(78f, 0.012f);
        p.Add(SfxSource.Noise, 0f, 0.70f, 0.0004f, 0.014f).High(700f);
        p.Add(SfxSource.Noise, 0f, 0.18f, 0.001f, 0.035f).Low(700f);
        return p;
    }

    private static SfxPatch VillaReload()
    {
        var p = P("Doldur", SfxCategory.Weapon, 0.45f, 2);
        Clink(p, 0.012f, 1740f, 0.24f);
        Clink(p, 0.173f, 2350f, 0.20f);
        Clink(p, 0.317f, 1180f, 0.28f);
        p.Add(SfxSource.Sine, 210f, 0.22f, 0.001f, 0.027f, 0.317f);
        return p;
    }

    private static SfxPatch VillaReady()
    {
        var p = P("Hazir", SfxCategory.Weapon, 0.07f, 3);
        p.Add(SfxSource.Sine, 1180f, 0.15f, 0.0008f, 0.010f);
        p.Add(SfxSource.Sine, 1740f, 0.06f, 0.0008f, 0.010f);
        p.Add(SfxSource.Noise, 0f, 0.12f, 0.0008f, 0.010f).Low(1250f);
        return p;
    }

    private static SfxPatch VillaEmpty()
    {
        var p = P("Bos", SfxCategory.Weapon, 0.06f, 4);
        p.Add(SfxSource.Noise, 0f, 0.23f, 0.0005f, 0.007f);
        p.Add(SfxSource.Sine, 1450f, 0.14f, 0.0005f, 0.007f);
        return p;
    }

    private static SfxPatch VillaHurt()
    {
        var p = P("Hasar", SfxCategory.Impact, 0.18f, 5);
        p.Add(SfxSource.Sine, 135f, 0.47f, 0.0017f, 0.042f).Glide(83f, 0.018f);
        p.Add(SfxSource.Noise, 0f, 0.42f, 0.0017f, 0.042f).Low(370f);
        return p;
    }

    private static SfxPatch VillaStep()
    {
        var p = P("Adim", SfxCategory.Footstep, 0.12f, 6);
        p.Add(SfxSource.Noise, 0f, 0.45f, 0.0015f, 0.027f).Low(610f);
        p.Add(SfxSource.Sine, 125f, 0.16f, 0.001f, 0.017f);
        return p;
    }

    private static SfxPatch VillaSoftStep()
    {
        var p = P("AdimYumusak", SfxCategory.Footstep, 0.15f, 7);
        p.Add(SfxSource.Noise, 0f, 0.36f, 0.0025f, 0.035f).Band(143f, 775f);
        p.Add(SfxSource.Noise, 0f, 0.22f, 0.005f, 0.040f, 0.025f).Low(143f);
        p.Add(SfxSource.Sine, 92f, 0.07f, 0.001f, 0.018f);
        return p;
    }

    private static SfxPatch VillaAlert()
    {
        var p = P("Uyari", SfxCategory.Alert, 0.3f, 8);
        p.Add(SfxSource.Sine, 440f, 0.23f, 0.0425f, 0.0425f, 0.01f).Shape(SfxShape.Swell).Glide(660f, 0.05f).Repeat(2, 0.14f, "0 3");
        return p;
    }

    private static SfxPatch VillaDoor()
    {
        var p = P("Kapi", SfxCategory.Mechanism, 0.16f, 9);
        Clink(p, 0.004f, 1280f, 0.13f);
        p.Add(SfxSource.Noise, 0f, 0.28f, 0.008f, 0.035f, 0.015f).Low(700f);
        Clink(p, 0.095f, 880f, 0.085f);
        return p;
    }

    private static SfxPatch VillaHit()
    {
        var p = P("Isabet", SfxCategory.UI, 0.08f, 10);
        p.Add(SfxSource.Sine, 1880f, 0.21f, 0.0012f, 0.014f);
        p.Add(SfxSource.Sine, 2770f, 0.08f, 0.0012f, 0.014f);
        p.Add(SfxSource.Noise, 0f, 0.12f, 0.0008f, 0.006f).Low(960f);
        return p;
    }

    private static SfxPatch VillaPickup()
    {
        var p = P("Toplama", SfxCategory.Pickup, 0.25f, 11);
        p.Add(SfxSource.Warm, 587.33f, 0.23f, 0.004f, 0.12f).Repeat(2, 0.07f, "0 7");
        return p;
    }

    private static SfxPatch VillaData()
    {
        var p = P("Veri", SfxCategory.UI, 0.36f, 12);
        p.Add(SfxSource.Warm, 293.66f, 0.26f, 0.004f, 0.128f).Repeat(4, 0.055f, "0 4 7 12");
        return p;
    }

    private static SfxPatch VillaSuccess()
    {
        var p = P("Basari", SfxCategory.UI, 0.75f, 13);
        p.Add(SfxSource.Warm, 293.66f, 0.30f, 0.004f, 0.224f).Repeat(4, 0.14f, "0 4 7 12");
        return p;
    }

    private static SfxPatch VillaFailure()
    {
        var p = P("Basarisiz", SfxCategory.UI, 0.58f, 14);
        p.Add(SfxSource.Warm, 440f, 0.25f, 0.004f, 0.208f).Repeat(3, 0.14f, "0 -4 -7");
        return p;
    }

    // ---- UI set ----

    private static SfxPatch UiClick()
    {
        var p = P("Tik", SfxCategory.UI, 0.05f, 20);
        p.Add(SfxSource.Sine, 1800f, 0.35f, 0.0005f, 0.008f).Glide(1200f, 0.004f);
        p.Add(SfxSource.Noise, 0f, 0.12f, 0.0003f, 0.003f).High(2000f);
        return p;
    }

    private static SfxPatch UiHover()
    {
        var p = P("Uzerine", SfxCategory.UI, 0.06f, 21);
        p.Add(SfxSource.Sine, 1400f, 0.14f, 0.002f, 0.015f);
        return p;
    }

    private static SfxPatch UiConfirm()
    {
        var p = P("Onay", SfxCategory.UI, 0.25f, 22);
        p.Add(SfxSource.Warm, 659.25f, 0.25f, 0.003f, 0.08f).Repeat(2, 0.06f, "0 5");
        return p;
    }

    private static SfxPatch UiBack()
    {
        var p = P("Geri", SfxCategory.UI, 0.22f, 23);
        p.Add(SfxSource.Warm, 587.33f, 0.22f, 0.003f, 0.07f).Repeat(2, 0.06f, "0 -5");
        return p;
    }

    private static SfxPatch UiError()
    {
        var p = P("Hata", SfxCategory.UI, 0.25f, 24);
        p.Add(SfxSource.Square, 220f, 0.12f, 0.002f, 0.05f).Low(1800f).Repeat(2, 0.09f);
        return p;
    }

    private static SfxPatch UiNotify()
    {
        var p = P("Bildirim", SfxCategory.UI, 0.5f, 25);
        p.room = 0.2f;
        p.roomSize = 0.3f;
        p.Add(SfxSource.Warm, 880f, 0.2f, 0.003f, 0.12f).Repeat(3, 0.08f, "0 7 12");
        return p;
    }

    private static SfxPatch UiPanel()
    {
        var p = P("Panel", SfxCategory.UI, 0.3f, 26);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0.12f, 0.14f).Shape(SfxShape.Swell).Band(400f, 3000f);
        p.Add(SfxSource.Sine, 300f, 0.05f, 0.12f, 0.14f).Shape(SfxShape.Swell).Glide(600f, 0.1f);
        return p;
    }

    // ---- Shooter ----

    private static SfxPatch Pistol()
    {
        var p = P("Tabanca", SfxCategory.Weapon, 0.3f, 30);
        p.drive = 0.25f;
        p.room = 0.15f;
        p.roomSize = 0.3f;
        p.Add(SfxSource.Sine, 260f, 0.6f, 0.0005f, 0.03f).Glide(90f, 0.008f);
        p.Add(SfxSource.Noise, 0f, 0.75f, 0.0003f, 0.015f).High(1500f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.001f, 0.05f).Low(1100f);
        return p;
    }

    private static SfxPatch Rifle()
    {
        var p = P("Tufek", SfxCategory.Weapon, 0.4f, 31);
        p.drive = 0.35f;
        p.room = 0.18f;
        p.roomSize = 0.3f;
        p.Add(SfxSource.Sine, 220f, 0.7f, 0.0005f, 0.04f).Glide(60f, 0.01f);
        p.Add(SfxSource.Noise, 0f, 0.8f, 0.0003f, 0.02f).High(1200f);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.001f, 0.09f).Low(900f);
        p.Add(SfxSource.Metal, 2600f, 0.05f, 0.001f, 0.03f, 0.02f);
        return p;
    }

    private static SfxPatch Shotgun()
    {
        var p = P("Pompali", SfxCategory.Weapon, 0.55f, 32);
        p.drive = 0.45f;
        p.room = 0.25f;
        p.roomSize = 0.45f;
        p.Add(SfxSource.Sine, 140f, 0.8f, 0.0005f, 0.07f).Glide(45f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.7f, 0.0005f, 0.12f).Low(1800f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.0003f, 0.03f).High(1500f);
        return p;
    }

    private static SfxPatch Rocket()
    {
        var p = P("Roket", SfxCategory.Weapon, 0.8f, 33);
        p.drive = 0.2f;
        p.room = 0.2f;
        p.Add(SfxSource.Noise, 0f, 0.4f, 0.05f, 0.5f).Shape(SfxShape.Swell).Band(300f, 4000f);
        p.Add(SfxSource.Sine, 200f, 0.5f, 0.001f, 0.06f).Glide(80f, 0.05f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.001f, 0.04f).Low(800f);
        return p;
    }

    private static SfxPatch Explosion()
    {
        var p = P("Patlama", SfxCategory.Explosion, 1.5f, 34);
        p.drive = 0.4f;
        p.room = 0.35f;
        p.roomSize = 0.7f;
        p.Add(SfxSource.Noise, 0f, 0.9f, 0.002f, 0.35f).Low(900f);
        p.Add(SfxSource.Sine, 90f, 0.7f, 0.001f, 0.25f).Glide(35f, 0.12f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.0005f, 0.03f).High(1500f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.05f, 0.6f, 0.05f).Low(200f);
        return p;
    }

    private static SfxPatch Bounce()
    {
        var p = P("Sekme", SfxCategory.Impact, 0.15f, 35);
        p.Add(SfxSource.Metal, 900f, 0.25f, 0.0005f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.0005f, 0.01f).Low(2000f);
        return p;
    }

    private static SfxPatch Melee()
    {
        var p = P("Dipcik", SfxCategory.Impact, 0.3f, 36);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.06f, 0.06f).Shape(SfxShape.Swell).Band(600f, 4000f);
        p.Add(SfxSource.Sine, 120f, 0.6f, 0.001f, 0.05f, 0.1f).Glide(60f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.001f, 0.03f, 0.1f).Low(900f);
        return p;
    }

    private static SfxPatch Magnum()
    {
        var p = P("Magnum", SfxCategory.Weapon, 0.9f, 80);
        p.drive = 0.5f;
        p.room = 0.35f;
        p.roomSize = 0.5f;
        p.Add(SfxSource.Sine, 120f, 0.9f, 0.0005f, 0.09f).Glide(40f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.9f, 0.0003f, 0.025f).High(900f);
        p.Add(SfxSource.Noise, 0f, 0.55f, 0.001f, 0.16f).Low(1400f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.02f, 0.35f, 0.03f).Low(500f);
        p.Add(SfxSource.Metal, 1800f, 0.04f, 0.001f, 0.05f);
        return p;
    }

    private static SfxPatch Sniper()
    {
        var p = P("Sniper", SfxCategory.Weapon, 1.6f, 81);
        p.drive = 0.45f;
        p.room = 0.5f;
        p.roomSize = 0.9f;
        p.Add(SfxSource.Noise, 0f, 1f, 0.0002f, 0.012f).High(2500f);
        p.Add(SfxSource.Sine, 160f, 0.8f, 0.0005f, 0.07f).Glide(50f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.001f, 0.12f).Low(1200f);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.05f, 0.7f, 0.06f).Low(700f);
        return p;
    }

    private static SfxPatch PumpRack()
    {
        var p = P("Pompa", SfxCategory.Weapon, 0.45f, 82);
        p.Add(SfxSource.Noise, 0f, 0.4f, 0.0005f, 0.015f).Band(600f, 3000f);
        p.Add(SfxSource.Metal, 900f, 0.12f, 0.0005f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.45f, 0.0005f, 0.02f, 0.2f).Band(500f, 2500f);
        p.Add(SfxSource.Metal, 1300f, 0.15f, 0.0005f, 0.04f, 0.2f);
        p.Add(SfxSource.Sine, 180f, 0.2f, 0.001f, 0.03f, 0.21f);
        return p;
    }

    private static SfxPatch BoltCycle()
    {
        var p = P("Surgu", SfxCategory.Weapon, 0.6f, 83);
        p.Add(SfxSource.Metal, 2100f, 0.08f, 0.0005f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0.02f, 0.06f, 0.06f).Shape(SfxShape.Swell).Band(800f, 4000f);
        p.Add(SfxSource.Metal, 1500f, 0.1f, 0.0005f, 0.03f, 0.14f);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0.02f, 0.06f, 0.25f).Shape(SfxShape.Swell).Band(800f, 4000f);
        p.Add(SfxSource.Metal, 1700f, 0.12f, 0.0005f, 0.03f, 0.33f);
        p.Add(SfxSource.Metal, 2400f, 0.12f, 0.0005f, 0.03f, 0.42f);
        p.Add(SfxSource.Sine, 220f, 0.15f, 0.001f, 0.03f, 0.42f);
        return p;
    }

    private static SfxPatch MagOut()
    {
        var p = P("SarjorCikar", SfxCategory.Weapon, 0.2f, 84);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.02f, 0.05f).Shape(SfxShape.Swell).Band(500f, 3000f);
        p.Add(SfxSource.Metal, 1200f, 0.1f, 0.0005f, 0.04f, 0.05f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.001f, 0.03f, 0.09f).Low(800f);
        return p;
    }

    private static SfxPatch MagIn()
    {
        var p = P("SarjorTak", SfxCategory.Weapon, 0.15f, 85);
        p.Add(SfxSource.Metal, 1600f, 0.15f, 0.0005f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.45f, 0.0005f, 0.02f).Band(400f, 2500f);
        p.Add(SfxSource.Sine, 150f, 0.2f, 0.001f, 0.03f);
        return p;
    }

    private static SfxPatch ShellIn()
    {
        var p = P("FisekSur", SfxCategory.Weapon, 0.08f, 86);
        p.Add(SfxSource.Metal, 2600f, 0.08f, 0.0005f, 0.015f);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0.0005f, 0.01f).Band(1000f, 5000f);
        p.Add(SfxSource.Sine, 300f, 0.06f, 0.001f, 0.015f, 0.02f);
        return p;
    }

    private static SfxPatch KnifeSwing()
    {
        var p = P("BicakSavur", SfxCategory.Impact, 0.18f, 87);
        p.Add(SfxSource.Noise, 0f, 0.45f, 0.05f, 0.09f).Shape(SfxShape.Swell).Band(900f, 6000f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.04f, 0.07f).Shape(SfxShape.Swell).Band(3000f, 9000f);
        return p;
    }

    private static SfxPatch KnifeStab()
    {
        var p = P("BicakSaplama", SfxCategory.Impact, 0.25f, 88);
        p.drive = 0.25f;
        p.Add(SfxSource.Noise, 0f, 0.6f, 0.001f, 0.05f).Low(600f);
        p.Add(SfxSource.Sine, 90f, 0.5f, 0.001f, 0.05f).Glide(55f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.005f, 0.09f, 0.02f).Band(300f, 1500f).Lfo(30f, 0.6f);
        return p;
    }

    private static SfxPatch HeadshotCrack()
    {
        var p = P("KafaVurusu", SfxCategory.Impact, 0.18f, 89);
        p.drive = 0.4f;
        p.Add(SfxSource.Noise, 0f, 0.7f, 0.0003f, 0.015f).High(1800f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.002f, 0.06f, 0.005f).Band(200f, 1200f).Lfo(40f, 0.5f);
        p.Add(SfxSource.Sine, 140f, 0.35f, 0.001f, 0.04f).Glide(70f, 0.015f);
        return p;
    }

    private static SfxPatch KillConfirm()
    {
        var p = P("Oldurme", SfxCategory.Impact, 0.25f, 90);
        p.Add(SfxSource.Sine, 70f, 0.6f, 0.001f, 0.12f).Glide(45f, 0.05f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.0005f, 0.01f).High(3000f);
        return p;
    }

    private static SfxPatch Gib()
    {
        var p = P("Parcalanma", SfxCategory.Impact, 0.45f, 91);
        p.drive = 0.5f;
        p.Add(SfxSource.Noise, 0f, 0.8f, 0.001f, 0.09f).Low(700f);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.003f, 0.22f, 0.02f).Band(250f, 1400f).Lfo(28f, 0.7f);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.0005f, 0.02f, 0.01f).High(2200f);
        p.Add(SfxSource.Sine, 80f, 0.5f, 0.001f, 0.08f).Glide(40f, 0.06f);
        return p;
    }

    private static SfxPatch Heartbeat()
    {
        var p = P("KalpAtisi", SfxCategory.UI, 0.5f, 92);
        p.Add(SfxSource.Sine, 58f, 0.9f, 0.004f, 0.11f).Glide(42f, 0.08f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.004f, 0.05f).Low(150f);
        p.Add(SfxSource.Sine, 52f, 0.65f, 0.004f, 0.1f, 0.2f).Glide(38f, 0.08f);
        return p;
    }

    /// <summary>A bullet passing the ear: a fast, falling hiss with a thin whistle.</summary>
    private static SfxPatch Whiz()
    {
        var p = P("Vizilti", SfxCategory.Weapon, 0.22f, 93);
        p.Add(SfxSource.Noise, 0f, 0.7f, 0.012f, 0.1f).Band(1800f, 7000f).Lfo(55f, 0.3f);
        p.Add(SfxSource.Sine, 2400f, 0.18f, 0.01f, 0.09f).Glide(900f, 0.1f);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0.002f, 0.03f, 0.01f).High(4000f);
        return p;
    }

    /// <summary>A radio key-up before an enemy shout: click, crackle, short tone.</summary>
    private static SfxPatch Radio()
    {
        var p = P("Telsiz", SfxCategory.UI, 0.35f, 94);
        p.drive = 0.55f;
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.0005f, 0.006f).High(2000f);
        p.Add(SfxSource.Noise, 0f, 0.45f, 0.004f, 0.16f, 0.01f).Band(900f, 3200f).Lfo(38f, 0.7f);
        p.Add(SfxSource.Square, 1250f, 0.08f, 0.002f, 0.05f, 0.02f);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.0005f, 0.008f, 0.24f).High(2000f);
        return p;
    }

    private static SfxPatch BulletWall()
    {
        var p = P("MermiDuvar", SfxCategory.Impact, 0.15f, 37);
        p.Add(SfxSource.Noise, 0f, 0.6f, 0.0003f, 0.02f).High(1000f);
        p.Add(SfxSource.Metal, 3200f, 0.08f, 0.0003f, 0.012f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.001f, 0.04f).Low(500f);
        return p;
    }

    private static SfxPatch Flesh()
    {
        var p = P("Et", SfxCategory.Impact, 0.13f, 38);
        p.drive = 0.2f;
        p.Add(SfxSource.Noise, 0f, 0.7f, 0.001f, 0.04f).Low(500f);
        p.Add(SfxSource.Sine, 90f, 0.4f, 0.001f, 0.04f).Glide(60f, 0.02f);
        return p;
    }

    private static SfxPatch HealthPickup()
    {
        var p = P("Can", SfxCategory.Pickup, 0.5f, 39);
        p.Add(SfxSource.Warm, 523.25f, 0.2f, 0.003f, 0.1f).Repeat(3, 0.05f, "0 4 7");
        p.Add(SfxSource.Sine, 1046.5f, 0.05f, 0.05f, 0.2f, 0.15f).Shape(SfxShape.Swell).Lfo(12f, 0.4f);
        return p;
    }

    private static SfxPatch AmmoPickup()
    {
        var p = P("Cephane", SfxCategory.Pickup, 0.18f, 40);
        Clink(p, 0f, 1500f, 0.12f);
        Clink(p, 0.05f, 1700f, 0.10f);
        return p;
    }

    // ---- World ----

    private static SfxPatch SlidingDoor()
    {
        var p = P("KapiKayar", SfxCategory.Mechanism, 1.05f, 41);
        p.Add(SfxSource.Noise, 0f, 0.4f, 0.2f, 0.6f).Shape(SfxShape.Swell).Band(100f, 600f);
        p.Add(SfxSource.Sine, 70f, 0.08f, 0.2f, 0.6f).Shape(SfxShape.Swell);
        p.Add(SfxSource.Sine, 110f, 0.5f, 0.001f, 0.06f, 0.8f).Glide(60f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.001f, 0.04f, 0.8f).Low(600f);
        return p;
    }

    private static SfxPatch Alarm()
    {
        var p = P("Alarm", SfxCategory.Alert, 1.05f, 42);
        p.Add(SfxSource.Triangle, 660f, 0.22f, 0.02f, 0.2f).Shape(SfxShape.Swell).Low(3000f).Repeat(4, 0.25f, "0 -4");
        return p;
    }

    private static SfxPatch Growl()
    {
        var p = P("Hirlama", SfxCategory.Creature, 0.8f, 43);
        p.drive = 0.3f;
        p.Add(SfxSource.Saw, 110f, 0.3f, 0.08f, 0.5f).Shape(SfxShape.Swell).Glide(70f, 0.4f).Low(900f).Lfo(24f, 0.5f);
        p.Add(SfxSource.Noise, 0f, 0.15f, 0.08f, 0.5f).Shape(SfxShape.Swell).Band(200f, 900f).Lfo(24f, 0.5f);
        return p;
    }

    private static SfxPatch TorchClick()
    {
        var p = P("FenerDugme", SfxCategory.Mechanism, 0.06f, 44);
        p.Add(SfxSource.Metal, 2300f, 0.12f, 0.0004f, 0.008f);
        p.Add(SfxSource.Noise, 0f, 0.15f, 0.0003f, 0.004f).High(2500f);
        p.Add(SfxSource.Sine, 900f, 0.05f, 0.0005f, 0.006f, 0.012f);
        return p;
    }

    private static SfxPatch Zap()
    {
        var p = P("Elektrik", SfxCategory.Mechanism, 0.2f, 45);
        p.drive = 0.4f;
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.0005f, 0.015f).High(2000f).Repeat(3, 0.035f);
        p.Add(SfxSource.Square, 120f, 0.12f, 0.001f, 0.03f).Low(2500f).Repeat(2, 0.05f);
        return p;
    }

    private static SfxPatch SirenLoop()
    {
        var p = P("Siren", SfxCategory.Alert, 2f, 46);
        p.loop = true;
        p.normalize = true;
        p.volume = 0.6f;
        p.Add(SfxSource.Triangle, 660f, 0.22f, 0.05f, 0.45f).Shape(SfxShape.Swell).Low(3000f).Repeat(4, 0.5f, "0 -4");
        return p;
    }

    // ---- Ambience loops ----

    private static SfxPatch Loop(string name, float seconds, int seed, float volume)
    {
        var p = P(name, SfxCategory.Ambience, seconds, seed);
        p.loop = true;
        p.normalize = true;
        p.volume = volume;
        return p;
    }

    private static SfxPatch Wind()
    {
        var p = Loop("Ruzgar", 10f, 50, 0.55f);
        p.Add(SfxSource.Noise, 0f, 0.16f, 0f, 0f).Shape(SfxShape.Sustain).Band(42f, 290f).Lfo(0.1f, 0.35f);
        p.Add(SfxSource.Noise, 0f, 0.20f, 0f, 0f).Shape(SfxShape.Sustain).Low(60f);
        p.Add(SfxSource.Noise, 0f, 0.05f, 0f, 0f).Shape(SfxShape.Sustain).Band(900f, 1400f).Lfo(0.2f, 0.8f);
        return p;
    }

    private static SfxPatch Water()
    {
        var p = Loop("Su", 8f, 51, 0.5f);
        p.Add(SfxSource.Noise, 0f, 0.12f, 0f, 0f).Shape(SfxShape.Sustain).Band(160f, 1000f).Lfo(0.25f, 0.3f);
        p.Add(SfxSource.Noise, 0f, 0.18f, 0f, 0f).Shape(SfxShape.Sustain).Low(40f);
        p.Add(SfxSource.Sine, 97f, 0.004f, 0f, 0f).Shape(SfxShape.Sustain).Lfo(0.375f, 0.5f);
        return p;
    }

    private static SfxPatch RoomTone()
    {
        var p = Loop("Ugultu", 6f, 52, 0.45f);
        p.Add(SfxSource.Sine, 50f, 0.05f, 0f, 0f).Shape(SfxShape.Sustain);
        p.Add(SfxSource.Sine, 100f, 0.03f, 0f, 0f).Shape(SfxShape.Sustain);
        p.Add(SfxSource.Noise, 0f, 0.25f, 0f, 0f).Shape(SfxShape.Sustain).Band(30f, 220f).Lfo(0.5f, 0.25f);
        return p;
    }

    // ---- Surfaces ----

    private static SfxPatch Renamed(SfxPatch p, string name)
    {
        p.name = name;
        return p;
    }

    private static SfxPatch StepMetal()
    {
        var p = P("AdimMetal", SfxCategory.Footstep, 0.15f, 70);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.001f, 0.02f).Band(400f, 3000f);
        p.Add(SfxSource.Metal, 820f, 0.08f, 0.0005f, 0.03f);
        p.Add(SfxSource.Metal, 1370f, 0.04f, 0.0005f, 0.02f);
        p.Add(SfxSource.Sine, 110f, 0.1f, 0.001f, 0.015f);
        return p;
    }

    private static SfxPatch StepWood()
    {
        var p = P("AdimAhsap", SfxCategory.Footstep, 0.13f, 71);
        p.Add(SfxSource.Sine, 150f, 0.25f, 0.001f, 0.025f).Glide(110f, 0.01f);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.0015f, 0.02f).Band(250f, 1800f);
        p.Add(SfxSource.Sine, 420f, 0.03f, 0.001f, 0.03f);
        return p;
    }

    private static SfxPatch StepGrass()
    {
        var p = P("AdimCim", SfxCategory.Footstep, 0.12f, 72);
        p.Add(SfxSource.Noise, 0f, 0.3f, 0.01f, 0.07f).Shape(SfxShape.Swell).Band(1500f, 7000f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.002f, 0.03f).Low(400f);
        return p;
    }

    private static SfxPatch StepWater()
    {
        var p = P("AdimSu", SfxCategory.Footstep, 0.2f, 73);
        p.Add(SfxSource.Noise, 0f, 0.35f, 0.005f, 0.12f).Shape(SfxShape.Swell).Band(300f, 2500f);
        p.Add(SfxSource.Sine, 350f, 0.06f, 0.002f, 0.04f, 0.02f).Glide(900f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.15f, 0.001f, 0.02f).Low(300f);
        return p;
    }

    private static SfxPatch HitMetal()
    {
        var p = P("IsabetMetal", SfxCategory.Impact, 0.25f, 74);
        p.Add(SfxSource.Metal, 2400f, 0.25f, 0.0003f, 0.05f);
        p.Add(SfxSource.Metal, 3700f, 0.1f, 0.0003f, 0.03f);
        p.Add(SfxSource.Noise, 0f, 0.4f, 0.0003f, 0.01f).High(2000f);
        return p;
    }

    private static SfxPatch HitWood()
    {
        var p = P("IsabetAhsap", SfxCategory.Impact, 0.12f, 75);
        p.Add(SfxSource.Noise, 0f, 0.5f, 0.0005f, 0.02f).Band(300f, 2500f);
        p.Add(SfxSource.Sine, 220f, 0.3f, 0.001f, 0.02f).Glide(150f, 0.01f);
        return p;
    }

    private static SfxPatch HitDirt()
    {
        var p = P("IsabetToprak", SfxCategory.Impact, 0.2f, 76);
        p.Add(SfxSource.Noise, 0f, 0.55f, 0.001f, 0.04f).Low(700f);
        p.Add(SfxSource.Noise, 0f, 0.2f, 0.002f, 0.08f, 0.01f).Band(800f, 3000f);
        return p;
    }

    private static SfxPatch HitWater()
    {
        var p = P("IsabetSu", SfxCategory.Impact, 0.25f, 77);
        p.Add(SfxSource.Noise, 0f, 0.4f, 0.003f, 0.15f).Shape(SfxShape.Swell).Band(500f, 5000f);
        p.Add(SfxSource.Sine, 600f, 0.05f, 0.002f, 0.04f, 0.01f).Glide(1500f, 0.03f);
        return p;
    }

    // ---- Music stems ----

    /// <summary>
    /// A four-bar placeholder loop in a minor key (i–VI): kind 0 = pad, 1 = pulse, 2 = drums and bass.
    /// Stems with the same tempo have the same length, so a MusicSet can stack them.
    /// </summary>
    public static SfxPatch Stem(string name, int kind, float bpm, float root, int seed)
    {
        float beat = 60f / Mathf.Clamp(bpm, 40f, 220f);
        float bar = beat * 4f;
        var p = P(name, SfxCategory.Music, bar * 4f, seed);
        p.loop = true;
        p.normalize = true;
        string bass = Halves(32, "0", "-4");
        switch (kind)
        {
            case 0:
                p.volume = 0.5f;
                p.room = 0.4f;
                p.roomSize = 0.8f;
                p.Add(SfxSource.Warm, root, 0.14f, bar * 0.6f, bar * 1.4f).Shape(SfxShape.Swell).Low(1200f).Repeat(2, bar * 2f, "0 -4");
                p.Add(SfxSource.Warm, root * Mathf.Pow(2f, 3f / 12f), 0.09f, bar * 0.6f, bar * 1.4f).Shape(SfxShape.Swell).Low(1200f).Repeat(2, bar * 2f, "0 0");
                p.Add(SfxSource.Warm, root * Mathf.Pow(2f, 7f / 12f), 0.08f, bar * 0.6f, bar * 1.4f).Shape(SfxShape.Swell).Low(1200f).Repeat(2, bar * 2f, "0 1");
                p.Add(SfxSource.Noise, 0f, 0.02f, 0f, 0f).Shape(SfxShape.Sustain).Band(400f, 2000f).Lfo(1f / (bar * 4f), 0.6f);
                break;
            case 1:
                p.volume = 0.5f;
                p.drive = 0.15f;
                p.Add(SfxSource.Saw, root * 0.5f, 0.3f, 0.003f, beat * 0.12f).Low(700f).Repeat(32, beat * 0.5f, bass);
                p.Add(SfxSource.Noise, 0f, 0.06f, 0.001f, 0.015f).High(5000f).Repeat(64, beat * 0.25f);
                break;
            default:
                p.volume = 0.55f;
                p.drive = 0.35f;
                p.Add(SfxSource.Sine, 65f, 0.8f, 0.001f, beat * 0.2f).Glide(42f, 0.03f).Repeat(16, beat);
                p.Add(SfxSource.Noise, 0f, 0.45f, 0.001f, beat * 0.15f, beat).Band(900f, 6000f).Repeat(8, beat * 2f);
                p.Add(SfxSource.Sine, 190f, 0.2f, 0.001f, 0.05f, beat).Repeat(8, beat * 2f);
                p.Add(SfxSource.Noise, 0f, 0.12f, 0.0005f, 0.02f, beat * 0.5f).High(7000f).Repeat(16, beat);
                p.Add(SfxSource.Square, root * 0.5f, 0.18f, 0.003f, beat * 0.15f).Low(900f).Repeat(32, beat * 0.5f, bass);
                break;
        }
        return p;
    }

    private static string Halves(int count, string first, string second)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < count; i++) sb.Append(i > 0 ? " " : "").Append(i < count / 2 ? first : second);
        return sb.ToString();
    }

    // ---- Random and mutation ----

    public static SfxPatch Random(SfxCategory category, int seed)
    {
        var rng = new System.Random(seed);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        float Log(float a, float b) => a * Mathf.Pow(b / a, (float)rng.NextDouble());
        bool Chance(float probability) => rng.NextDouble() < probability;
        var p = new SfxPatch { name = "Rastgele", category = category, seed = seed };
        switch (category)
        {
            case SfxCategory.Weapon:
            {
                p.duration = R(0.25f, 0.55f);
                p.drive = R(0.1f, 0.5f);
                p.room = Chance(0.6f) ? R(0.08f, 0.3f) : 0f;
                p.roomSize = R(0.2f, 0.6f);
                float thump = Log(110f, 280f);
                p.Add(SfxSource.Sine, thump, R(0.5f, 0.8f), 0.0005f, R(0.02f, 0.07f)).Glide(thump * R(0.25f, 0.45f), R(0.006f, 0.02f));
                p.Add(SfxSource.Noise, 0f, R(0.5f, 0.85f), 0.0003f, R(0.01f, 0.03f)).High(Log(800f, 2500f));
                p.Add(SfxSource.Noise, 0f, R(0.2f, 0.4f), 0.001f, R(0.03f, 0.12f)).Low(Log(600f, 1800f));
                if (Chance(0.4f)) p.Add(SfxSource.Metal, Log(1800f, 3500f), R(0.03f, 0.08f), 0.001f, R(0.015f, 0.04f), R(0.01f, 0.05f));
                break;
            }
            case SfxCategory.Impact:
            {
                p.duration = R(0.1f, 0.3f);
                p.drive = Chance(0.5f) ? R(0.1f, 0.4f) : 0f;
                p.Add(SfxSource.Noise, 0f, R(0.4f, 0.8f), 0.001f, R(0.02f, 0.06f)).Low(Log(300f, 1200f));
                float thud = Log(60f, 150f);
                p.Add(SfxSource.Sine, thud, R(0.3f, 0.6f), 0.001f, R(0.02f, 0.06f)).Glide(thud * R(0.5f, 0.8f), R(0.01f, 0.03f));
                if (Chance(0.4f)) p.Add(SfxSource.Metal, Log(700f, 3500f), R(0.05f, 0.2f), 0.0005f, R(0.01f, 0.04f));
                if (Chance(0.3f)) p.Add(SfxSource.Noise, 0f, R(0.2f, 0.5f), 0.0003f, R(0.008f, 0.02f)).High(Log(1000f, 3000f));
                break;
            }
            case SfxCategory.Footstep:
            {
                p.duration = R(0.1f, 0.18f);
                p.Add(SfxSource.Noise, 0f, R(0.3f, 0.5f), R(0.001f, 0.003f), R(0.02f, 0.04f)).Band(Log(70f, 200f), Log(400f, 1400f));
                p.Add(SfxSource.Sine, Log(70f, 150f), R(0.05f, 0.16f), 0.001f, R(0.012f, 0.02f));
                if (Chance(0.5f))
                    p.Add(SfxSource.Noise, 0f, R(0.1f, 0.25f), 0.004f, R(0.02f, 0.05f), R(0.015f, 0.035f)).Band(Log(1000f, 2500f), Log(3000f, 8000f));
                break;
            }
            case SfxCategory.UI:
            case SfxCategory.Pickup:
            {
                bool pickup = category == SfxCategory.Pickup;
                int[] scale = pickup ? new[] { 0, 4, 7, 12, 16 } : new[] { 0, 2, 4, 7, 9, 12 };
                int notes = pickup ? rng.Next(2, 5) : rng.Next(1, 4);
                var steps = new StringBuilder();
                bool down = !pickup && Chance(0.3f);
                int at = 0;
                for (int i = 0; i < notes; i++)
                {
                    if (i > 0) at = Mathf.Min(scale.Length - 1, at + rng.Next(1, 3));
                    steps.Append(i > 0 ? " " : "").Append(down ? -scale[at] : scale[at]);
                }
                SfxSource[] sources = { SfxSource.Warm, SfxSource.Sine, SfxSource.Triangle };
                float baseHz = (pickup ? 523.25f : 440f) * Mathf.Pow(2f, rng.Next(-2, 8) / 12f);
                float gap = R(0.04f, 0.09f);
                p.duration = 0.12f + notes * gap + 0.15f;
                p.Add(sources[rng.Next(sources.Length)], baseHz, R(0.18f, 0.28f), R(0.002f, 0.006f), R(0.04f, 0.14f)).Repeat(notes, gap, steps.ToString());
                if (Chance(0.3f))
                {
                    p.room = R(0.1f, 0.25f);
                    p.roomSize = R(0.2f, 0.4f);
                }
                if (pickup && Chance(0.5f))
                    p.Add(SfxSource.Sine, baseHz * 2f, R(0.03f, 0.06f), 0.04f, R(0.15f, 0.3f), notes * gap).Shape(SfxShape.Swell).Lfo(R(8f, 14f), 0.4f);
                break;
            }
            case SfxCategory.Explosion:
            {
                p.duration = R(1f, 2f);
                p.drive = R(0.3f, 0.6f);
                p.room = R(0.2f, 0.45f);
                p.roomSize = R(0.5f, 0.9f);
                p.Add(SfxSource.Noise, 0f, R(0.7f, 1f), 0.002f, R(0.2f, 0.5f)).Low(Log(500f, 1400f));
                float boom = Log(60f, 120f);
                p.Add(SfxSource.Sine, boom, R(0.5f, 0.8f), 0.001f, R(0.15f, 0.35f)).Glide(boom * R(0.3f, 0.5f), R(0.08f, 0.2f));
                p.Add(SfxSource.Noise, 0f, R(0.3f, 0.6f), 0.0005f, R(0.02f, 0.05f)).High(Log(1000f, 2500f));
                p.Add(SfxSource.Noise, 0f, R(0.3f, 0.6f), R(0.03f, 0.08f), R(0.4f, 0.8f), R(0.03f, 0.1f)).Low(Log(120f, 300f));
                break;
            }
            case SfxCategory.Mechanism:
            {
                int clicks = rng.Next(1, 4);
                float t = R(0f, 0.02f);
                for (int i = 0; i < clicks; i++)
                {
                    Clink(p, t, Log(600f, 2600f), R(0.08f, 0.25f));
                    t += R(0.05f, 0.15f);
                }
                p.Add(SfxSource.Noise, 0f, R(0.15f, 0.3f), 0.005f, R(0.02f, 0.05f), R(0f, 0.05f)).Low(Log(400f, 900f));
                p.duration = t + 0.1f;
                break;
            }
            case SfxCategory.Alert:
            {
                bool square = Chance(0.5f);
                int repeats = rng.Next(2, 5);
                int[] intervals = { 3, 4, 5, 7 };
                float attack = R(0.01f, 0.04f), decay = R(0.06f, 0.18f);
                float gap = attack + decay + R(0f, 0.06f);
                var layer = p.Add(square ? SfxSource.Square : SfxSource.Triangle, Log(500f, 1000f), R(0.15f, 0.22f), attack, decay)
                    .Shape(SfxShape.Swell).Repeat(repeats, gap, "0 -" + intervals[rng.Next(intervals.Length)]);
                if (square) layer.Low(Log(1500f, 3500f));
                p.duration = repeats * gap + 0.1f;
                break;
            }
            case SfxCategory.Creature:
            {
                float growl = Log(70f, 160f);
                float rate = R(15f, 35f);
                float attack = R(0.03f, 0.1f), decay = R(0.3f, 0.6f);
                p.duration = attack + decay + 0.1f;
                p.drive = R(0.2f, 0.5f);
                p.Add(SfxSource.Saw, growl, R(0.2f, 0.35f), attack, decay).Shape(SfxShape.Swell)
                    .Glide(growl * R(0.6f, 0.9f), R(0.2f, 0.5f)).Low(Log(600f, 1500f)).Lfo(rate, R(0.3f, 0.7f));
                p.Add(SfxSource.Noise, 0f, R(0.1f, 0.2f), attack, decay).Shape(SfxShape.Swell)
                    .Band(Log(150f, 400f), Log(700f, 1600f)).Lfo(rate, R(0.3f, 0.6f));
                break;
            }
            case SfxCategory.Music:
            {
                float bpm = Mathf.Round(R(85f, 130f));
                float root = 110f * Mathf.Pow(2f, rng.Next(-5, 3) / 12f);
                p = Stem("Rastgele", rng.Next(3), bpm, root, seed);
                break;
            }
            default:
            {
                p.loop = true;
                p.normalize = true;
                p.volume = R(0.4f, 0.6f);
                p.duration = Mathf.Round(R(6f, 12f));
                p.Add(SfxSource.Noise, 0f, R(0.15f, 0.3f), 0f, 0f).Shape(SfxShape.Sustain).Band(Log(30f, 200f), Log(250f, 1500f)).Lfo(R(0.08f, 0.3f), R(0.2f, 0.5f));
                p.Add(SfxSource.Noise, 0f, R(0.1f, 0.2f), 0f, 0f).Shape(SfxShape.Sustain).Low(Log(30f, 80f));
                if (Chance(0.5f)) p.Add(SfxSource.Sine, Log(45f, 120f), R(0.02f, 0.05f), 0f, 0f).Shape(SfxShape.Sustain);
                if (Chance(0.4f))
                {
                    float whistle = Log(800f, 1500f);
                    p.Add(SfxSource.Noise, 0f, R(0.04f, 0.08f), 0f, 0f).Shape(SfxShape.Sustain).Band(whistle, whistle * 1.3f).Lfo(R(0.1f, 0.3f), R(0.6f, 0.9f));
                }
                break;
            }
        }
        return p;
    }

    /// <summary>
    /// Copy with every layer nudged: amount 0.15 is a clear variation, 0.05 a subtle take of the same
    /// sound. Music keeps its timing and transposes all layers together so it stays in tune.
    /// </summary>
    public static SfxPatch Mutate(SfxPatch source, int seed, float amount)
    {
        SfxPatch p = source.Clone();
        var rng = new System.Random(seed);
        float Jitter(float value, float a) => value * (1f + ((float)rng.NextDouble() * 2f - 1f) * a);
        bool music = p.category == SfxCategory.Music;
        float shared = Mathf.Pow(2f, Mathf.Round(((float)rng.NextDouble() * 2f - 1f) * amount * 20f) / 12f);
        foreach (SfxLayer l in p.layers)
        {
            l.gain = Jitter(l.gain, amount);
            float ratio = music ? shared : Mathf.Pow(2f, ((float)rng.NextDouble() * 2f - 1f) * amount * 4f / 12f);
            l.pitch *= ratio;
            l.pitchEnd *= ratio;
            l.attack = Jitter(l.attack, amount * 0.5f);
            l.decay = Jitter(l.decay, amount);
            l.sweep = Jitter(l.sweep, amount);
            if (l.lowCut > 0f) l.lowCut = Jitter(l.lowCut, amount);
            if (l.highCut < 20000f) l.highCut = Jitter(l.highCut, amount);
            if (l.delay > 0f && !music) l.delay = Jitter(l.delay, amount * 0.5f);
        }
        if (p.drive > 0f) p.drive = Mathf.Clamp01(Jitter(p.drive, amount));
        if (p.room > 0f) p.room = Mathf.Clamp01(Jitter(p.room, amount));
        p.seed = seed;
        return p;
    }

    /// <summary>ASCII PascalCase for file names: "Kapı açılış" → "KapiAcilis".</summary>
    public static string SafeName(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "Ses";
        var sb = new StringBuilder();
        bool upper = true;
        foreach (char raw in text)
        {
            char c = Fold(raw);
            if (char.IsLetterOrDigit(c) && c < 128)
            {
                sb.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            else upper = true;
        }
        return sb.Length > 0 ? sb.ToString() : "Ses";
    }

    private static char Fold(char c)
    {
        switch (c)
        {
            case 'ç': return 'c';
            case 'Ç': return 'C';
            case 'ğ': return 'g';
            case 'Ğ': return 'G';
            case 'ı': return 'i';
            case 'İ': return 'I';
            case 'ö': return 'o';
            case 'Ö': return 'O';
            case 'ş': return 's';
            case 'Ş': return 'S';
            case 'ü': return 'u';
            case 'Ü': return 'U';
            case 'â': return 'a';
            case 'î': return 'i';
            case 'û': return 'u';
            default: return c;
        }
    }

    public static string FileName(SfxPatch patch) =>
        patch.category == SfxCategory.Music ? $"MUS_{SafeName(patch.name)}" : $"SFX_{patch.category}_{SafeName(patch.name)}";
}
