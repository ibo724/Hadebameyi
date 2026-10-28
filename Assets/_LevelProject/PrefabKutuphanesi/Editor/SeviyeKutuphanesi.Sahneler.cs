// Seviye Tasarımı — katalog ve metrik salonu sahneleri. İkisi de PrefabKutuphanesi/Sahneler altına yeni sahne olarak kaydedilir.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace SeviyeTasarim.EditorAraclari
{
    public static partial class SeviyeKutuphanesi
    {
        static void KatalogKur()
        {
            Klasor(SahneKlasor);
            var sahne = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var kok = new GameObject("KATALOG").transform;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            float z = 0f, enGenis = 0f;
            foreach (var kat in Kategoriler)
            {
                string klasor = PrefabKlasor + "/" + kat;
                if (!AssetDatabase.IsValidFolder(klasor)) continue;
                var yollar = AssetDatabase.FindAssets("t:Prefab", new[] { klasor })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == klasor)
                    .OrderBy(p => p, StringComparer.Ordinal)
                    .ToList();
                if (yollar.Count == 0) continue;

                var satir = new GameObject(kat).transform;
                satir.SetParent(kok, false);
                Yazi(satir, kat, new Vector3(-3f, 0.03f, z + 1f), font, 0.06f, TextAnchor.MiddleRight);

                float x = 0f, derin = 0f;
                int sira = 0;
                foreach (var p in yollar)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (asset == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, satir);
                    go.transform.position = Vector3.zero;
                    Bounds b = Sinir(go);
                    go.transform.position += new Vector3(x - b.min.x, 0f, z - b.min.z);

                    string ad = Path.GetFileNameWithoutExtension(p);
                    float yaziGen = ad.Length * 0.09f;
                    Yazi(satir, ad, new Vector3(x + b.size.x * 0.5f, 0.03f, z - 0.5f - (sira % 2) * 0.45f), font, 0.025f,
                        TextAnchor.MiddleCenter);
                    x += Mathf.Max(b.size.x, yaziGen * 0.6f) + 1.5f;
                    derin = Mathf.Max(derin, b.size.z);
                    sira++;
                }
                enGenis = Mathf.Max(enGenis, x);
                z += derin + 5f;
            }

            // Zemin (sadece katalog için)
            var zemin = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(enGenis + 16f, 0.1f, z + 10f));
            Yerlestir(zemin, kok, "Katalog_Zemini", new Vector3(enGenis * 0.5f, -0.08f, z * 0.5f - 3f), Quaternion.identity, M("DisZemin"));

            var kam = Camera.main;
            if (kam != null)
            {
                kam.transform.position = new Vector3(-6f, 12f, -12f);
                kam.transform.rotation = Quaternion.Euler(40f, 35f, 0f);
                kam.farClipPlane = 2000f;
            }

            EditorSceneManager.SaveScene(sahne, SahneKlasor + "/LVL_Katalog.unity");
        }

        static void MetrikSalonuKur()
        {
            Klasor(SahneKlasor);
            if (_mat.Count == 0) Malzemeler();
            if (_yol.Count == 0) YollariYukle();

            var sahne = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var kok = new GameObject("METRIK_SALONU").transform;

            var zemin = ShapeGenerator.GenerateCube(PivotLocation.Center, new Vector3(64f, 0.5f, 64f));
            Yerlestir(zemin, kok, "Zemin_64x64", new Vector3(0f, -0.25f, 0f), Quaternion.identity, M("Zemin"));
            KutuCarpisma(zemin);

            DeneKoy(kok, "GLS_Metrik_Yukseklik", new Vector3(-20f, 0f, 20f));
            DeneKoy(kok, "GLS_Metrik_KapiGenisligi", new Vector3(-20f, 0f, 10f));
            DeneKoy(kok, "GLS_Metrik_KapiYuksekligi", new Vector3(-20f, 0f, 4f));
            DeneKoy(kok, "GLS_Metrik_Koridor_2-3-4m", new Vector3(10f, 0f, 4f));
            DeneKoy(kok, "GLS_Metrik_Comelme", new Vector3(-20f, 0f, -6f));
            DeneKoy(kok, "GLS_Metrik_Egim", new Vector3(-6f, 0f, -6f));
            DeneKoy(kok, "GLS_Metrik_Bosluk", new Vector3(14f, 0f, -14f));
            DeneKoy(kok, "GLS_GozSeviyesi_Duzlemleri", new Vector3(-20f, 0f, -20f));
            DeneKoy(kok, "GLS_Manken_Oyuncu_1.7m", new Vector3(0f, 0f, -2f));
            DeneKoy(kok, "GLS_Manken_Dusman_1.8m", new Vector3(1.5f, 0f, -2f));
            DeneKoy(kok, "GLS_Isaret_OyuncuBaslangic", new Vector3(0f, 0f, -24f));
            DeneKoy(kok, "ODA_8x8_IkiKapi", new Vector3(-6f, 0f, -26f));

            var kam = Camera.main;
            if (kam != null)
            {
                kam.transform.position = new Vector3(0f, 25f, -40f);
                kam.transform.rotation = Quaternion.Euler(35f, 0f, 0f);
            }

            EditorSceneManager.SaveScene(sahne, SahneKlasor + "/LVL_MetrikSalonu.unity");
            EditorUtility.DisplayDialog("Metrik salonu",
                "LVL_MetrikSalonu.unity oluşturuldu.\nOyuncuyu test etmek için Player'ı bu sahneye kopyala (ortak sahneyi kaydetmeden).",
                "Tamam");
        }

        static void YollariYukle()
        {
            foreach (var kat in Kategoriler)
            {
                string klasor = PrefabKlasor + "/" + kat;
                if (!AssetDatabase.IsValidFolder(klasor)) continue;
                foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { klasor }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    _yol[Path.GetFileNameWithoutExtension(p)] = p;
                }
            }
        }

        static void DeneKoy(Transform e, string ad, Vector3 konum)
        {
            try { Koy(e, ad, konum); }
            catch (Exception ex) { Debug.LogWarning("[Seviye] " + ad + " yerleştirilemedi (önce kütüphaneyi oluştur): " + ex.Message); }
        }

        static Bounds Sinir(GameObject go)
        {
            bool var_ = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r.bounds.size == Vector3.zero) continue;
                if (!var_) { b = r.bounds; var_ = true; } else b.Encapsulate(r.bounds);
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                if (!var_) { b = c.bounds; var_ = true; } else b.Encapsulate(c.bounds);
            }
            if (!var_) b = new Bounds(go.transform.position, Vector3.one);
            return b;
        }

        static void Yazi(Transform e, string metin, Vector3 konum, Font font, float boyut, TextAnchor capa)
        {
            var g = new GameObject("Etiket_" + metin);
            g.tag = "EditorOnly";
            g.transform.SetParent(e, false);
            g.transform.position = konum;
            g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = g.AddComponent<TextMesh>();
            tm.text = metin;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = boyut;
            tm.anchor = capa;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            if (font != null) g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }
}
