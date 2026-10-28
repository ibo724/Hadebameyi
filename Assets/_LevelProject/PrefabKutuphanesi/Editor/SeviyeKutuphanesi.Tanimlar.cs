// Seviye Tasarımı — prefab tanımları. Her Ekle(...) satırı bir prefab.
// Pivot kuralları:
//   Döşeme/çatı      : üst yüzeyin köşesi (y = 0 yürünen yüzey), +X ve +Z'ye uzanır.
//   Tavan            : alt yüzeyin köşesi (tavan yüksekliğine koyulur).
//   Duvar/korkuluk   : alt kenar, başlangıç ucu, kalınlığın ortası; +X'e uzanır.
//   Siper/eşya/araç  : alt merkez.
//   Merdiven/rampa   : alt-ön kenarın ortası; +Z yönünde yükselir.
//   Kanal            : dış kabuğun alt-başlangıç ortası; +X'e uzanır.

using System.Collections.Generic;
using UnityEngine;

namespace SeviyeTasarim.EditorAraclari
{
    public static partial class SeviyeKutuphanesi
    {
        static void Tanimla()
        {
            Gelistirici();
            Zemin();
            Duvarlar();
            TavanCati();
            MerdivenRampa();
            PlatformKorkuluk();
            KapiPencereKanal();
            Siperler();
            Endustriyel();
            Araclar();
            DisMekan();
            Ofis();
            HazirOdalar();
            OynanisHacimleri();
        }

