// Seviye Tasarımı — prefab tanımları (2/2): endüstriyel, araç, dış mekân, ofis, hazır odalar, oynanış hacimleri.

using UnityEngine;

namespace SeviyeTasarim.EditorAraclari
{
    public static partial class SeviyeKutuphanesi
    {
        // ================================================================== 08 ENDÜSTRİYEL
        static void Endustriyel()
        {
            const string K = "08_Endustriyel";

            // Konteynerler: uzunluk X, genişlik Z (2.5), yükseklik 2.6. Pivot alt-orta.
            foreach (var L in new[] { 6f, 12f })
            {
                Ekle(K, "KNT_Konteyner_" + S(L) + "m", () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Konteyner", new Vector3(-L * 0.5f, 0f, -1.25f), new Vector3(L * 0.5f, 2.6f, 1.25f), "Konteyner");
                    return k;
                }, true);
                Ekle(K, "KNT_Konteyner_" + S(L) + "m_Acik", () => KonteynerBos(L, true, false), true);
                Ekle(K, "KNT_Konteyner_" + S(L) + "m_IkiUcuAcik", () => KonteynerBos(L, true, true), true);
            }
            Ekle(K, "KNT_Yigin_2Kat_6m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Alt", new Vector3(-3f, 0f, -1.25f), new Vector3(3f, 2.6f, 1.25f), "Konteyner");
                KutuAB(t, "Ust", new Vector3(-3f, 2.6f, -1.25f), new Vector3(3f, 5.2f, 1.25f), "Metal");
                return k;
            }, true);
            Ekle(K, "KNT_Yigin_Kademeli_6m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Alt_1", new Vector3(-3f, 0f, -1.25f), new Vector3(3f, 2.6f, 1.25f), "Konteyner");
                KutuAB(t, "Alt_2", new Vector3(-3f, 0f, 1.35f), new Vector3(3f, 2.6f, 3.85f), "Metal");
                KutuAB(t, "Ust", new Vector3(-3f, 2.6f, 1.35f), new Vector3(3f, 5.2f, 3.85f), "Konteyner");
                return k;
            }, true);

            // Raflar
            foreach (var H in new[] { 4f, 6f })
            {
                Ekle(K, "RAF_Depo_3m_Y" + S(H), () => Raf(1, H, false), true);
                Ekle(K, "RAF_Depo_3m_Y" + S(H) + "_Dolu", () => Raf(1, H, true), true);
                Ekle(K, "RAF_Depo_Sira_9m_Y" + S(H), () => Raf(3, H, true), true);
            }

            // Paletler
            Ekle(K, "PLT_Palet", () => { var k = Kok(); Palet(k.transform, Vector3.zero); return k; });
            Ekle(K, "PLT_Palet_Yigini", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Yigin", new Vector3(-0.6f, 0f, -0.5f), new Vector3(0.6f, 0.75f, 0.5f), "Esya");
                return k;
            }, true);
            Ekle(K, "PLT_Palet_Yuklu", () => PaletYuklu(1f), true);
            Ekle(K, "PLT_Palet_Yuklu_Yuksek", () => PaletYuklu(1.6f), true);

            Ekle(K, "FRK_Forklift", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-1.1f, 0.2f, -0.6f), new Vector3(0.9f, 1.3f, 0.6f), "Tirmanma", false);
                foreach (var x in new[] { -0.9f, 0.3f })
                    foreach (var z in new[] { -0.55f, 0.55f })
                        KutuAB(t, "KorumaDikmesi", new Vector3(x - 0.03f, 1.3f, z - 0.03f), new Vector3(x + 0.03f, 2.2f, z + 0.03f), "Pervaz", false);
                KutuAB(t, "KorumaTavani", new Vector3(-0.95f, 2.15f, -0.6f), new Vector3(0.35f, 2.2f, 0.6f), "Pervaz");
                KutuAB(t, "Direk", new Vector3(0.9f, 0.1f, -0.4f), new Vector3(1.0f, 2.4f, 0.4f), "Pervaz");
                foreach (var z in new[] { -0.3f, 0.3f })
                    KutuAB(t, "Catal", new Vector3(1.0f, 0.1f, z - 0.075f), new Vector3(2.2f, 0.15f, z + 0.075f), "Pervaz", false);
                foreach (var x in new[] { -0.8f, 0.6f })
                    foreach (var z in new[] { -0.55f, 0.55f })
                        Silindir(t, "Teker", new Vector3(x, 0.3f, z), 0.6f, 0.2f, "Pervaz", false, new Vector3(90f, 0f, 0f));
                Carpisma(t, "Carpisma_Govde", new Vector3(-0.1f, 0.65f, 0f), new Vector3(2.0f, 1.3f, 1.2f));
                return k;
            }, true);

            // Tanklar
            Ekle(K, "TNK_Dikey_D3_Y4", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Tank", new Vector3(0f, 2f, 0f), 3f, 4f, "Metal", true, default, 24);
                return k;
            }, true);
            Ekle(K, "TNK_Dikey_D2_Y6", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Tank", new Vector3(0f, 3f, 0f), 2f, 6f, "Metal", true, default, 20);
                return k;
            }, true);
            Ekle(K, "TNK_Yatay_D2_L5", () =>
            {
                var k = Kok(); var t = k.transform;
                Silindir(t, "Tank", new Vector3(0f, 1.4f, 0f), 2f, 5f, "Metal", true, new Vector3(0f, 0f, 90f), 20);
                foreach (var x in new[] { -1.6f, 1.6f })
                    KutuAB(t, "Kizak", new Vector3(x - 0.2f, 0f, -0.8f), new Vector3(x + 0.2f, 0.6f, 0.8f), "Pervaz");
                return k;
            }, true);
            Ekle(K, "TNK_IBC_1x1.2", () =>
            {
                var k = Kok(); var t = k.transform;
                Palet(t, Vector3.zero);
                KutuAB(t, "Tank", new Vector3(-0.55f, 0.15f, -0.5f), new Vector3(0.55f, 1.3f, 0.5f), "Cam");
                KutuAB(t, "Kafes", new Vector3(-0.6f, 1.25f, -0.52f), new Vector3(0.6f, 1.3f, 0.52f), "Metal", false);
                return k;
            }, true);

            // Borular (X ekseni boyunca; pivot başlangıç ucunun altı)
            foreach (var d in new[] { 0.3f, 0.6f })
                foreach (var L in new[] { 4f, 8f })
                    Ekle(K, "BRU_Boru_D" + S(d) + "_" + S(L) + "m", () =>
                    {
                        var k = Kok();
                        Silindir(k.transform, "Boru", new Vector3(L * 0.5f, d * 0.5f, 0f), d, L, "Metal", true, new Vector3(0f, 0f, 90f), 12);
                        return k;
                    });
            Ekle(K, "BRU_Boru_Destekli_8m_Y3", () =>
            {
                var k = Kok(); var t = k.transform;
                Silindir(t, "Boru", new Vector3(4f, 3f, 0f), 0.4f, 8f, "Metal", true, new Vector3(0f, 0f, 90f), 12);
                foreach (var x in new[] { 0.5f, 4f, 7.5f })
                {
                    KutuAB(t, "Destek", new Vector3(x - 0.08f, 0f, -0.08f), new Vector3(x + 0.08f, 2.8f, 0.08f), "Pervaz");
                    KutuAB(t, "Beşik", new Vector3(x - 0.08f, 2.7f, -0.3f), new Vector3(x + 0.08f, 2.8f, 0.3f), "Pervaz", false);
                }
                return k;
            });
            Ekle(K, "BRU_Dikey_D0.3_Y4", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Boru", new Vector3(0f, 2f, 0f), 0.3f, 4f, "Metal", true, default, 12);
                return k;
            });

            // Makineler
            Ekle(K, "MKN_Makine_Kucuk", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-0.75f, 0f, -0.6f), new Vector3(0.75f, 1f, 0.6f), "Metal");
                KutuAB(t, "Panel", new Vector3(-0.3f, 1f, -0.6f), new Vector3(0.3f, 1.2f, -0.4f), "Pervaz", false);
                return k;
            }, true);
            Ekle(K, "MKN_Makine_Orta", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Govde", new Vector3(-1f, 0f, -0.75f), new Vector3(1f, 1.8f, 0.75f), "Metal");
                return k;
            }, true);
            Ekle(K, "MKN_Makine_Buyuk", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Taban", new Vector3(-2f, 0f, -1.5f), new Vector3(2f, 1.2f, 1.5f), "Metal");
                KutuAB(t, "Ust", new Vector3(-1.25f, 1.2f, -1f), new Vector3(1.25f, 2.5f, 1f), "Pervaz");
                Silindir(t, "Silindir", new Vector3(1.5f, 1.9f, 0f), 0.8f, 1.4f, "Metal");
                return k;
            }, true);
            Ekle(K, "MKN_KontrolPaneli", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Panel", new Vector3(-0.5f, 0f, -0.2f), new Vector3(0.5f, 1.8f, 0.2f), "Pervaz");
                return k;
            }, true);
            foreach (var L in new[] { 4f, 8f })
                Ekle(K, "MKN_Konveyor_" + S(L) + "m", () =>
                {
                    var k = Kok(); var t = k.transform;
                    KutuAB(t, "Bant", new Vector3(0f, 0.75f, -0.5f), new Vector3(L, 0.9f, 0.5f), "Pervaz", false);
                    for (float x = 0.3f; x < L; x += 2f)
                        foreach (var z in new[] { -0.45f, 0.45f })
                            KutuAB(t, "Ayak", new Vector3(x - 0.04f, 0f, z - 0.04f), new Vector3(x + 0.04f, 0.75f, z + 0.04f), "Metal", false);
                    Carpisma(t, "Carpisma", new Vector3(L * 0.5f, 0.45f, 0f), new Vector3(L, 0.9f, 1f));
                    return k;
                });
            Ekle(K, "MKN_Jenerator", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Jenerator", new Vector3(-1.5f, 0f, -0.75f), new Vector3(1.5f, 2f, 0.75f), "Tirmanma");
                return k;
            }, true);
            Ekle(K, "MKN_KabloMakarasi", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Makara", new Vector3(0f, 0.7f, 0f), 1.4f, 1f, "Esya", true, new Vector3(90f, 0f, 0f));
                return k;
            }, true);

            Ekle(K, "YKR_YuklemeDoku_8x4_Y1.2", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Dok", new Vector3(0f, 0f, 0f), new Vector3(8f, 1.2f, 4f), "Duvar");
                foreach (var x in new[] { 1f, 4f, 7f })
                    KutuAB(t, "Tampon", new Vector3(x - 0.15f, 0.6f, 4f), new Vector3(x + 0.15f, 1.1f, 4.15f), "Pervaz", false);
                return k;
            }, true);
        }

        static GameObject KonteynerBos(float L, bool onAcik, bool arkaAcik)
        {
            var k = Kok(); var t = k.transform;
            float h = L * 0.5f;
            KutuAB(t, "Taban", new Vector3(-h, 0f, -1.25f), new Vector3(h, 0.1f, 1.25f), "Konteyner");
            KutuAB(t, "Tavan", new Vector3(-h, 2.5f, -1.25f), new Vector3(h, 2.6f, 1.25f), "Konteyner");
            KutuAB(t, "Yan_1", new Vector3(-h, 0.1f, -1.25f), new Vector3(h, 2.5f, -1.15f), "Konteyner");
            KutuAB(t, "Yan_2", new Vector3(-h, 0.1f, 1.15f), new Vector3(h, 2.5f, 1.25f), "Konteyner");
            if (!arkaAcik) KutuAB(t, "Arka", new Vector3(-h, 0.1f, -1.15f), new Vector3(-h + 0.1f, 2.5f, 1.15f), "Konteyner");
            if (!onAcik) KutuAB(t, "On", new Vector3(h - 0.1f, 0.1f, -1.15f), new Vector3(h, 2.5f, 1.15f), "Konteyner");
            return k;
        }

        /// Depo rafı: her göz 3 m genişlik (X), 1.2 m derinlik (Z). Pivot alt-orta.
        static GameObject Raf(int goz, float H, bool dolu)
        {
            var k = Kok(); var t = k.transform;
            const float W = 3f, D = 1.2f;
            float X = goz * W, x0 = -X * 0.5f, z0 = -D * 0.5f;
            for (int g = 0; g <= goz; g++)
                foreach (var z in new[] { z0 + 0.05f, z0 + D - 0.05f })
                {
                    float x = x0 + g * W;
                    KutuAB(t, "Dikme", new Vector3(x - 0.05f, 0f, z - 0.05f), new Vector3(x + 0.05f, H, z + 0.05f), "Tirmanma", false);
                }
            var seviyeler = H > 5f ? new[] { 0.15f, 1.5f, 3f, 4.5f } : new[] { 0.15f, 1.5f, 3f };
            foreach (var y in seviyeler)
            {
                KutuAB(t, "Raf_" + S(y), new Vector3(x0, y - 0.08f, z0), new Vector3(x0 + X, y, z0 + D), "Metal", false);
                if (!dolu || y > H - 1f) continue;
                for (int g = 0; g < goz; g++)
                    foreach (var dx in new[] { 0.6f, 1.6f, 2.4f })
                    {
                        float cx = x0 + g * W + dx;
                        float bh = (g + (int)(dx * 10)) % 3 == 0 ? 1.1f : 0.8f;
                        KutuAB(t, "Koli", new Vector3(cx - 0.4f, y, z0 + 0.15f), new Vector3(cx + 0.4f, y + bh, z0 + D - 0.15f), "Esya", false);
                    }
            }
            Carpisma(t, "Carpisma", new Vector3(0f, H * 0.5f, 0f), new Vector3(X, H, D));
            return k;
        }

        static GameObject PaletYuklu(float yuk)
        {
            var k = Kok(); var t = k.transform;
            Palet(t, Vector3.zero);
            KutuAB(t, "Yuk", new Vector3(-0.55f, 0.15f, -0.45f), new Vector3(0.55f, 0.15f + yuk, 0.45f), "Esya");
            return k;
        }

        // ================================================================== 09 ARAÇ (uzunluk X, genişlik Z, pivot alt-orta)
        static void Araclar()
        {
            const string K = "09_Arac";
            Ekle(K, "ARC_Otomobil", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-2.25f, 0.3f, -0.9f), new Vector3(2.25f, 1.0f, 0.9f), "Arac", false);
                KutuAB(t, "Kabin", new Vector3(-1.1f, 1.0f, -0.8f), new Vector3(1.0f, 1.55f, 0.8f), "Cam", false);
                Tekerler(t, new[] { -1.4f, 1.4f }, 0.8f, 0.66f);
                Carpisma(t, "Carpisma_Govde", new Vector3(0f, 0.6f, 0f), new Vector3(4.5f, 0.9f, 1.8f));
                Carpisma(t, "Carpisma_Kabin", new Vector3(-0.05f, 1.275f, 0f), new Vector3(2.1f, 0.55f, 1.6f));
                return k;
            }, true);
            Ekle(K, "ARC_Kamyonet", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-2.6f, 0.35f, -1f), new Vector3(2.6f, 2.3f, 1f), "Arac", false);
                KutuAB(t, "OnCam", new Vector3(2.0f, 1.3f, -0.95f), new Vector3(2.62f, 2.1f, 0.95f), "Cam", false);
                Tekerler(t, new[] { -1.7f, 1.7f }, 0.9f, 0.7f);
                Carpisma(t, "Carpisma", new Vector3(0f, 1.225f, 0f), new Vector3(5.2f, 2.15f, 2f));
                return k;
            }, true);
            Ekle(K, "ARC_Kamyon_Cekici", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Sasi", new Vector3(-2.6f, 0.5f, -1.25f), new Vector3(2.4f, 1.2f, 1.25f), "Pervaz", false);
                KutuAB(t, "Kabin", new Vector3(0.4f, 1.2f, -1.25f), new Vector3(2.4f, 3.2f, 1.25f), "Arac", false);
                KutuAB(t, "OnCam", new Vector3(2.38f, 2.1f, -1.15f), new Vector3(2.42f, 3.0f, 1.15f), "Cam", false);
                Tekerler(t, new[] { -1.8f, -0.6f, 1.6f }, 1.1f, 1f);
                Carpisma(t, "Carpisma_Sasi", new Vector3(-0.1f, 0.65f, 0f), new Vector3(5f, 1.1f, 2.5f));
                Carpisma(t, "Carpisma_Kabin", new Vector3(1.4f, 2.2f, 0f), new Vector3(2f, 2f, 2.5f));
                return k;
            }, true);
            Ekle(K, "ARC_Kamyon_Romork_12m", () => Romork(false), true);
            Ekle(K, "ARC_Kamyon_Romork_12m_Acik", () => Romork(true), true);
        }

        static void Tekerler(Transform t, float[] xler, float z, float cap)
        {
            foreach (var x in xler)
                foreach (var s in new[] { -1f, 1f })
                    Silindir(t, "Teker", new Vector3(x, cap * 0.5f, z * s), cap, 0.3f, "Pervaz", false, new Vector3(90f, 0f, 0f));
        }

        /// 12 m römork; altı 1.2 m boş (çömelerek geçilebilir). Açık: arka kapı açık, içi yürünebilir.
        static GameObject Romork(bool acik)
        {
            var k = Kok(); var t = k.transform;
            if (acik)
            {
                KutuAB(t, "Taban", new Vector3(-6f, 1.2f, -1.25f), new Vector3(6f, 1.35f, 1.25f), "Arac");
                KutuAB(t, "Tavan", new Vector3(-6f, 3.9f, -1.25f), new Vector3(6f, 4.0f, 1.25f), "Arac");
                KutuAB(t, "Yan_1", new Vector3(-6f, 1.35f, -1.25f), new Vector3(6f, 3.9f, -1.15f), "Arac");
                KutuAB(t, "Yan_2", new Vector3(-6f, 1.35f, 1.15f), new Vector3(6f, 3.9f, 1.25f), "Arac");
                KutuAB(t, "On", new Vector3(5.9f, 1.35f, -1.15f), new Vector3(6f, 3.9f, 1.15f), "Arac");
            }
            else
            {
                KutuAB(t, "Kasa", new Vector3(-6f, 1.2f, -1.25f), new Vector3(6f, 4.0f, 1.25f), "Arac");
            }
            Tekerler(t, new[] { -4.8f, -3.6f }, 1.0f, 1f);
            Carpisma(t, "Carpisma_Tekerler", new Vector3(-4.2f, 0.6f, 0f), new Vector3(2.4f, 1.2f, 2.5f));
            foreach (var z in new[] { -0.9f, 0.9f })
                KutuAB(t, "Ayak", new Vector3(3.4f, 0f, z - 0.08f), new Vector3(3.56f, 1.2f, z + 0.08f), "Pervaz");
            return k;
        }

        // ================================================================== 10 DIŞ MEKÂN
        static void DisMekan()
        {
            const string K = "10_Dis_Mekan";
            foreach (var a in new[] { 8f, 16f, 32f })
                Ekle(K, "ZMN_Dis_" + S(a) + "x" + S(a), () => PlakaPrefab(a, a, 0f, DOS_T, "DisZemin"));

            foreach (var L in new[] { 2f, 4f })
                Ekle(K, "KLD_Kaldirim_" + S(L) + "m", () =>
                {
                    var k = Kok();
                    KutuAB(k.transform, "Kaldirim", new Vector3(0f, 0f, -0.15f), new Vector3(L, 0.15f, 0.15f), "Pervaz");
                    return k;
                });
            Ekle(K, "KLD_KaldirimKose", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Kose", new Vector3(-0.15f, 0f, -0.15f), new Vector3(0.15f, 0.15f, 0.15f), "Pervaz");
                return k;
            });
            foreach (var (x, z) in new[] { (2f, 4f), (4f, 4f) })
                Ekle(K, "KLD_YayaYolu_" + S(x) + "x" + S(z), () => PlakaPrefab(x, z, 0.15f, 0.15f, "Duvar"));

            foreach (var L in new[] { 2f, 4f })
                foreach (var H in new[] { 2f, 3f })
                    Ekle(K, "CIT_Tel_" + S(L) + "m_Y" + S(H), () => TelCit(L, H));
            Ekle(K, "CIT_Kapi_Cift_4m_Y3", () =>
            {
                var k = Kok(); var t = k.transform;
                foreach (var x0 in new[] { 0f, 2f })
                {
                    KutuAB(t, "Kanat_Cerceve", new Vector3(x0 + 0.02f, 0.05f, -0.03f), new Vector3(x0 + 1.98f, 0.1f, 0.03f), "Metal", false);
                    KutuAB(t, "Kanat_Ust", new Vector3(x0 + 0.02f, 2.9f, -0.03f), new Vector3(x0 + 1.98f, 2.95f, 0.03f), "Metal", false);
                    KutuAB(t, "Kanat_Tel", new Vector3(x0 + 0.02f, 0.1f, -0.01f), new Vector3(x0 + 1.98f, 2.9f, 0.01f), "Tel", false);
                }
                Carpisma(t, "Carpisma", new Vector3(2f, 1.5f, 0f), new Vector3(4f, 3f, 0.1f));
                return k;
            });
            Ekle(K, "CIT_Direk_Y3", () =>
            {
                var k = Kok();
                Kutu(k.transform, "Direk", new Vector3(0f, 1.5f, 0f), new Vector3(0.08f, 3f, 0.08f), "Metal");
                return k;
            });

            foreach (var L in new[] { 2f, 4f })
                foreach (var H in new[] { 2f, 3f })
                    Ekle(K, "DVR_Cevre_" + S(L) + "m_Y" + S(H), () => DuvarPrefab(L, H, 0.3f, "DisCephe"), H <= 2f);

            Ekle(K, "SOK_Baba", () =>
            {
                var k = Kok();
                Silindir(k.transform, "Baba", new Vector3(0f, 0.45f, 0f), 0.25f, 0.9f, "Tirmanma", true, default, 12);
                return k;
            });
            Ekle(K, "SOK_Lamba", () =>
            {
                var k = Kok(); var t = k.transform;
                Silindir(t, "Direk", new Vector3(0f, 3f, 0f), 0.15f, 6f, "Pervaz", true, default, 10);
                KutuAB(t, "Kol", new Vector3(0f, 5.8f, -0.05f), new Vector3(1.5f, 5.9f, 0.05f), "Pervaz", false);
                KutuAB(t, "Bas", new Vector3(1.2f, 5.65f, -0.15f), new Vector3(1.6f, 5.8f, 0.15f), "Tirmanma", false);
                return k;
            });
            Ekle(K, "SOK_CopKonteyneri", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-1f, 0.1f, -0.7f), new Vector3(1f, 1.2f, 0.7f), "Bitki");
                KutuAB(t, "Kapak", new Vector3(-1.02f, 1.2f, -0.72f), new Vector3(1.02f, 1.3f, 0.72f), "Pervaz");
                return k;
            }, true);
            Ekle(K, "SOK_Trafo", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Trafo", new Vector3(-0.6f, 0f, -0.3f), new Vector3(0.6f, 1.6f, 0.3f), "Metal");
                return k;
            }, true);
            Ekle(K, "SOK_Bariyer_Kollu", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-0.15f, 0f, -0.15f), new Vector3(0.15f, 1f, 0.15f), "Tirmanma");
                KutuAB(t, "Kol", new Vector3(0.15f, 0.9f, -0.04f), new Vector3(4.15f, 1f, 0.04f), "Tehlike");
                return k;
            });
            Ekle(K, "SOK_Bank", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Oturak", new Vector3(-0.9f, 0.42f, -0.25f), new Vector3(0.9f, 0.47f, 0.25f), "Esya", false);
                KutuAB(t, "Sirt", new Vector3(-0.9f, 0.5f, 0.2f), new Vector3(0.9f, 0.9f, 0.25f), "Esya", false);
                foreach (var x in new[] { -0.8f, 0.8f })
                    KutuAB(t, "Ayak", new Vector3(x - 0.04f, 0f, -0.22f), new Vector3(x + 0.04f, 0.42f, 0.22f), "Pervaz", false);
                Carpisma(t, "Carpisma", new Vector3(0f, 0.235f, 0f), new Vector3(1.8f, 0.47f, 0.5f));
                return k;
            });
            Ekle(K, "SOK_Duba", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Taban", new Vector3(-0.2f, 0f, -0.2f), new Vector3(0.2f, 0.04f, 0.2f), "Pervaz", false);
                Koni(t, "Koni", new Vector3(0f, 0.39f, 0f), 0.3f, 0.7f, "SiperAlcak");
                return k;
            });

            Ekle(K, "AGC_Agac_Basit", () => Agac(3f, 3f), false);
            Ekle(K, "AGC_Agac_Uzun", () => Agac(5f, 2.5f), false);
            Ekle(K, "AGC_Cali_1.5m", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Cali", new Vector3(-0.75f, 0f, -0.75f), new Vector3(0.75f, 1f, 0.75f), "Bitki");
                return k;
            });
            Ekle(K, "AGC_Cali_3m", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Cali", new Vector3(-1.5f, 0f, -0.75f), new Vector3(1.5f, 1.2f, 0.75f), "Bitki");
                return k;
            });

            Ekle(K, "KLB_GuvenlikKulubesi_2.5x2.5", () => Kulube(2.5f, 2.5f, 2.7f, 0.15f, 1.5f, 2.5f, true, "Duvar"));
            Ekle(K, "KLB_Baraka_6x4", () => Kulube(6f, 4f, 2.9f, 0.15f, 1.5f, 2.5f, true, "Esya"));
        }

        static GameObject TelCit(float L, float H)
        {
            var k = Kok(); var t = k.transform;
            int n = Mathf.Max(1, Mathf.RoundToInt(L / 2f));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Clamp(L * i / n, 0.03f, L - 0.03f);
                KutuAB(t, "Direk_" + i, new Vector3(x - 0.03f, 0f, -0.03f), new Vector3(x + 0.03f, H, 0.03f), "Metal", false);
            }
            KutuAB(t, "UstBoru", new Vector3(0f, H - 0.05f, -0.025f), new Vector3(L, H, 0.025f), "Metal", false);
            KutuAB(t, "Tel", new Vector3(0f, 0.05f, -0.01f), new Vector3(L, H - 0.05f, 0.01f), "Tel", false);
            Carpisma(t, "Carpisma", new Vector3(L * 0.5f, H * 0.5f, 0f), new Vector3(L, H, 0.1f));
            return k;
        }

        static GameObject Agac(float govdeY, float tac)
        {
            var k = Kok(); var t = k.transform;
            Silindir(t, "Govde", new Vector3(0f, govdeY * 0.5f, 0f), 0.35f, govdeY, "Esya", true, default, 10);
            KutuAB(t, "Tac", new Vector3(-tac * 0.5f, govdeY - 0.5f, -tac * 0.5f), new Vector3(tac * 0.5f, govdeY - 0.5f + tac, tac * 0.5f), "Bitki", false);
            return k;
        }

        // ================================================================== 11 OFİS
        static void Ofis()
        {
            const string K = "11_Ofis";
            Ekle(K, "MSA_Masa_Ofis_1.6", () => Masa(1.6f, 0.8f));
            Ekle(K, "MSA_Masa_Toplanti_3x1.2", () => Masa(3f, 1.2f));
            Ekle(K, "MSA_Masa_L_1.6x1.6", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Ust_1", new Vector3(-0.8f, 0.72f, -0.8f), new Vector3(0.8f, 0.77f, -0.1f), "Esya", false);
                KutuAB(t, "Ust_2", new Vector3(0.1f, 0.72f, -0.1f), new Vector3(0.8f, 0.77f, 0.8f), "Esya", false);
                KutuAB(t, "Ayak_1", new Vector3(-0.8f, 0f, -0.78f), new Vector3(-0.76f, 0.72f, -0.12f), "Pervaz", false);
                KutuAB(t, "Ayak_2", new Vector3(0.12f, 0f, 0.76f), new Vector3(0.78f, 0.72f, 0.8f), "Pervaz", false);
                Carpisma(t, "Carpisma_1", new Vector3(0f, 0.385f, -0.45f), new Vector3(1.6f, 0.77f, 0.7f));
                Carpisma(t, "Carpisma_2", new Vector3(0.45f, 0.385f, 0.35f), new Vector3(0.7f, 0.77f, 0.9f));
                return k;
            });
            Ekle(K, "SND_Sandalye", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Oturak", new Vector3(-0.25f, 0.42f, -0.25f), new Vector3(0.25f, 0.47f, 0.25f), "Esya", false);
                KutuAB(t, "Sirt", new Vector3(-0.25f, 0.47f, 0.2f), new Vector3(0.25f, 0.92f, 0.25f), "Esya", false);
                foreach (var x in new[] { -0.22f, 0.22f })
                    foreach (var z in new[] { -0.22f, 0.22f })
                        KutuAB(t, "Ayak", new Vector3(x - 0.02f, 0f, z - 0.02f), new Vector3(x + 0.02f, 0.42f, z + 0.02f), "Pervaz", false);
                Carpisma(t, "Carpisma", new Vector3(0f, 0.235f, 0f), new Vector3(0.5f, 0.47f, 0.5f));
                return k;
            });
            Ekle(K, "KLT_Kanepe_2m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Oturak", new Vector3(-1f, 0f, -0.42f), new Vector3(1f, 0.45f, 0.42f), "Arac");
                KutuAB(t, "Sirt", new Vector3(-1f, 0.45f, 0.22f), new Vector3(1f, 0.85f, 0.42f), "Arac");
                KutuAB(t, "Kol_1", new Vector3(-1f, 0.45f, -0.42f), new Vector3(-0.82f, 0.65f, 0.22f), "Arac", false);
                KutuAB(t, "Kol_2", new Vector3(0.82f, 0.45f, -0.42f), new Vector3(1f, 0.65f, 0.22f), "Arac", false);
                return k;
            });

            Ekle(K, "TZG_Tezgah_2m_Y1", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Tezgah", new Vector3(-1f, 0f, -0.3f), new Vector3(1f, 1f, 0.3f), "Esya");
                return k;
            }, true);
            Ekle(K, "TZG_Resepsiyon_L", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Uzun", new Vector3(-1.5f, 0f, -0.3f), new Vector3(1.5f, 1.1f, 0.3f), "Esya");
                KutuAB(t, "Kisa", new Vector3(1f, 0f, 0.3f), new Vector3(1.5f, 1.1f, 2f), "Esya");
                return k;
            }, true);
            Ekle(K, "TZG_Bar_3m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Govde", new Vector3(-1.5f, 0f, -0.3f), new Vector3(1.5f, 1.05f, 0.3f), "Esya");
                KutuAB(t, "Ust", new Vector3(-1.55f, 1.05f, -0.4f), new Vector3(1.55f, 1.1f, 0.35f), "Pervaz");
                return k;
            }, true);
            Ekle(K, "MTF_MutfakTezgahi_3m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Alt", new Vector3(-1.5f, 0f, -0.3f), new Vector3(1.5f, 0.9f, 0.3f), "Duvar");
                KutuAB(t, "Ust", new Vector3(-1.5f, 1.5f, -0.05f), new Vector3(1.5f, 2.2f, 0.3f), "Duvar", false);
                return k;
            });
            Ekle(K, "BZD_Buzdolabi", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Buzdolabi", new Vector3(-0.35f, 0f, -0.35f), new Vector3(0.35f, 1.8f, 0.35f), "Duvar");
                return k;
            }, true);

            Ekle(K, "DLP_DosyaDolabi", () => DikKutu(0.5f, 1.3f, 0.6f, "Metal"), true);
            Ekle(K, "DLP_SoyunmaDolaplari_2m", () =>
            {
                var k = Kok(); var t = k.transform;
                KutuAB(t, "Dolaplar", new Vector3(-1f, 0f, -0.25f), new Vector3(1f, 2f, 0.25f), "Metal");
                for (int i = 1; i < 5; i++)
                    KutuAB(t, "Ayrac", new Vector3(-1f + i * 0.4f - 0.01f, 0.05f, -0.26f), new Vector3(-1f + i * 0.4f + 0.01f, 1.95f, -0.25f), "Pervaz", false);
                return k;
            }, true);
            Ekle(K, "DLP_Kitaplik_1m", () => DikKutu(1f, 2.2f, 0.4f, "Esya"), true);
            Ekle(K, "DLP_SunucuKabini", () => DikKutu(0.6f, 2f, 1f, "Arac"), true);
            Ekle(K, "DLP_SunucuSirasi_3m", () =>
            {
                var k = Kok(); var t = k.transform;
                for (int i = 0; i < 5; i++)
                    KutuAB(t, "Kabin_" + (i + 1), new Vector3(-1.5f + i * 0.6f, 0f, -0.5f), new Vector3(-1.5f + (i + 1) * 0.6f - 0.01f, 2f, 0.5f), "Arac");
                return k;
            }, true);

            foreach (var L in new[] { 1f, 2f })
                foreach (var H in new[] { 1.2f, 1.6f })
                    Ekle(K, "BLM_Bolme_" + S(L) + "m_Y" + S(H), () => DuvarPrefab(L, H, 0.06f, "Pervaz"), true);
            Ekle(K, "BLM_Kabin_2x2", () =>
            {
                var k = Kok(); var t = k.transform;
                Duvar(t, 2f, 1.6f, 0.06f, "Pervaz", null, new Vector3(0f, 0f, 2f), 0f, true, "Bolme_Arka");
                Duvar(t, 2f, 1.6f, 0.06f, "Pervaz", null, new Vector3(0f, 0f, 0f), -90f, true, "Bolme_Yan");
                KutuAB(t, "Masa", new Vector3(0.05f, 0.72f, 1.25f), new Vector3(1.95f, 0.77f, 1.95f), "Esya");
                return k;
            }, true);
            Ekle(K, "FTK_Fotokopi", () => DikKutu(1f, 1f, 0.7f, "Duvar"), true);
            Ekle(K, "BTK_Saksi", () =>
            {
                var k = Kok(); var t = k.transform;
                Silindir(t, "Saksi", new Vector3(0f, 0.25f, 0f), 0.5f, 0.5f, "Esya", true, default, 12);
                KutuAB(t, "Bitki", new Vector3(-0.35f, 0.5f, -0.35f), new Vector3(0.35f, 1.4f, 0.35f), "Bitki", false);
                return k;
            });
            Ekle(K, "EKR_Televizyon_Duvar", () =>
            {
                var k = Kok();
                KutuAB(k.transform, "Ekran", new Vector3(-0.9f, 1.2f, 0f), new Vector3(0.9f, 2.2f, 0.06f), "Pervaz", false);
                return k;
            });
        }

        static GameObject Masa(float W, float D)
        {
            var k = Kok(); var t = k.transform;
            KutuAB(t, "Ust", new Vector3(-W * 0.5f, 0.72f, -D * 0.5f), new Vector3(W * 0.5f, 0.77f, D * 0.5f), "Esya", false);
            KutuAB(t, "Yan_1", new Vector3(-W * 0.5f, 0f, -D * 0.5f + 0.02f), new Vector3(-W * 0.5f + 0.04f, 0.72f, D * 0.5f - 0.02f), "Pervaz", false);
            KutuAB(t, "Yan_2", new Vector3(W * 0.5f - 0.04f, 0f, -D * 0.5f + 0.02f), new Vector3(W * 0.5f, 0.72f, D * 0.5f - 0.02f), "Pervaz", false);
            Carpisma(t, "Carpisma", new Vector3(0f, 0.385f, 0f), new Vector3(W, 0.77f, D));
            return k;
        }

        static GameObject DikKutu(float W, float H, float D, string mat)
        {
            var k = Kok();
            KutuAB(k.transform, "Govde", new Vector3(-W * 0.5f, 0f, -D * 0.5f), new Vector3(W * 0.5f, H, D * 0.5f), mat);
            return k;
        }

        // ================================================================== 12 HAZIR ODA / KORİDOR (iç içe prefab)
        // Duvarlar ızgara çizgisi üzerinde ortalı. Köşe boşlukları köşe kolonlarıyla kapanır.
        static void HazirOdalar()
        {
            const string K = "12_Hazir_Oda_Koridor";
            const string D4 = "DVR_Ic_Duz_4m", KT = "DVR_Ic_KapiTek_4m", KC = "DVR_Ic_KapiCift_4m",
                PA = "DVR_Ic_PencereAlcak_4m", D3 = "DVR_Ic_Duz_3m", KK = "DVR_KoseKolonu_0.25_Y3.5";
            const float B = -90f; // +X duvarını +Z yönüne çevirir

            Ekle(K, "ODA_4x4_TekKapi", () =>
            {
                var k = Kok(); var t = k.transform;
                Koy(t, "ZMN_4x4", Vector3.zero);
                Sira(t, new Vector3(0, 0, 0), 0f, (KT, 4f));
                Sira(t, new Vector3(0, 0, 4), 0f, (D4, 4f));
                Sira(t, new Vector3(0, 0, 0), B, (D4, 4f));
                Sira(t, new Vector3(4, 0, 0), B, (D4, 4f));
                Koseler(t, 4f, 4f, KK);
                return k;
            });
            Ekle(K, "ODA_8x8_TekKapi", () => Oda8(new[] { KT, D4 }, new[] { D4, D4 }, new[] { D4, D4 }, new[] { D4, D4 }));
            Ekle(K, "ODA_8x8_IkiKapi", () => Oda8(new[] { KT, D4 }, new[] { D4, D4 }, new[] { D4, D4 }, new[] { D4, KT }));
            Ekle(K, "ODA_8x8_UcKapi_Pencereli", () => Oda8(new[] { KT, D4 }, new[] { PA, PA }, new[] { D4, KT }, new[] { KC, D4 }));
            Ekle(K, "ODA_12x12_DortKapi", () =>
            {
                var k = Kok(); var t = k.transform;
                for (int x = 0; x < 3; x++)
                    for (int z = 0; z < 3; z++)
                        Koy(t, "ZMN_4x4", new Vector3(x * 4, 0, z * 4));
                Sira(t, new Vector3(0, 0, 0), 0f, (D4, 4f), (KT, 4f), (D4, 4f));
                Sira(t, new Vector3(0, 0, 12), 0f, (D4, 4f), (KT, 4f), (D4, 4f));
                Sira(t, new Vector3(0, 0, 0), B, (D4, 4f), (KT, 4f), (D4, 4f));
                Sira(t, new Vector3(12, 0, 0), B, (D4, 4f), (KT, 4f), (D4, 4f));
                Koseler(t, 12f, 12f, KK);
                return k;
            });
            Ekle(K, "ODA_8x12_Ofis", () =>
            {
                var k = Kok(); var t = k.transform;
                for (int x = 0; x < 2; x++)
                    for (int z = 0; z < 3; z++)
                        Koy(t, "ZMN_4x4", new Vector3(x * 4, 0, z * 4));
                Sira(t, new Vector3(0, 0, 0), 0f, (KT, 4f), (D4, 4f));
                Sira(t, new Vector3(0, 0, 12), 0f, (PA, 4f), (PA, 4f));
                Sira(t, new Vector3(0, 0, 0), B, (D4, 4f), (PA, 4f), (D4, 4f));
                Sira(t, new Vector3(8, 0, 0), B, (D4, 4f), (KT, 4f), (D4, 4f));
                Koseler(t, 8f, 12f, KK);
                Koy(t, "MSA_Masa_Ofis_1.6", new Vector3(2f, 0f, 6f));
                Koy(t, "MSA_Masa_Ofis_1.6", new Vector3(6f, 0f, 6f));
                Koy(t, "MSA_Masa_Ofis_1.6", new Vector3(2f, 0f, 9f));
                Koy(t, "MSA_Masa_Ofis_1.6", new Vector3(6f, 0f, 9f));
                Koy(t, "DLP_DosyaDolabi", new Vector3(0.6f, 0f, 11.5f));
                Koy(t, "DLP_DosyaDolabi", new Vector3(1.2f, 0f, 11.5f));
                return k;
            });

            // Koridorlar: 3 m (ızgara) genişlik, X boyunca.
            Ekle(K, "KRD_Duz_4m", () => Koridor("ZMN_4x3", (D4, 4f), (D4, 4f)));
            Ekle(K, "KRD_Duz_8m", () => Koridor("ZMN_8x3", ("DVR_Ic_Duz_8m", 8f), ("DVR_Ic_Duz_8m", 8f)));
            Ekle(K, "KRD_Kapili_4m", () => Koridor("ZMN_4x3", (KT, 4f), (D4, 4f)));
            Ekle(K, "KRD_IkiKapili_4m", () => Koridor("ZMN_4x3", (KT, 4f), (KT, 4f)));
            Ekle(K, "KRD_Pencereli_4m", () => Koridor("ZMN_4x3", (PA, 4f), (D4, 4f)));
            Ekle(K, "KRD_Kose_3x3", () =>
            {
                var k = Kok(); var t = k.transform;
                Koy(t, "ZMN_3x3", Vector3.zero);
                Koy(t, D3, new Vector3(0, 0, 3));
                Koy(t, D3, new Vector3(3, 0, 0), B);
                Koy(t, KK, new Vector3(3, 0, 3));
                return k;
            });
            Ekle(K, "KRD_T_3x3", () =>
            {
                var k = Kok(); var t = k.transform;
                Koy(t, "ZMN_3x3", Vector3.zero);
                Koy(t, D3, new Vector3(0, 0, 3));
                Koy(t, KK, new Vector3(0, 0, 0));
                Koy(t, KK, new Vector3(3, 0, 0));
                return k;
            });
            Ekle(K, "KRD_Arti_3x3", () =>
            {
                var k = Kok(); var t = k.transform;
                Koy(t, "ZMN_3x3", Vector3.zero);
                Koseler(t, 3f, 3f, KK);
                return k;
            });
            Ekle(K, "KRD_Bitis_3x3", () =>
            {
                var k = Kok(); var t = k.transform;
                Koy(t, "ZMN_3x3", Vector3.zero);
                Koy(t, D3, new Vector3(0, 0, 0));
                Koy(t, D3, new Vector3(0, 0, 3));
                Koy(t, D3, new Vector3(3, 0, 0), B);
                Koy(t, KK, new Vector3(3, 0, 0));
                Koy(t, KK, new Vector3(3, 0, 3));
                return k;
            });

            // Depo salonu: 16×24, 8 m dış duvarlar, hangar kapısı, asma kat + merdiven, raflar.
            Ekle(K, "DEPO_16x24_Y8", () =>
            {
                var k = Kok(); var t = k.transform;
                for (int x = 0; x < 2; x++)
                    for (int z = 0; z < 3; z++)
                        Koy(t, "ZMN_8x8", new Vector3(x * 8, 0, z * 8));
                Sira(t, new Vector3(0, 0, 0), 0f, ("DVR_Dis_HangarKapisi_8m_Y8", 8f), ("DVR_Dis_Duz_8m_Y8", 8f));
                Sira(t, new Vector3(0, 0, 24), 0f, ("DVR_Dis_Duz_8m_Y8", 8f), ("DVR_Dis_KapiTek_4m_Y8", 4f), ("DVR_Dis_Duz_4m_Y8", 4f));
                Sira(t, new Vector3(0, 0, 0), B, ("DVR_Dis_Duz_8m_Y8", 8f), ("DVR_Dis_KapiVePencere2Kat_4m_Y8", 4f),
                    ("DVR_Dis_Duz_4m_Y8", 4f), ("DVR_Dis_Duz_8m_Y8", 8f));
                Sira(t, new Vector3(16, 0, 0), B, ("DVR_Dis_Duz_8m_Y8", 8f), ("DVR_Dis_Pencere2Kat_4m_Y8", 4f),
                    ("DVR_Dis_Pencere2Kat_4m_Y8", 4f), ("DVR_Dis_Duz_8m_Y8", 8f));
                Koseler(t, 16f, 24f, "DVR_KoseKolonu_0.5_Y8");
                // Asma kat batı duvarı boyunca (x 0.25–4.25, z 15.75–23.75); merdiven doğudan, -X yönünde çıkar.
                Koy(t, "PLT_AsmaKat_4x8_Y4", new Vector3(0.25f, 0f, 15.75f));
                Koy(t, "MRD_Duz_G2_Y4", new Vector3(9.85f, 0f, 19f), -90f);
                foreach (var z in new[] { 6f, 11f })
                    Koy(t, "RAF_Depo_Sira_9m_Y4", new Vector3(10.5f, 0f, z));
                Koy(t, "KSA_Yigin_Piramit", new Vector3(4f, 0f, 6f));
                Koy(t, "PLT_Palet_Yuklu", new Vector3(3f, 0f, 10f));
                Koy(t, "PLT_Palet_Yuklu_Yuksek", new Vector3(4.6f, 0f, 10f));
                Koy(t, "KNT_Konteyner_6m_Acik", new Vector3(12f, 0f, 16.5f));
                return k;
            });
        }

        static void Koseler(Transform t, float X, float Z, string kolon)
        {
            Koy(t, kolon, new Vector3(0, 0, 0));
            Koy(t, kolon, new Vector3(X, 0, 0));
            Koy(t, kolon, new Vector3(0, 0, Z));
            Koy(t, kolon, new Vector3(X, 0, Z));
        }

        /// 8×8 oda: dört kenarın her biri iki 4 m'lik parça (güney, kuzey, batı, doğu).
        static GameObject Oda8(string[] guney, string[] kuzey, string[] bati, string[] dogu)
        {
            var k = Kok(); var t = k.transform;
            Koy(t, "ZMN_8x8", Vector3.zero);
            Sira(t, new Vector3(0, 0, 0), 0f, (guney[0], 4f), (guney[1], 4f));
            Sira(t, new Vector3(0, 0, 8), 0f, (kuzey[0], 4f), (kuzey[1], 4f));
            Sira(t, new Vector3(0, 0, 0), -90f, (bati[0], 4f), (bati[1], 4f));
            Sira(t, new Vector3(8, 0, 0), -90f, (dogu[0], 4f), (dogu[1], 4f));
            Koseler(t, 8f, 8f, "DVR_KoseKolonu_0.25_Y3.5");
            return k;
        }

        static GameObject Koridor(string zemin, (string ad, float L) guney, (string ad, float L) kuzey)
        {
            var k = Kok(); var t = k.transform;
            Koy(t, zemin, Vector3.zero);
            Koy(t, guney.ad, new Vector3(0, 0, 0));
            Koy(t, kuzey.ad, new Vector3(0, 0, 3));
            return k;
        }

        // ================================================================== 13 OYNANIŞ HACİMLERİ (EditorOnly, yer tutucu)
        static void OynanisHacimleri()
        {
            const string K = "13_Oynanis_Hacimleri";
            foreach (var (x, y, z) in new[] { (2f, 3f, 2f), (4f, 3f, 4f), (8f, 4f, 8f) })
                Ekle(K, "HCM_Tetik_" + S(x) + "x" + S(z) + "x" + S(y), () => Hacim(x, y, z, "HacimTetik"), false, true);
            Ekle(K, "HCM_Olum_8x8x2", () => Hacim(8f, 2f, 8f, "HacimOlum"), false, true);
            Ekle(K, "HCM_KontrolNoktasi_4x4x3", () => Hacim(4f, 3f, 4f, "HacimKontrol"), false, true);
            Ekle(K, "HCM_SesBolgesi_8x8x4", () => Hacim(8f, 4f, 8f, "HacimSes"), false, true);
            Ekle(K, "ISR_Isik_Nokta", () =>
            {
                var k = Kok();
                Kutu(k.transform, "Isik", new Vector3(0f, 0.15f, 0f), new Vector3(0.3f, 0.3f, 0.3f), "Tirmanma", false);
                return k;
            }, false, true);
            Ekle(K, "ISR_Isik_Spot", () =>
            {
                var k = Kok(); var t = k.transform;
                Kutu(t, "Isik", Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), "Tirmanma", false);
                Kutu(t, "Yon", new Vector3(0f, -0.4f, 0f), new Vector3(0.06f, 0.5f, 0.06f), "Tirmanma", false);
                return k;
            }, false, true);
            Ekle(K, "ISR_SesKaynagi", () =>
            {
                var k = Kok();
                Kutu(k.transform, "Ses", new Vector3(0f, 0.15f, 0f), new Vector3(0.3f, 0.3f, 0.3f), "HacimSes", false);
                return k;
            }, false, true);
        }

        static GameObject Hacim(float x, float y, float z, string mat)
        {
            var k = Kok(); var t = k.transform;
            KutuAB(t, "Gorsel", new Vector3(-x * 0.5f, 0f, -z * 0.5f), new Vector3(x * 0.5f, y, z * 0.5f), mat, false);
            Carpisma(t, "Tetik", new Vector3(0f, y * 0.5f, 0f), new Vector3(x, y, z), 0f, true);
            return k;
        }
    }
}