        // ================================================================== 00 GELİŞTİRİCİ (EditorOnly)
        static void Gelistirici()
        {
            const string K = "00_Gelistirici";
            Ekle(K, "GLS_Manken_Oyuncu_1.7m", () => Manken(1.7f, 1.5f, "Gelistirici"), false, true);
            Ekle(K, "GLS_Manken_Oyuncu_Comelmis_1.1m", () => Manken(1.1f, 1.0f, "Gelistirici"), false, true);
            Ekle(K, "GLS_Manken_Dusman_1.8m", () => Manken(1.8f, 1.6f, "Tehlike"), false, true);

            Ekle(K, "GLS_GozSeviyesi_Duzlemleri", () =>
            {
                var k = Kok(); var t = k.transform;
                var hs = new[] { (1.4f, "HacimTetik"), (1.5f, "HacimKontrol"), (1.6f, "HacimOlum") };
                int i = 0;
                foreach (var (h, m) in hs)
                {
                    Kutu(t, "Duzlem_" + S(h) + "m", new Vector3(i * 4.5f, h, 0f), new Vector3(4f, 0.005f, 4f), m, false);
                    i++;
                }
                return k;
            }, false, true);

            Ekle(K, "GLS_Isaret_OyuncuBaslangic", () => Isaret("Merdiven"), false, true);
            Ekle(K, "GLS_Isaret_DusmanDogma", () => Isaret("Tehlike"), false, true);
            Ekle(K, "GLS_Isaret_Devriye", () =>
            {
                var k = Kok(); var t = k.transform;
                Silindir(t, "Disk", new Vector3(0f, 0.025f, 0f), 0.4f, 0.05f, "Tirmanma", false);
                Kutu(t, "Direk", new Vector3(0f, 0.55f, 0f), new Vector3(0.05f, 1f, 0.05f), "Tirmanma", false);
                return k;
            }, false, true);
            Ekle(K, "GLS_Isaret_Hedef", () =>
            {
                var k = Kok(); var t = k.transform;
                Kutu(t, "Direk", new Vector3(0f, 1.5f, 0f), new Vector3(0.06f, 3f, 0.06f), "Gelistirici", false);
                Kutu(t, "Bayrak", new Vector3(0.25f, 2.75f, 0f), new Vector3(0.5f, 0.35f, 0.02f), "Gelistirici", false);
                return k;
            }, false, true);

            foreach (var L in new[] { 1, 5, 10 })
                Ekle(K, "GLS_Cetvel_" + L + "m", () =>
                {
                    var k = Kok(); var t = k.transform;
                    for (int i = 0; i < L; i++)
                        Kutu(t, "Metre_" + (i + 1), new Vector3(i + 0.5f, 0.025f, 0f), new Vector3(1f, 0.05f, 0.1f),
                            i % 2 == 0 ? "Gelistirici" : "Duvar", false);
                    return k;
                }, false, true);

            Ekle(K, "GLS_YukseklikCetveli_4m", () =>
            {
                var k = Kok(); var t = k.transform;
                for (int i = 0; i < 8; i++)
                    Kutu(t, "Bant_" + S(i * 0.5f) + "-" + S((i + 1) * 0.5f), new Vector3(0f, i * 0.5f + 0.25f, 0f),
                        new Vector3(0.1f, 0.5f, 0.1f), i % 2 == 0 ? "Gelistirici" : "Duvar", false);
                return k;
            }, false, true);

            // --- Metrik testleri (çarpışmalı; Play Mode'da oyuncuyla denenir)
            Ekle(K, "GLS_Metrik_Yukseklik", () =>
            {
                var k = Kok(); var t = k.transform;
                var bloklar = new[]
                {
                    (0.25f, "Merdiven"), (0.40f, "Merdiven"), (0.45f, "Merdiven"),      // yürünür
                    (0.60f, "Tirmanma"), (1.00f, "Tirmanma"), (1.25f, "Tirmanma"), (1.35f, "Tirmanma"), // zıplanır
                    (1.40f, "SiperAlcak"),                                                // zor zıplama
                    (1.45f, "Tehlike"), (1.50f, "Tehlike"),                               // ölü bant
                    (1.55f, "Metal"), (2.00f, "Metal"), (2.50f, "Metal"), (2.70f, "Metal"), // tırmanılır
                    (3.00f, "Duvar")                                                      // duvar
                };
                int i = 0;
                foreach (var (h, m) in bloklar)
                {
                    Kutu(t, "Blok_" + S(h) + "m", new Vector3(i * 2.5f, h * 0.5f, 0f), new Vector3(1.5f, h, 1.5f), m);
                    i++;
                }
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_KapiGenisligi", () =>
            {
                var k = Kok();
                var gen = new[] { 0.8f, 1.0f, 1.25f, 1.5f, 2.0f, 3.0f };
                var ac = new List<Rect>();
                float x = 1f;
                foreach (var g in gen) { ac.Add(new Rect(x, 0f, g, 2.5f)); x += g + 1f; }
                Duvar(k.transform, x, IC_Y, IC_T, "Duvar", ac);
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_KapiYuksekligi", () =>
            {
                var k = Kok();
                var yuk = new[] { 2.0f, 2.2f, 2.5f, 3.0f };
                var ac = new List<Rect>();
                float x = 1f;
                foreach (var h in yuk) { ac.Add(new Rect(x, 0f, 1.5f, h)); x += 2.5f; }
                Duvar(k.transform, x, IC_Y, IC_T, "Duvar", ac);
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_Koridor_2-3-4m", () =>
            {
                var k = Kok(); var t = k.transform;
                Plaka(t, 10f, 12f, 0f, DOS_T, "Zemin", null);
                foreach (var z in new[] { 0f, 2f, 5f, 9f })
                    Duvar(t, 10f, IC_Y, IC_T, "Duvar", null, new Vector3(0f, 0f, z), 0f, true, "Duvar_z" + S(z));
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_Comelme", () =>
            {
                var k = Kok(); var t = k.transform;
                var aciklik = new[] { 1.0f, 1.15f, 1.25f, 1.5f };
                int i = 0;
                foreach (var h in aciklik)
                {
                    float x = i * 3f;
                    KutuAB(t, "Tunel_" + S(h) + "_SolDuvar", new Vector3(x - 0.25f, 0f, 0f), new Vector3(x, h + 0.25f, 4f), "Duvar");
                    KutuAB(t, "Tunel_" + S(h) + "_SagDuvar", new Vector3(x + 1.5f, 0f, 0f), new Vector3(x + 1.75f, h + 0.25f, 4f), "Duvar");
                    KutuAB(t, "Tunel_" + S(h) + "_Tavan", new Vector3(x - 0.25f, h, 0f), new Vector3(x + 1.75f, h + 0.25f, 4f), "Tehlike");
                    i++;
                }
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_Egim", () =>
            {
                var k = Kok(); var t = k.transform;
                var acilar = new[] { 15f, 20f, 30f, 40f, 45f, 50f };
                int i = 0;
                foreach (var a in acilar)
                {
                    Rampa(t, "Rampa_" + S(a) + "derece", 2f, 2f, a, new Vector3(i * 3f, 0f, 0f), 0f,
                        a <= 30f ? "Merdiven" : a < 45f ? "Tirmanma" : "Tehlike");
                    i++;
                }
                return k;
            }, false, true);

            Ekle(K, "GLS_Metrik_Bosluk", () =>
            {
                var k = Kok(); var t = k.transform;
                var bosluk = new[] { 1f, 2f, 3f, 4f };
                int i = 0;
                foreach (var g in bosluk)
                {
                    float x = i * 4f;
                    KutuAB(t, "Bosluk_" + S(g) + "m_Baslangic", new Vector3(x, 0f, 0f), new Vector3(x + 2f, 1f, 3f), "Tirmanma");
                    KutuAB(t, "Bosluk_" + S(g) + "m_Bitis", new Vector3(x, 0f, 3f + g), new Vector3(x + 2f, 1f, 6f + g), "Merdiven");
                    i++;
                }
                return k;
            }, false, true);
        }

        static GameObject Manken(float boy, float goz, string mat)
        {
            var k = Kok(); var t = k.transform;
            Silindir(t, "Govde", new Vector3(0f, boy * 0.5f, 0f), 0.6f, boy, mat, false);
            Kutu(t, "GozCizgisi", new Vector3(0f, goz, 0.3f), new Vector3(0.4f, 0.03f, 0.04f), "Pervaz", false);
            Kutu(t, "Yon", new Vector3(0f, goz - 0.2f, 0.45f), new Vector3(0.08f, 0.08f, 0.3f), mat, false);
            return k;
        }

        static GameObject Isaret(string mat)
        {
            var k = Kok(); var t = k.transform;
            Silindir(t, "Disk", new Vector3(0f, 0.015f, 0f), 1f, 0.03f, mat, false);
            Kutu(t, "Ok", new Vector3(0f, 0.04f, 0.55f), new Vector3(0.15f, 0.03f, 0.6f), mat, false);
            return k;
        }

        // ================================================================== 01 ZEMİN
        static void Zemin()
        {
            const string K = "01_Zemin";
            var olculer = new[]
            {
                (1f, 1f), (1f, 2f), (2f, 2f), (2f, 4f), (3f, 3f), (4f, 3f), (4f, 4f), (4f, 8f),
                (8f, 3f), (8f, 8f), (8f, 16f), (16f, 16f), (32f, 32f)
            };
            foreach (var (x, z) in olculer)
                Ekle(K, "ZMN_" + S(x) + "x" + S(z), () => PlakaPrefab(x, z, 0f, DOS_T, "Zemin"));

            Ekle(K, "ZMN_4x4_Delik2x2", () => PlakaPrefab(4f, 4f, 0f, DOS_T, "Zemin", new Rect(1f, 1f, 2f, 2f)));
            Ekle(K, "ZMN_4x4_KanalDeligi1.5", () => PlakaPrefab(4f, 4f, 0f, DOS_T, "Zemin", new Rect(1.25f, 1.25f, 1.5f, 1.5f)));
            Ekle(K, "ZMN_8x8_Delik4x4", () => PlakaPrefab(8f, 8f, 0f, DOS_T, "Zemin", new Rect(2f, 2f, 4f, 4f)));
            Ekle(K, "ZMN_4x8_MerdivenBoslugu2x6", () => PlakaPrefab(4f, 8f, 0f, DOS_T, "Zemin", new Rect(1f, 1f, 2f, 6f)));
            Ekle(K, "ZMN_8x8_MerdivenBoslugu4x6", () => PlakaPrefab(8f, 8f, 0f, DOS_T, "Zemin", new Rect(0.5f, 1f, 4f, 6f)));
        }

        // ================================================================== 02 DUVAR
        static void Duvarlar()
        {
            const string K = "02_Duvar";

            // --- iç, düz
            foreach (var L in new[] { 0.5f, 1f, 2f, 3f, 4f, 8f })
                Ekle(K, "DVR_Ic_Duz_" + S(L) + "m", () => DuvarPrefab(L, IC_Y, IC_T, "Duvar"));
            foreach (var L in new[] { 1f, 2f, 4f, 8f })
                Ekle(K, "DVR_Ic_Duz_" + S(L) + "m_Y4", () => DuvarPrefab(L, KAT_Y, IC_T, "Duvar"));

            // --- iç, kapılı
            Ekle(K, "DVR_Ic_KapiTek_2m", () => DuvarPrefab(2f, IC_Y, IC_T, "Duvar", new Rect(0.25f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiTek_3m", () => DuvarPrefab(3f, IC_Y, IC_T, "Duvar", new Rect(0.75f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiTek_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1.25f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiTekKenar_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(0.5f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiGenis_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1f, 0f, 2f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiCift_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(0.5f, 0f, 3f, 3f)));
            Ekle(K, "DVR_Ic_GenisGecis_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(0f, 0f, 4f, 3f)));
            Ekle(K, "DVR_Ic_GenisGecis_8m", () => DuvarPrefab(8f, IC_Y, IC_T, "Duvar", new Rect(0f, 0f, 8f, 3f)));
            Ekle(K, "DVR_Ic_KapiTek_4m_Y4", () => DuvarPrefab(4f, KAT_Y, IC_T, "Duvar", new Rect(1.25f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Ic_KapiCift_4m_Y4", () => DuvarPrefab(4f, KAT_Y, IC_T, "Duvar", new Rect(0.5f, 0f, 3f, 3f)));
            Ekle(K, "DVR_Ic_KapiVePencere_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar",
                new Rect(0.25f, 0f, 1.5f, 2.5f), new Rect(2.25f, 1f, 1.5f, 1.2f)));

            // --- iç, pencereli
            Ekle(K, "DVR_Ic_PencereAlcak_2m", () => DuvarPrefab(2f, IC_Y, IC_T, "Duvar", new Rect(0.4f, 1f, 1.2f, 1.2f)));
            Ekle(K, "DVR_Ic_PencereAlcak_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1f, 1f, 2f, 1.2f)));
            Ekle(K, "DVR_Ic_PencereYuksek_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1f, 1.6f, 2f, 1f)));
            Ekle(K, "DVR_Ic_PencereGenis_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(0.5f, 1f, 3f, 1.4f)));
            Ekle(K, "DVR_Ic_PencereCift_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar",
                new Rect(0.4f, 1f, 1.2f, 1.2f), new Rect(2.4f, 1f, 1.2f, 1.2f)));
            Ekle(K, "DVR_Ic_Vitrin_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(0.25f, 0.4f, 3.5f, 2.6f)));
            Ekle(K, "DVR_Ic_ServisPenceresi_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1.25f, 1f, 1.5f, 0.8f)));

            // --- iç, kanal ağzı (1.5×1.5 delik, kanal dış ölçüsüne tam oturur)
            Ekle(K, "DVR_Ic_KanalAgzi_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1.25f, 0f, 1.5f, 1.5f)));
            Ekle(K, "DVR_Ic_KanalAgziYuksek_4m", () => DuvarPrefab(4f, IC_Y, IC_T, "Duvar", new Rect(1.25f, 1f, 1.5f, 1.5f)));

            // --- alçak ve bölme duvarlar (siper)
            foreach (var L in new[] { 1f, 2f, 4f })
                Ekle(K, "DVR_Yarim_" + S(L) + "m_Y1", () => DuvarPrefab(L, 1f, IC_T, "SiperAlcak"), true);
            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "DVR_Bolme_" + S(L) + "m_Y2", () => DuvarPrefab(L, 2f, IC_T, "SiperYuksek"), true);
            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "DVR_Bariyer_Gecilmez_" + S(L) + "m_Y1.45", () => DuvarPrefab(L, 1.45f, 0.15f, "Metal"));

            // --- dış cephe, 4 m
            foreach (var L in new[] { 1f, 2f, 4f, 8f })
                Ekle(K, "DVR_Dis_Duz_" + S(L) + "m_Y4", () => DuvarPrefab(L, KAT_Y, DIS_T, "DisCephe"));
            Ekle(K, "DVR_Dis_KapiTek_4m_Y4", () => DuvarPrefab(4f, KAT_Y, DIS_T, "DisCephe", new Rect(1.25f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Dis_KapiCift_4m_Y4", () => DuvarPrefab(4f, KAT_Y, DIS_T, "DisCephe", new Rect(0.5f, 0f, 3f, 3f)));
            Ekle(K, "DVR_Dis_Pencere_4m_Y4", () => DuvarPrefab(4f, KAT_Y, DIS_T, "DisCephe", new Rect(1f, 1f, 2f, 1.2f)));
            Ekle(K, "DVR_Dis_PencereCift_8m_Y4", () => DuvarPrefab(8f, KAT_Y, DIS_T, "DisCephe",
                new Rect(1f, 1f, 2f, 1.2f), new Rect(5f, 1f, 2f, 1.2f)));
            Ekle(K, "DVR_Dis_KanalAgzi_4m_Y4", () => DuvarPrefab(4f, KAT_Y, DIS_T, "DisCephe", new Rect(1.25f, 0f, 1.5f, 1.5f)));

            // --- dış cephe, 8 m (depo / hangar)
            foreach (var L in new[] { 2f, 4f, 8f })
                Ekle(K, "DVR_Dis_Duz_" + S(L) + "m_Y8", () => DuvarPrefab(L, 8f, DIS_T, "DisCephe"));
            Ekle(K, "DVR_Dis_KapiTek_4m_Y8", () => DuvarPrefab(4f, 8f, DIS_T, "DisCephe", new Rect(1.25f, 0f, 1.5f, 2.5f)));
            Ekle(K, "DVR_Dis_YuklemeKapisi_8m_Y8", () => DuvarPrefab(8f, 8f, DIS_T, "DisCephe", new Rect(2f, 0f, 4f, 4f)));
            Ekle(K, "DVR_Dis_RampaKapisi_4m_Y8", () => DuvarPrefab(4f, 8f, DIS_T, "DisCephe", new Rect(0.5f, 1.2f, 3f, 3.5f)));
            Ekle(K, "DVR_Dis_HangarKapisi_8m_Y8", () => DuvarPrefab(8f, 8f, DIS_T, "DisCephe", new Rect(1f, 0f, 6f, 5f)));
            Ekle(K, "DVR_Dis_PencereSerit_8m_Y8", () => DuvarPrefab(8f, 8f, DIS_T, "DisCephe", new Rect(0.5f, 5.5f, 7f, 1.2f)));
            Ekle(K, "DVR_Dis_Pencere2Kat_4m_Y8", () => DuvarPrefab(4f, 8f, DIS_T, "DisCephe",
                new Rect(1f, 1f, 2f, 1.2f), new Rect(1f, 5f, 2f, 1.2f)));
            Ekle(K, "DVR_Dis_KapiVePencere2Kat_4m_Y8", () => DuvarPrefab(4f, 8f, DIS_T, "DisCephe",
                new Rect(1.25f, 0f, 1.5f, 2.5f), new Rect(1f, 5f, 2f, 1.2f)));

            // --- köşe kolonları (iki duvarın dış köşe boşluğunu kapatır)
            foreach (var (T, H) in new[] { (0.25f, 3.5f), (0.25f, 4f), (0.5f, 4f), (0.5f, 8f) })
                Ekle(K, "DVR_KoseKolonu_" + S(T) + "_Y" + S(H), () =>
                {
                    var k = Kok();
                    Kutu(k.transform, "Kolon", new Vector3(0f, H * 0.5f, 0f), new Vector3(T, H, T),
                        T > 0.3f ? "DisCephe" : "Duvar");
                    return k;
                });
        }

        // ================================================================== 03 TAVAN / ÇATI
        static void TavanCati()
        {
            const string K = "03_Tavan_Cati";
            foreach (var (x, z) in new[] { (2f, 2f), (4f, 4f), (4f, 8f), (8f, 8f) })
                Ekle(K, "TVN_" + S(x) + "x" + S(z), () => PlakaPrefab(x, z, DOS_T, DOS_T, "Tavan"));
            Ekle(K, "TVN_4x4_Isiklik2x2", () => PlakaPrefab(4f, 4f, DOS_T, DOS_T, "Tavan", new Rect(1f, 1f, 2f, 2f)));
            Ekle(K, "TVN_4x4_KanalDeligi1.5", () => PlakaPrefab(4f, 4f, DOS_T, DOS_T, "Tavan", new Rect(1.25f, 1.25f, 1.5f, 1.5f)));

            foreach (var (x, z) in new[] { (4f, 4f), (8f, 8f) })
                Ekle(K, "CTI_Duz_" + S(x) + "x" + S(z), () => PlakaPrefab(x, z, 0f, DOS_T, "Cati"));

            foreach (var L in new[] { 1f, 2f, 4f })
                Ekle(K, "CTI_Parapet_" + S(L) + "m_Y1", () => DuvarPrefab(L, 1f, IC_T, "DisCephe"));
            Ekle(K, "CTI_ParapetKose", () =>
            {
                var k = Kok();
                Kutu(k.transform, "Kose", new Vector3(0f, 0.5f, 0f), new Vector3(IC_T, 1f, IC_T), "DisCephe");
                return k;
            });

            foreach (var a in new[] { 15f, 30f })
                Ekle(K, "CTI_Egimli_4x8_" + S(a) + "derece", () =>
                {
                    var k = Kok();
                    float h = 8f * Mathf.Tan(a * Mathf.Deg2Rad);
                    ProfilUzat(k.transform, "Egim", 4f, new[] { new Vector2(0f, 0f), new Vector2(8f, h), new Vector2(8f, 0f) },
                        Vector3.zero, 0f, "Cati");
                    return k;
                });

            Ekle(K, "CTI_Isiklik_4x4", () =>
            {
                var k = Kok(); var t = k.transform;
                Plaka(t, 4f, 4f, 0f, DOS_T, "Cati", new List<Rect> { new Rect(1f, 1f, 2f, 2f) });
                KutuAB(t, "Bordur_G", new Vector3(0.85f, 0f, 0.85f), new Vector3(3.15f, 0.4f, 1f), "Metal");
                KutuAB(t, "Bordur_K", new Vector3(0.85f, 0f, 3f), new Vector3(3.15f, 0.4f, 3.15f), "Metal");
                KutuAB(t, "Bordur_B", new Vector3(0.85f, 0f, 1f), new Vector3(1f, 0.4f, 3f), "Metal");
                KutuAB(t, "Bordur_D", new Vector3(3f, 0f, 1f), new Vector3(3.15f, 0.4f, 3f), "Metal");
                KutuAB(t, "Cam", new Vector3(0.85f, 0.4f, 0.85f), new Vector3(3.15f, 0.44f, 3.15f), "Cam");
                return k;
            });

            Ekle(K, "CTI_KlimaUnitesi", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-1f, 0f, -0.75f), new Vector3(1f, 1.2f, 0.75f), "Metal");
                Silindir(t, "Fan", new Vector3(0.4f, 1.25f, 0f), 0.8f, 0.1f, "Pervaz", false);
                return k;
            }, true);
            Ekle(K, "CTI_Baca", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Baca", new Vector3(0f, 0.75f, 0f), 0.6f, 1.5f, "Metal");
                return k;
            });
            Ekle(K, "CTI_CatiCikisKulubesi_2.5x2.5", () => Kulube(2.5f, 2.5f, 2.6f, 0.2f, 1.5f, 2.5f, false, "DisCephe"));

            foreach (var L in new[] { 4f, 8f })
                Ekle(K, "KRS_Kiris_" + S(L) + "m", () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Kiris", new Vector3(0f, -0.6f, -0.15f), new Vector3(L, 0f, 0.15f), "Metal");
                    return k;
                });
            Ekle(K, "KRS_Kafes_8m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "UstBaslik", new Vector3(0f, -0.1f, -0.08f), new Vector3(8f, 0f, 0.08f), "Metal", false);
                KutuAB(t, "AltBaslik", new Vector3(0f, -1.0f, -0.08f), new Vector3(8f, -0.9f, 0.08f), "Metal", false);
                float diag = Mathf.Sqrt(1f + 0.8f * 0.8f);
                float aci = Mathf.Atan2(0.8f, 1f) * Mathf.Rad2Deg;
                for (int i = 0; i <= 8; i++)
                {
                    KutuAB(t, "Dikme_" + i, new Vector3(i - 0.04f, -0.9f, -0.05f), new Vector3(i + 0.04f, -0.1f, 0.05f), "Metal", false);
                    if (i < 8)
                        KutuQ(t, "Capraz_" + i, new Vector3(i + 0.5f, -0.5f, 0f), new Vector3(diag, 0.06f, 0.06f), "Metal", false,
                            Quaternion.Euler(0f, 0f, i % 2 == 0 ? aci : -aci));
                }
                Carpisma(t, "Carpisma", new Vector3(4f, -0.55f, 0f), new Vector3(8f, 0.9f, 0.16f));
                return k;
            });
        }

        // ================================================================== 04 MERDİVEN / RAMPA
        static void MerdivenRampa()
        {
            const string K = "04_Merdiven_Rampa";
            foreach (var W in new[] { 1.5f, 2f, 3f })
                foreach (var H in new[] { 0.5f, 1f, 2f, 4f })
                    Ekle(K, "MRD_Duz_G" + S(W) + "_Y" + S(H), () =>
                    {
                        var k = Kok();
                        Merdiven(k.transform, "Merdiven", W, H, Vector3.zero, 0f);
                        return k;
                    });

            Ekle(K, "MRD_Duz_G2_Y4_Sahanlikli", () =>
            {
                var k = Kok(); var t = k.transform;
                float L1 = Merdiven(t, "Kol1", 2f, 2f, Vector3.zero, 0f);
                KutuAB(t, "Sahanlik", new Vector3(-1f, 0f, L1), new Vector3(1f, 2f, L1 + 2f), "Merdiven");
                Merdiven(t, "Kol2", 2f, 2f, new Vector3(0f, 2f, L1 + 2f), 0f);
                return k;
            });

            Ekle(K, "MRD_UDonus_G2_Y4", () => UDonus(2f));
            Ekle(K, "MRD_UDonus_G1.5_Y4", () => UDonus(1.5f));
            Ekle(K, "MRD_LDonus_G2_Y4", () =>
            {
                var k = Kok(); var t = k.transform;
                float L = Merdiven(t, "Kol1", 2f, 2f, Vector3.zero, 0f);
                KutuAB(t, "Sahanlik", new Vector3(-1f, 0f, L), new Vector3(1f, 2f, L + 2f), "Merdiven");
                // ikinci kol +X yönünde (yaw 90: +Z -> +X)
                Merdiven(t, "Kol2", 2f, 2f, new Vector3(1f, 2f, L + 1f), 90f);
                return k;
            });

            foreach (var (x, z) in new[] { (1.5f, 1.5f), (2f, 2f), (3f, 3f), (2f, 4f) })
                foreach (var H in new[] { 1f, 2f })
                    Ekle(K, "MRD_Sahanlik_" + S(x) + "x" + S(z) + "_Y" + S(H), () =>
                    {
                        var k = Kok();
                        KutuAB(k.transform, "Sahanlik", new Vector3(-x * 0.5f, 0f, -z * 0.5f), new Vector3(x * 0.5f, H, z * 0.5f), "Merdiven");
                        return k;
                    });

            Ekle(K, "MRD_Doner_G1.5_Y4_360", () => Doner(4f, 360f, 16));
            Ekle(K, "MRD_Doner_G1.5_Y2_180", () => Doner(2f, 180f, 8));

            foreach (var a in new[] { 15f, 20f, 30f })
                foreach (var W in new[] { 2f, 4f })
                    foreach (var H in new[] { 1f, 2f })
                        Ekle(K, "RMP_" + S(a) + "derece_G" + S(W) + "_Y" + S(H), () =>
                        {
                            var k = Kok();
                            Rampa(k.transform, "Rampa", W, H, a, Vector3.zero, 0f);
                            return k;
                        });
            Ekle(K, "RMP_Yukleme_G4_Y1.2_10derece", () =>
            {
                var k = Kok();
                Rampa(k.transform, "Rampa", 4f, 1.2f, 10f, Vector3.zero, 0f, "Zemin");
                return k;
            });
        }

        static GameObject UDonus(float W)
        {
            var k = Kok(); var t = k.transform;
            float L = Merdiven(t, "Kol1", W, 2f, Vector3.zero, 0f);
            // sahanlık iki kolun toplam genişliği kadar
            KutuAB(t, "Sahanlik", new Vector3(-W * 0.5f, 0f, L), new Vector3(W * 1.5f, 2f, L + W), "Merdiven");
            // ikinci kol geri döner (yaw 180), alt-ön kenarı sahanlığın önünde
            Merdiven(t, "Kol2", W, 2f, new Vector3(W, 2f, L), 180f);
            return k;
        }

        static GameObject Doner(float H, float derece, int basamak)
        {
            var k = Kok(); var t = k.transform;
            var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCurvedStair(UnityEngine.ProBuilder.PivotLocation.Center,
                1.5f, H, 0.5f, derece, basamak, true);
            Yerlestir(pb, t, "DonerMerdiven", new Vector3(0f, H * 0.5f, 0f), Quaternion.identity, M("Merdiven"));
            MeshCarpisma(pb, false);
            Silindir(t, "OrtaKolon", new Vector3(0f, H * 0.5f, 0f), 1.0f, H, "Metal");
            return k;
        }

        // ================================================================== 05 PLATFORM / KORKULUK
        static void PlatformKorkuluk()
        {
            const string K = "05_Platform_Korkuluk";

            foreach (var (x, z) in new[] { (2f, 2f), (4f, 4f) })
                foreach (var H in new[] { 0.2f, 0.4f })
                    Ekle(K, "BLK_Seki_" + S(x) + "x" + S(z) + "_Y" + S(H), () => Blok(x, z, H, "Zemin"));
            foreach (var (x, z) in new[] { (1f, 1f), (2f, 2f) })
                foreach (var H in new[] { 1f, 1.25f })
                    Ekle(K, "BLK_Ziplama_" + S(x) + "x" + S(z) + "_Y" + S(H), () => Blok(x, z, H, "Tirmanma"), true);
            foreach (var (x, z) in new[] { (2f, 2f), (4f, 2f) })
                foreach (var H in new[] { 2f, 2.5f })
                    Ekle(K, "BLK_Tirmanma_" + S(x) + "x" + S(z) + "_Y" + S(H), () => Blok(x, z, H, "Tirmanma"), true);
            Ekle(K, "BLK_Gecilmez_2x2_Y1.45", () => Blok(2f, 2f, 1.45f, "Tehlike"), true);
            Ekle(K, "BLK_Duvar_2x2_Y3", () => Blok(2f, 2f, 3f, "Duvar"), true);

            foreach (var (x, z) in new[] { (4f, 4f), (4f, 8f), (8f, 8f) })
            {
                Ekle(K, "PLT_AsmaKat_" + S(x) + "x" + S(z) + "_Y4", () => AsmaKat(x, z, false));
                Ekle(K, "PLT_AsmaKat_" + S(x) + "x" + S(z) + "_Y4_Korkuluklu", () => AsmaKat(x, z, true));
            }

            foreach (var L in new[] { 2f, 4f, 8f })
                Ekle(K, "KTW_YurumeYolu_" + S(L) + "m", () => YurumeYolu(L, 0f));
            Ekle(K, "KTW_YurumeYolu_4m_Destekli_Y4", () => YurumeYolu(4f, 4f));
            Ekle(K, "KTW_Kose_1.5", () => YurumeHucre(false, true, false, true));
            Ekle(K, "KTW_T_1.5", () => YurumeHucre(false, false, false, true));
            Ekle(K, "KTW_Bitis_1.5", () => YurumeHucre(false, true, true, true));
            foreach (var H in new[] { 3f, 4f, 6f })
                Ekle(K, "KTW_Destek_Y" + S(H), () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Destek", new Vector3(-0.125f, -H, -0.125f), new Vector3(0.125f, 0f, 0.125f), "Metal");
                    return k;
                });

            foreach (var L in new[] { 1f, 2f, 4f })
                Ekle(K, "KRK_Korkuluk_" + S(L) + "m_Y1", () =>
                {
                    var k = Kok();
                    Korkuluk(k.transform, L, 1f, Vector3.zero, 0f);
                    return k;
                });
            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "KRK_CamKorkuluk_" + S(L) + "m_Y1", () =>
                {
                    var k = Kok(); var t = k.transform;
                    KutuAB(t, "Cam", new Vector3(0f, 0.05f, -0.02f), new Vector3(L, 0.95f, 0.02f), "Cam", false);
                    KutuAB(t, "Kupeste", new Vector3(0f, 0.95f, -0.04f), new Vector3(L, 1f, 0.04f), "Metal", false);
                    Carpisma(t, "Carpisma", new Vector3(L * 0.5f, 0.5f, 0f), new Vector3(L, 1f, 0.1f));
                    return k;
                });
            Ekle(K, "KRK_KoseDikmesi_Y1", () =>
            {
                var k = Kok();
                Kutu(k.transform, "Dikme", new Vector3(0f, 0.5f, 0f), new Vector3(0.06f, 1f, 0.06f), "Metal");
                return k;
            });

            foreach (var H in new[] { 2f, 4f })
                Ekle(K, "ISK_Iskele_2x4_Y" + S(H), () =>
                {
                    var k = Kok(); var t = k.transform;
                    foreach (var p in new[] { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(0f, 2f), new Vector2(4f, 2f), new Vector2(2f, 0f), new Vector2(2f, 2f) })
                        KutuAB(t, "Boru", new Vector3(p.x - 0.03f, 0f, p.y - 0.03f), new Vector3(p.x + 0.03f, H + 1f, p.y + 0.03f), "Metal", false);
                    KutuAB(t, "Tabla", new Vector3(0f, H - 0.06f, 0f), new Vector3(4f, H, 2f), "Esya");
                    Korkuluk(t, 4f, 1f, new Vector3(0f, H, 0f), 0f, "Metal", "Korkuluk_On");
                    Korkuluk(t, 4f, 1f, new Vector3(0f, H, 2f), 0f, "Metal", "Korkuluk_Arka");
                    float d = Mathf.Sqrt(4f + H * H);
                    float aci = Mathf.Atan2(H, 2f) * Mathf.Rad2Deg;
                    KutuQ(t, "Capraz_1", new Vector3(1f, H * 0.5f, -0.05f), new Vector3(d, 0.05f, 0.05f), "Metal", false, Quaternion.Euler(0f, 0f, aci));
                    KutuQ(t, "Capraz_2", new Vector3(3f, H * 0.5f, -0.05f), new Vector3(d, 0.05f, 0.05f), "Metal", false, Quaternion.Euler(0f, 0f, -aci));
                    return k;
                });
        }

        static GameObject Blok(float x, float z, float h, string mat)
        {
            var k = Kok();
            KutuAB(k.transform, "Blok", new Vector3(-x * 0.5f, 0f, -z * 0.5f), new Vector3(x * 0.5f, h, z * 0.5f), mat);
            return k;
        }

        static GameObject AsmaKat(float X, float Z, bool korkuluk)
        {
            var k = Kok(); var t = k.transform;
            Plaka(t, X, Z, KAT_Y, DOS_T, "Metal", null, default, "Doseme");
            float[] xs = X > 4f ? new[] { 0.15f, X * 0.5f, X - 0.15f } : new[] { 0.15f, X - 0.15f };
            float[] zs = Z > 4f ? new[] { 0.15f, Z * 0.5f, Z - 0.15f } : new[] { 0.15f, Z - 0.15f };
            int i = 0;
            foreach (var x in xs)
                foreach (var z in zs)
                    Kutu(t, "Kolon_" + (++i), new Vector3(x, (KAT_Y - DOS_T) * 0.5f, z), new Vector3(0.3f, KAT_Y - DOS_T, 0.3f), "Metal");
            if (korkuluk)
            {
                // Arka kenar (z = Z) duvara yaslanır diye açık bırakıldı; ön ve iki yan korkuluklu.
                Korkuluk(t, X, 1f, new Vector3(0f, KAT_Y, 0.03f), 0f, "Metal", "Korkuluk_On");
                Korkuluk(t, Z, 1f, new Vector3(0.03f, KAT_Y, 0f), -90f, "Metal", "Korkuluk_Sol");
                Korkuluk(t, Z, 1f, new Vector3(X - 0.03f, KAT_Y, 0f), -90f, "Metal", "Korkuluk_Sag");
            }
            return k;
        }

        static GameObject YurumeYolu(float L, float destekY)
        {
            var k = Kok(); var t = k.transform;
            const float W = 1.5f;
            KutuAB(t, "Tabla", new Vector3(0f, -0.1f, -W * 0.5f), new Vector3(L, 0f, W * 0.5f), "Metal");
            Korkuluk(t, L, 1f, new Vector3(0f, 0f, -W * 0.5f + 0.03f), 0f, "Metal", "Korkuluk_Sol");
            Korkuluk(t, L, 1f, new Vector3(0f, 0f, W * 0.5f - 0.03f), 0f, "Metal", "Korkuluk_Sag");
            if (destekY > 0f)
                foreach (var x in new[] { 0.3f, L - 0.3f })
                    KutuAB(t, "Destek", new Vector3(x - 0.125f, -destekY, -0.125f), new Vector3(x + 0.125f, -0.1f, 0.125f), "Metal");
            return k;
        }

        /// 1.5×1.5 yürüme yolu hücresi. Parametreler: korkuluk olan kenarlar (-X, +X, -Z, +Z).
        static GameObject YurumeHucre(bool xEksi, bool xArti, bool zEksi, bool zArti)
        {
            var k = Kok(); var t = k.transform;
            const float W = 1.5f, h = W * 0.5f;
            KutuAB(t, "Tabla", new Vector3(0f, -0.1f, -h), new Vector3(W, 0f, h), "Metal");
            if (zEksi) Korkuluk(t, W, 1f, new Vector3(0f, 0f, -h + 0.03f), 0f, "Metal", "Korkuluk_ZEksi");
            if (zArti) Korkuluk(t, W, 1f, new Vector3(0f, 0f, h - 0.03f), 0f, "Metal", "Korkuluk_ZArti");
            if (xEksi) Korkuluk(t, W, 1f, new Vector3(0.03f, 0f, -h), -90f, "Metal", "Korkuluk_XEksi");
            if (xArti) Korkuluk(t, W, 1f, new Vector3(W - 0.03f, 0f, -h), -90f, "Metal", "Korkuluk_XArti");
            return k;
        }

        // ================================================================== 06 KAPI / PENCERE / KANAL
        static void KapiPencereKanal()
        {
            const string K = "06_Kapi_Pencere_Kanal";

            Ekle(K, "KPI_Kanat_Tek_1.5x2.5", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Kanat", new Vector3(0f, 0f, -0.03f), new Vector3(1.5f, 2.5f, 0.03f), "Esya");
                return k;
            });
            Ekle(K, "KPI_Kanat_Cift_3x3", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Kanat_Sol", new Vector3(0f, 0f, -0.03f), new Vector3(1.49f, 3f, 0.03f), "Esya");
                KutuAB(t, "Kanat_Sag", new Vector3(1.51f, 0f, -0.03f), new Vector3(3f, 3f, 0.03f), "Esya");
                return k;
            });
            foreach (var (w, h) in new[] { (3f, 3.5f), (4f, 4f), (6f, 5f) })
                Ekle(K, "KPI_Kepenk_" + S(w) + "x" + S(h), () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Kepenk", new Vector3(0f, 0f, -0.05f), new Vector3(w, h, 0.05f), "Metal");
                    return k;
                });

            // Pervazlar: açıklığın sol-alt köşesi pivot; 0.25'lik duvarı sarar (derinlik 0.35).
            Ekle(K, "PRV_Kapi_1.5x2.5", () => Pervaz(1.5f, 2.5f, false));
            Ekle(K, "PRV_Kapi_3x3", () => Pervaz(3f, 3f, false));
            Ekle(K, "PRV_Pencere_2x1.2", () => Pervaz(2f, 1.2f, true));
            Ekle(K, "PRV_Pencere_1.2x1.2", () => Pervaz(1.2f, 1.2f, true));

            foreach (var (w, h) in new[] { (1.2f, 1.2f), (2f, 1.2f), (3f, 1.4f), (1.5f, 2.5f), (3.5f, 2.6f), (7f, 1.2f) })
                Ekle(K, "CAM_Panel_" + S(w) + "x" + S(h), () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Cam", new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.02f), "Cam");
                    return k;
                });

            foreach (var L in new[] { 1.5f, 3f, 6f })
                Ekle(K, "HVL_Kanal_Duz_" + S(L) + "m", () => Kanal(L, false, false, true, true));
            Ekle(K, "HVL_Kanal_Kose", () => Kanal(KANAL_DIS, false, true, true, false));
            Ekle(K, "HVL_Kanal_T", () => Kanal(KANAL_DIS, false, false, true, false));
            Ekle(K, "HVL_Kanal_Arti", () => Kanal(KANAL_DIS, false, false, false, false));
            Ekle(K, "HVL_Kanal_Bitis", () => Kanal(KANAL_DIS, false, true, true, true));
            Ekle(K, "HVL_Kanal_Izgara", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Izgara", new Vector3(-0.025f, 0f, -0.75f), new Vector3(0.025f, 1.5f, 0.75f), "Pervaz");
                return k;
            });
        }

        static GameObject Pervaz(float w, float h, bool pencere)
        {
            var k = Kok(); var t = k.transform;
            const float p = 0.1f, d = 0.175f;
            KutuAB(t, "Sol", new Vector3(-p, pencere ? -p : 0f, -d), new Vector3(0f, h + p, d), "Pervaz", false);
            KutuAB(t, "Sag", new Vector3(w, pencere ? -p : 0f, -d), new Vector3(w + p, h + p, d), "Pervaz", false);
            KutuAB(t, "Ust", new Vector3(0f, h, -d), new Vector3(w, h + p, d), "Pervaz", false);
            if (pencere) KutuAB(t, "Denizlik", new Vector3(0f, -p, -d - 0.05f), new Vector3(w, 0f, d + 0.05f), "Pervaz", false);
            return k;
        }

        // ================================================================== 07 SİPER (katman 3)
        static void Siperler()
        {
            const string K = "07_Siper";
            foreach (var L in new[] { 1f, 2f, 3f, 4f })
                Ekle(K, "SPR_Alcak_" + S(L) + "m", () => SiperKutu(L, 1f, 0.5f, "SiperAlcak"), true);
            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "SPR_AlcakInce_" + S(L) + "m", () => SiperKutu(L, 1f, 0.25f, "SiperAlcak"), true);
            foreach (var L in new[] { 1f, 2f, 3f, 4f })
                Ekle(K, "SPR_Yuksek_" + S(L) + "m", () => SiperKutu(L, 2f, 0.5f, "SiperYuksek"), true);

            Ekle(K, "SPR_Alcak_L_2x2", () => SiperL(2f, 1f, "SiperAlcak"), true);
            Ekle(K, "SPR_Yuksek_L_2x2", () => SiperL(2f, 2f, "SiperYuksek"), true);
            Ekle(K, "SPR_Alcak_U_3x2", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Arka", new Vector3(-1.5f, 0f, 0f), new Vector3(1.5f, 1f, 0.5f), "SiperAlcak");
                KutuAB(t, "Sol", new Vector3(-1.5f, 0f, -1.5f), new Vector3(-1f, 1f, 0f), "SiperAlcak");
                KutuAB(t, "Sag", new Vector3(1f, 0f, -1.5f), new Vector3(1.5f, 1f, 0f), "SiperAlcak");
                return k;
            }, true);

            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "SPR_KumTorbasi_" + S(L) + "m", () => KumTorbasi(L), true);
            Ekle(K, "SPR_KumTorbasi_L_2x2", () =>
            {
                var k = Kok(); var t = k.transform;
                var a = KumTorbasi(2f); a.transform.SetParent(t, false); a.transform.localPosition = new Vector3(0f, 0f, 0f);
                var b = KumTorbasi(1.3f); b.transform.SetParent(t, false);
                b.transform.localPosition = new Vector3(-0.65f, 0f, -1f); b.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                return k;
            }, true);
            Ekle(K, "SPR_BetonBariyer_3m", () =>
            {
                var k = Kok();
                var prof = new[] { new Vector2(-0.3f, 0f), new Vector2(-0.12f, 1f), new Vector2(0.12f, 1f), new Vector2(0.3f, 0f) };
                ProfilUzat(k.transform, "Bariyer", 3f, prof, new Vector3(-1.5f, 0f, 0f), 0f, "Duvar");
                return k;
            }, true);

            foreach (var a in new[] { 0.5f, 1f })
                foreach (var H in new[] { 3.5f, 4f, 8f })
                    Ekle(K, "SUT_Kare_" + S(a) + "_Y" + S(H), () =>
                    {
                        var k = Kok();
                        Kutu(k.transform, "Sutun", new Vector3(0f, H * 0.5f, 0f), new Vector3(a, H, a), "Duvar");
                        return k;
                    }, true);
            foreach (var d in new[] { 0.5f, 1f })
                foreach (var H in new[] { 3.5f, 8f })
                    Ekle(K, "SUT_Yuvarlak_D" + S(d) + "_Y" + S(H), () =>
                    {
                        var k = Kok();
                        Silindir(k.transform, "Sutun", new Vector3(0f, H * 0.5f, 0f), d, H, "Duvar");
                        return k;
                    }, true);

            foreach (var a in new[] { 0.5f, 0.75f, 1f, 1.5f, 2f })
                Ekle(K, "KSA_Kasa_" + S(a), () => Kasa(a), true);
            Ekle(K, "KSA_Uzun_2x1x1", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Kasa", new Vector3(-1f, 0f, -0.5f), new Vector3(1f, 1f, 0.5f), "Esya");
                return k;
            }, true);
            Ekle(K, "KSA_Yigin_2Kat", () => KasaYigin(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 0f) }), true);
            Ekle(K, "KSA_Yigin_3Kat", () => KasaYigin(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 0f), new Vector3(0f, 2f, 0f) }), true);
            Ekle(K, "KSA_Yigin_Basamakli", () => KasaYigin(new[] { new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 0f) }), true);
            Ekle(K, "KSA_Yigin_Piramit", () => KasaYigin(new[]
            {
                new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f),
                new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(0f, 2f, 0f)
            }), true);
            Ekle(K, "KSA_Yigin_Duzensiz", () => KasaYigin(new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(1.1f, 0f, 0.3f), new Vector3(0.4f, 0f, 1.2f), new Vector3(0.2f, 1f, 0.15f)
            }), true);

            Ekle(K, "VRL_Varil", () => { var k = Kok(); Varil(k.transform, Vector3.zero, "Metal"); return k; }, true);
            Ekle(K, "VRL_Varil_Patlayici", () => { var k = Kok(); Varil(k.transform, Vector3.zero, "Tehlike"); return k; }, true);
            Ekle(K, "VRL_Grup_3", () =>
            {
                var k = Kok(); var t = k.transform;
                Varil(t, new Vector3(-0.33f, 0f, 0f), "Metal");
                Varil(t, new Vector3(0.33f, 0f, 0f), "Metal");
                Varil(t, new Vector3(0f, 0f, 0.57f), "Metal");
                return k;
            }, true);
            Ekle(K, "VRL_Grup_4_Paletli", () =>
            {
                var k = Kok(); var t = k.transform;
                Palet(t, Vector3.zero);
                foreach (var p in new[] { new Vector3(-0.3f, 0.15f, -0.3f), new Vector3(0.3f, 0.15f, -0.3f), new Vector3(-0.3f, 0.15f, 0.3f), new Vector3(0.3f, 0.15f, 0.3f) })
                    Varil(t, p, "Metal");
                return k;
            }, true);
            Ekle(K, "VRL_Devrik", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Varil", new Vector3(0f, 0.3f, 0f), 0.6f, 0.9f, "Metal", true, new Vector3(0f, 0f, 90f));
                return k;
            }, true);
        }

        static GameObject SiperKutu(float L, float H, float T, string mat)
        {
            var k = Kok();
            KutuAB(k.transform, "Siper", new Vector3(-L * 0.5f, 0f, -T * 0.5f), new Vector3(L * 0.5f, H, T * 0.5f), mat);
            return k;
        }

        static GameObject SiperL(float L, float H, string mat)
        {
            var k = Kok(); var t = k.transform;
            KutuAB(t, "Kol_X", new Vector3(-L * 0.5f, 0f, -0.25f), new Vector3(L * 0.5f, H, 0.25f), mat);
            KutuAB(t, "Kol_Z", new Vector3(-L * 0.5f, 0f, 0.25f), new Vector3(-L * 0.5f + 0.5f, H, L - 0.25f), mat);
            return k;
        }

        static GameObject KumTorbasi(float L)
        {
            var k = Kok(); var t = k.transform;
            KutuAB(t, "Sira_1", new Vector3(-L * 0.5f, 0f, -0.4f), new Vector3(L * 0.5f, 0.35f, 0.4f), "Esya");
            KutuAB(t, "Sira_2", new Vector3(-L * 0.5f + 0.1f, 0.35f, -0.33f), new Vector3(L * 0.5f - 0.1f, 0.7f, 0.33f), "Esya");
            KutuAB(t, "Sira_3", new Vector3(-L * 0.5f + 0.2f, 0.7f, -0.26f), new Vector3(L * 0.5f - 0.2f, 1.0f, 0.26f), "Esya");
            return k;
        }

        static GameObject Kasa(float a)
        {
            var k = Kok();
            KutuAB(k.transform, "Kasa", new Vector3(-a * 0.5f, 0f, -a * 0.5f), new Vector3(a * 0.5f, a, a * 0.5f), "Esya");
            return k;
        }

        static GameObject KasaYigin(Vector3[] konumlar)
        {
            var k = Kok(); var t = k.transform;
            int i = 0;
            foreach (var p in konumlar)
                KutuAB(t, "Kasa_" + (++i), p + new Vector3(-0.5f, 0f, -0.5f), p + new Vector3(0.5f, 1f, 0.5f), "Esya");
            return k;
        }

        static void Varil(Transform t, Vector3 taban, string mat)
        {
            Silindir(t, "Varil", taban + new Vector3(0f, 0.45f, 0f), 0.6f, 0.9f, mat);
        }

        static void Palet(Transform t, Vector3 taban)
        {
            KutuAB(t, "Palet_Ust", taban + new Vector3(-0.6f, 0.1f, -0.5f), taban + new Vector3(0.6f, 0.15f, 0.5f), "Esya", false);
            foreach (var z in new[] { -0.45f, 0f, 0.45f })
                KutuAB(t, "Palet_Kizak", taban + new Vector3(-0.6f, 0f, z - 0.05f), taban + new Vector3(0.6f, 0.1f, z + 0.05f), "Esya", false);
            Carpisma(t, "Palet_Carpisma", taban + new Vector3(0f, 0.075f, 0f), new Vector3(1.2f, 0.15f, 1f));
        }
    }
}
