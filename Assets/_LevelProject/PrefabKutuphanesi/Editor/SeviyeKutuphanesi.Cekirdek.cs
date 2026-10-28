// Seviye Tasarımı — ProBuilder blockout kütüphanesi üreticisi (çekirdek).
// Menü: Tools/Level Design/Prefab Kütüphanesi. Sadece Assets/_LevelProject/PrefabKutuphanesi altına yazar; başka hiçbir dosyaya dokunmaz.
// Tüm parçalar ProBuilderMesh'tir: sahnede ProBuilder ile vertex/edge/face düzeyinde düzenlenebilir.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SeviyeTasarim.EditorAraclari
{
    public static partial class SeviyeKutuphanesi
    {
        // ------------------------------------------------------------------ yollar
        const string Kok_ = "Assets/_LevelProject/PrefabKutuphanesi";
        const string MatKlasor = Kok_ + "/Materyaller";
        const string PrefabKlasor = Kok_ + "/Prefablar";
        const string SahneKlasor = Kok_ + "/Sahneler";

        // ------------------------------------------------------------------ ölçü standardı (metre)
        const float RIHT = 0.25f;        // merdiven rıhtı
        const float BASAMAK = 0.35f;     // merdiven basamak derinliği
        const float IC_Y = 3.5f;         // iç duvar / oda yüksekliği
        const float KAT_Y = 4f;          // kat yüksekliği
        const float IC_T = 0.25f;        // iç duvar kalınlığı
        const float DIS_T = 0.5f;        // dış duvar kalınlığı
        const float DOS_T = 0.25f;       // döşeme kalınlığı
        const float KANAL_DIS = 1.5f;    // havalandırma kanalı dış ölçü (iç 1.25)
        const float KANAL_DUVAR = 0.125f;
        static readonly int SIPER_KATMANI = -1;   // -1 = katmana dokunma (Default). Bu projede siperlere özel katman yok.

        // ------------------------------------------------------------------ kayıt sistemi
        struct Kayit
        {
            public string Kategori, Ad;
            public Func<GameObject> Yap;
            public bool Siper, SadeceEditor;
        }

        static readonly List<Kayit> _kayitlar = new List<Kayit>();
        static readonly Dictionary<string, Material> _mat = new Dictionary<string, Material>();
        static readonly Dictionary<string, string> _yol = new Dictionary<string, string>();
        static bool _uzerineYaz;
        static int _olusan, _atlanan, _hata;

        static readonly string[] Kategoriler =
        {
            "00_Gelistirici", "01_Zemin", "02_Duvar", "03_Tavan_Cati", "04_Merdiven_Rampa",
            "05_Platform_Korkuluk", "06_Kapi_Pencere_Kanal", "07_Siper", "08_Endustriyel", "09_Arac",
            "10_Dis_Mekan", "11_Ofis", "12_Hazir_Oda_Koridor", "13_Oynanis_Hacimleri"
        };

        static void Ekle(string kategori, string ad, Func<GameObject> yap, bool siper = false, bool sadeceEditor = false)
        {
            _kayitlar.Add(new Kayit { Kategori = kategori, Ad = ad, Yap = yap, Siper = siper, SadeceEditor = sadeceEditor });
        }

        // ------------------------------------------------------------------ menüler
        [MenuItem("Tools/Level Design/Prefab Kütüphanesi/1 - Kütüphaneyi Oluştur (eksikleri ekle)", false, 1)]
        public static void OlusturMenu() => Calistir(false);

        [MenuItem("Tools/Level Design/Prefab Kütüphanesi/2 - Kütüphaneyi Yeniden Oluştur (üzerine yaz)", false, 2)]
        public static void YenidenOlusturMenu()
        {
            if (!EditorUtility.DisplayDialog("Üzerine yaz",
                    "PrefabKutuphanesi/Prefablar altındaki tüm üretilmiş prefablar silinip yeniden oluşturulacak.\n" +
                    "Bu prefablarda elle yaptığın değişiklikler kaybolur. Devam edilsin mi?", "Evet", "Vazgeç"))
                return;
            Calistir(true);
        }

        [MenuItem("Tools/Level Design/Prefab Kütüphanesi/3 - Katalog Sahnesini Kur", false, 20)]
        public static void KatalogMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            KatalogKur();
        }

        [MenuItem("Tools/Level Design/Prefab Kütüphanesi/4 - Metrik Salonu Sahnesini Kur", false, 21)]
        public static void MetrikMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            MetrikSalonuKur();
        }

        static void Calistir(bool uzerineYaz)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Üretim boş, geçici bir sahnede yapılır: açık olan ortak sahneler hiçbir şekilde kirlenmez.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            _uzerineYaz = uzerineYaz;
            _olusan = _atlanan = _hata = 0;
            _kayitlar.Clear();
            _yol.Clear();

            Klasor(Kok_);
            Klasor(MatKlasor);
            Klasor(PrefabKlasor);
            Klasor(SahneKlasor);
            foreach (var k in Kategoriler) Klasor(PrefabKlasor + "/" + k);

            Malzemeler();
            Tanimla();

            try
            {
                for (int i = 0; i < _kayitlar.Count; i++)
                {
                    var k = _kayitlar[i];
                    string yol = PrefabKlasor + "/" + k.Kategori + "/" + k.Ad + ".prefab";
                    _yol[k.Ad] = yol;

                    if (EditorUtility.DisplayCancelableProgressBar("Seviye kütüphanesi",
                            k.Kategori + " / " + k.Ad, i / (float)_kayitlar.Count))
                        break;

                    if (!_uzerineYaz && File.Exists(yol)) { _atlanan++; continue; }

                    GameObject go = null;
                    try
                    {
                        go = k.Yap();
                        go.name = k.Ad;
                        if (k.Siper && SIPER_KATMANI >= 0) KatmanAyarla(go, SIPER_KATMANI);
                        if (k.SadeceEditor) go.tag = "EditorOnly";
                        PrefabUtility.SaveAsPrefabAsset(go, yol, out bool basarili);
                        if (basarili) _olusan++; else { _hata++; Debug.LogError("[Seviye] Kaydedilemedi: " + yol); }
                    }
                    catch (Exception e)
                    {
                        _hata++;
                        Debug.LogError("[Seviye] " + k.Ad + " oluşturulamadı: " + e);
                    }
                    finally
                    {
                        if (go != null) Object.DestroyImmediate(go);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            string ozet = "Oluşturulan: " + _olusan + "\nAtlanan (zaten vardı): " + _atlanan + "\nHata: " + _hata +
                          "\nToplam tanım: " + _kayitlar.Count;
            Debug.Log("[Seviye] " + ozet.Replace("\n", " | "));

            KatalogKur();
            EditorUtility.DisplayDialog("Seviye kütüphanesi", ozet +
                "\n\nKatalog sahnesi açıldı: " + SahneKlasor + "/LVL_Katalog.unity" +
                (_hata > 0 ? "\n\nHata detayları Console'da." : ""), "Tamam");
        }

        // ------------------------------------------------------------------ yardımcılar: dosya, malzeme
        static void Klasor(string yol)
        {
            if (AssetDatabase.IsValidFolder(yol)) return;
            string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
            Klasor(ust);
            AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
        }

        static string S(float f) => f.ToString("0.##", CultureInfo.InvariantCulture);

        static Material M(string ad)
        {
            if (_mat.TryGetValue(ad, out var m) && m != null) return m;
            throw new Exception("Malzeme tanımlı değil: " + ad);
        }

        static void Malzemeler()
        {
            _mat.Clear();
            Malzeme("Zemin", new Color(0.36f, 0.37f, 0.39f));
            Malzeme("Duvar", new Color(0.78f, 0.78f, 0.76f));
            Malzeme("DisCephe", new Color(0.64f, 0.61f, 0.56f));
            Malzeme("Tavan", new Color(0.68f, 0.68f, 0.70f));
            Malzeme("Cati", new Color(0.46f, 0.42f, 0.40f));
            Malzeme("Pervaz", new Color(0.30f, 0.30f, 0.32f));
            Malzeme("SiperAlcak", new Color(0.95f, 0.55f, 0.15f));
            Malzeme("SiperYuksek", new Color(0.80f, 0.33f, 0.08f));
            Malzeme("Tirmanma", new Color(0.95f, 0.82f, 0.15f));
            Malzeme("Merdiven", new Color(0.35f, 0.68f, 0.38f));
            Malzeme("Metal", new Color(0.42f, 0.50f, 0.58f));
            Malzeme("Esya", new Color(0.58f, 0.42f, 0.26f));
            Malzeme("Konteyner", new Color(0.62f, 0.27f, 0.20f));
            Malzeme("Arac", new Color(0.25f, 0.32f, 0.50f));
            Malzeme("Bitki", new Color(0.30f, 0.55f, 0.25f));
            Malzeme("DisZemin", new Color(0.42f, 0.44f, 0.40f));
            Malzeme("Tehlike", new Color(0.85f, 0.15f, 0.15f));
            Malzeme("Gelistirici", new Color(1f, 0f, 1f));
            Malzeme("Cam", new Color(0.55f, 0.80f, 1f, 0.30f), true);
            Malzeme("Tel", new Color(0.65f, 0.65f, 0.65f, 0.35f), true);
            Malzeme("HacimTetik", new Color(0.20f, 0.50f, 1f, 0.25f), true);
            Malzeme("HacimOlum", new Color(1f, 0.10f, 0.10f, 0.25f), true);
            Malzeme("HacimKontrol", new Color(0.20f, 1f, 0.30f, 0.25f), true);
            Malzeme("HacimSes", new Color(0.60f, 0.30f, 1f, 0.25f), true);
        }

        static void Malzeme(string ad, Color renk, bool seffaf = false)
        {
            string yol = MatKlasor + "/M_LVL_" + ad + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                mat = new Material(sh) { name = "M_LVL_" + ad };
                mat.color = renk;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", renk);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                if (seffaf) SeffafYap(mat);
                AssetDatabase.CreateAsset(mat, yol);
            }
            _mat[ad] = mat;
        }

        static void SeffafYap(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static void KatmanAyarla(GameObject go, int katman)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                // İç içe prefabların kendi katmanı korunur (yalnızca bu prefabın kendi objeleri).
                if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) continue;
                t.gameObject.layer = katman;
            }
        }

        // ------------------------------------------------------------------ yardımcılar: geometri
        static GameObject Kok(string ad = "Prefab") => new GameObject(ad);

        static Bounds YerelSinir(ProBuilderMesh pb)
        {
            var p = pb.positions;
            var b = new Bounds(p[0], Vector3.zero);
            for (int i = 1; i < p.Count; i++) b.Encapsulate(p[i]);
            return b;
        }

        static void MalzemeVer(ProBuilderMesh pb, Material mat)
        {
            pb.GetComponent<MeshRenderer>().sharedMaterial = mat;
            foreach (var f in pb.faces) f.submeshIndex = 0;
            pb.ToMesh();
            pb.Refresh();
        }

        /// ProBuilder şeklini ebeveynin altına koyar; sınır kutusunun merkezi 'merkez'e gelir.
        static ProBuilderMesh Yerlestir(ProBuilderMesh pb, Transform e, string ad, Vector3 merkez, Quaternion rot, Material mat)
        {
            pb.gameObject.name = ad;
            var t = pb.transform;
            t.SetParent(e, false);
            t.localScale = Vector3.one;
            t.localRotation = rot;
            Bounds b = YerelSinir(pb);
            t.localPosition = merkez - rot * b.center;
            MalzemeVer(pb, mat);
            return pb;
        }

        static void KutuCarpisma(ProBuilderMesh pb)
        {
            var b = YerelSinir(pb);
            var bc = pb.gameObject.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = b.size;
        }

        static void MeshCarpisma(ProBuilderMesh pb, bool konveks)
        {
            var mc = pb.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = konveks;
        }

        static GameObject Kutu(Transform e, string ad, Vector3 merkez, Vector3 boyut, string mat, bool carp = true, float yaw = 0f)
        {
            return KutuQ(e, ad, merkez, boyut, mat, carp, Quaternion.Euler(0f, yaw, 0f));
        }

        static GameObject KutuQ(Transform e, string ad, Vector3 merkez, Vector3 boyut, string mat, bool carp, Quaternion rot)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, boyut);
            Yerlestir(pb, e, ad, merkez, rot, M(mat));
            if (carp) KutuCarpisma(pb);
            return pb.gameObject;
        }

        /// En küçük ve en büyük köşeden kutu.
        static GameObject KutuAB(Transform e, string ad, Vector3 a, Vector3 b, string mat, bool carp = true)
        {
            Vector3 min = Vector3.Min(a, b), max = Vector3.Max(a, b);
            return Kutu(e, ad, (min + max) * 0.5f, max - min, mat, carp);
        }

        /// Y ekseninde silindir; 'merkez' silindirin tam ortası.
        static GameObject Silindir(Transform e, string ad, Vector3 merkez, float cap, float boy, string mat,
            bool carp = true, Vector3 euler = default, int bolum = 16)
        {
            var pb = ShapeGenerator.GenerateCylinder(PivotLocation.Center, bolum, cap * 0.5f, boy, 0);
            Yerlestir(pb, e, ad, merkez, Quaternion.Euler(euler), M(mat));
            if (carp) MeshCarpisma(pb, true);
            return pb.gameObject;
        }

        static GameObject Koni(Transform e, string ad, Vector3 merkez, float cap, float boy, string mat, bool carp = true)
        {
            var pb = ShapeGenerator.GenerateCone(PivotLocation.Center, cap * 0.5f, boy, 12);
            Yerlestir(pb, e, ad, merkez, Quaternion.identity, M(mat));
            if (carp) MeshCarpisma(pb, true);
            return pb.gameObject;
        }

        /// Sadece çarpışma (görünmez) kutusu.
        static BoxCollider Carpisma(Transform e, string ad, Vector3 merkez, Vector3 boyut, float yaw = 0f, bool tetik = false)
        {
            var g = new GameObject(ad);
            g.transform.SetParent(e, false);
            g.transform.localPosition = merkez;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var b = g.AddComponent<BoxCollider>();
            b.size = boyut;
            b.isTrigger = tetik;
            return b;
        }

        /// Konveks bir gövdeyi yüzey çokgenlerinden kurar. Yüz yönleri merkeze göre otomatik dışa çevrilir.
        static ProBuilderMesh Govde(List<Vector3[]> yuzler)
        {
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var y in yuzler) foreach (var p in y) { c += p; n++; }
            c /= Mathf.Max(1, n);

            var pos = new List<Vector3>();
            var faces = new List<Face>();
            foreach (var y0 in yuzler)
            {
                var y = y0;
                Vector3 yc = Vector3.zero;
                foreach (var p in y) yc += p;
                yc /= y.Length;

                // Newell normali
                Vector3 nrm = Vector3.zero;
                for (int i = 0; i < y.Length; i++)
                {
                    Vector3 a = y[i], b = y[(i + 1) % y.Length];
                    nrm.x += (a.y - b.y) * (a.z + b.z);
                    nrm.y += (a.z - b.z) * (a.x + b.x);
                    nrm.z += (a.x - b.x) * (a.y + b.y);
                }
                // Newell normali = Cross(b-a, c-a) ile aynı yön; Unity'de ön yüz bu yöne bakar.
                Vector3 onYuz = nrm;
                if (Vector3.Dot(onYuz, yc - c) < 0f)
                {
                    y = (Vector3[])y.Clone();
                    Array.Reverse(y);
                }

                int baz = pos.Count;
                pos.AddRange(y);
                var tri = new List<int>();
                for (int i = 1; i < y.Length - 1; i++) { tri.Add(baz); tri.Add(baz + i); tri.Add(baz + i + 1); }
                faces.Add(new Face(tri));
            }
            return ProBuilderMesh.Create(pos, faces);
        }

        /// (z, y) düzleminde konveks profili X boyunca 'genislik' kadar uzatır. Profil orijini = obje orijini.
        static GameObject ProfilUzat(Transform e, string ad, float genislik, Vector2[] profil, Vector3 orijin, float yaw,
            string mat, bool carp = true, bool gorunur = true)
        {
            int n = profil.Length;
            var a = new Vector3[n];
            var b = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                a[i] = new Vector3(0f, profil[i].y, profil[i].x);
                b[i] = new Vector3(genislik, profil[i].y, profil[i].x);
            }
            var yuzler = new List<Vector3[]> { a, b };
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                yuzler.Add(new[] { a[i], a[j], b[j], b[i] });
            }
            var pb = Govde(yuzler);
            pb.gameObject.name = ad;
            var t = pb.transform;
            t.SetParent(e, false);
            t.localScale = Vector3.one;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localPosition = orijin;
            MalzemeVer(pb, M(mat));
            if (carp) MeshCarpisma(pb, true);
            if (!gorunur) pb.GetComponent<MeshRenderer>().enabled = false;
            return pb.gameObject;
        }

        // ------------------------------------------------------------------ açıklıklı dikdörtgen bölme
        /// A×B dikdörtgeni, içindeki dikdörtgen deliklerin etrafında dolu dikdörtgenlere böler.
        static List<Rect> Parcala(float A, float B, IList<Rect> delikler)
        {
            var sonuc = new List<Rect>();
            var xs = new List<float> { 0f, A };
            if (delikler != null)
                foreach (var d in delikler) { xs.Add(Mathf.Clamp(d.xMin, 0f, A)); xs.Add(Mathf.Clamp(d.xMax, 0f, A)); }
            xs = xs.Distinct().OrderBy(v => v).ToList();

            List<Vector2> akt = null;
            float aktX0 = 0f, aktX1 = 0f;
            for (int i = 0; i < xs.Count - 1; i++)
            {
                float x0 = xs[i], x1 = xs[i + 1];
                if (x1 - x0 < 0.0005f) continue;
                float xm = (x0 + x1) * 0.5f;
                var dolu = new List<Vector2> { new Vector2(0f, B) };
                if (delikler != null)
                    foreach (var d in delikler)
                        if (d.xMin < xm && d.xMax > xm) dolu = Cikar(dolu, d.yMin, d.yMax);

                if (akt != null && Ayni(akt, dolu)) { aktX1 = x1; continue; }
                Bosalt(sonuc, akt, aktX0, aktX1);
                akt = dolu; aktX0 = x0; aktX1 = x1;
            }
            Bosalt(sonuc, akt, aktX0, aktX1);
            return sonuc;
        }

        static List<Vector2> Cikar(List<Vector2> araliklar, float a, float b)
        {
            var r = new List<Vector2>();
            foreach (var v in araliklar)
            {
                if (b <= v.x || a >= v.y) { r.Add(v); continue; }
                if (a > v.x) r.Add(new Vector2(v.x, a));
                if (b < v.y) r.Add(new Vector2(b, v.y));
            }
            return r;
        }

        static bool Ayni(List<Vector2> a, List<Vector2> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (Mathf.Abs(a[i].x - b[i].x) > 1e-4f || Mathf.Abs(a[i].y - b[i].y) > 1e-4f) return false;
            return true;
        }

        static void Bosalt(List<Rect> s, List<Vector2> akt, float x0, float x1)
        {
            if (akt == null) return;
            foreach (var v in akt)
                if (v.y - v.x > 0.0005f) s.Add(new Rect(x0, v.x, x1 - x0, v.y - v.x));
        }

        // ------------------------------------------------------------------ yapı taşları
        /// Duvar: +X yönünde L uzunluk, Y'de H yükseklik, kalınlık Z'de ortalı. Açıklıklar Rect(x, y, genişlik, yükseklik).
        static void Duvar(Transform e, float L, float H, float T, string mat, IList<Rect> aciklik,
            Vector3 ofset = default, float yaw = 0f, bool carp = true, string onEk = "Duvar")
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            int i = 0;
            foreach (var r in Parcala(L, H, aciklik))
            {
                var merkez = new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f);
                Kutu(e, onEk + "_" + (++i), ofset + q * merkez, new Vector3(r.width, r.height, T), mat, carp, yaw);
            }
        }

        static GameObject DuvarPrefab(float L, float H, float T, string mat, params Rect[] aciklik)
        {
            var k = Kok();
            Duvar(k.transform, L, H, T, mat, aciklik);
            return k;
        }

        /// Plaka (döşeme/tavan): X×Z, üst yüzü yUst'te, delikler Rect(x, z, gx, gz).
        static void Plaka(Transform e, float X, float Z, float yUst, float t, string mat, IList<Rect> delik,
            Vector3 ofset = default, string onEk = "Plaka", bool carp = true)
        {
            int i = 0;
            foreach (var r in Parcala(X, Z, delik))
                Kutu(e, onEk + "_" + (++i), ofset + new Vector3(r.x + r.width * 0.5f, yUst - t * 0.5f, r.y + r.height * 0.5f),
                    new Vector3(r.width, t, r.height), mat, carp);
        }

        static GameObject PlakaPrefab(float X, float Z, float yUst, float t, string mat, params Rect[] delik)
        {
            var k = Kok();
            Plaka(k.transform, X, Z, yUst, t, mat, delik);
            return k;
        }

        /// Düz merdiven: tabanOn = ilk basamağın alt-ön kenarının ortası; +Z (yaw ile döner) yönünde yükselir.
        /// Görünür basamaklar + basamak burunlarına oturan görünmez rampa çarpışması (karakter kontrolcüsü için pürüzsüz).
        static float Merdiven(Transform e, string ad, float W, float H, Vector3 tabanOn, float yaw, string mat = "Merdiven")
        {
            int n = Mathf.Max(2, Mathf.RoundToInt(H / RIHT));
            float r = H / n, d = BASAMAK, L = n * d;
            var q = Quaternion.Euler(0f, yaw, 0f);
            var pb = ShapeGenerator.GenerateStair(PivotLocation.Center, new Vector3(W, H, L), n, true);
            Yerlestir(pb, e, ad, tabanOn + q * new Vector3(0f, H * 0.5f, L * 0.5f), q, M(mat));
            var prof = new[]
            {
                new Vector2(0f, 0f), new Vector2(0f, r), new Vector2(L - d, H), new Vector2(L, H), new Vector2(L, 0f)
            };
            ProfilUzat(e, ad + "_Carpisma", W, prof, tabanOn + q * new Vector3(-W * 0.5f, 0f, 0f), yaw, mat, true, false);
            return L;
        }

        /// Rampa (kama): tabanOn = alt-ön kenar ortası, +Z yönünde 'aci' derece ile H yüksekliğe çıkar.
        static void Rampa(Transform e, string ad, float W, float H, float aci, Vector3 tabanOn, float yaw, string mat = "Merdiven")
        {
            float L = H / Mathf.Tan(aci * Mathf.Deg2Rad);
            var q = Quaternion.Euler(0f, yaw, 0f);
            var prof = new[] { new Vector2(0f, 0f), new Vector2(L, H), new Vector2(L, 0f) };
            ProfilUzat(e, ad, W, prof, tabanOn + q * new Vector3(-W * 0.5f, 0f, 0f), yaw, mat, true, true);
        }

        /// Korkuluk: +X yönünde L, dikmeler ≤1 m, üst ve orta küpeşte, tek görünmez çarpışma kutusu.
        static void Korkuluk(Transform e, float L, float H, Vector3 bas, float yaw, string mat = "Metal", string onEk = "Korkuluk")
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            int n = Mathf.Max(1, Mathf.CeilToInt(L - 0.001f));
            for (int i = 0; i <= n; i++)
            {
                float x = L * i / n;
                x = Mathf.Clamp(x, 0.025f, L - 0.025f);
                Kutu(e, onEk + "_Dikme_" + i, bas + q * new Vector3(x, H * 0.5f, 0f), new Vector3(0.05f, H, 0.05f), mat, false, yaw);
            }
            Kutu(e, onEk + "_Ust", bas + q * new Vector3(L * 0.5f, H - 0.025f, 0f), new Vector3(L, 0.05f, 0.06f), mat, false, yaw);
            Kutu(e, onEk + "_Orta", bas + q * new Vector3(L * 0.5f, H * 0.5f, 0f), new Vector3(L, 0.04f, 0.04f), mat, false, yaw);
            Carpisma(e, onEk + "_Carpisma", bas + q * new Vector3(L * 0.5f, H * 0.5f, 0f), new Vector3(L, H, 0.1f), yaw);
        }

        /// Havalandırma kanalı hücresi: +X boyunca L, dış 1.5×1.5, iç 1.25×1.25. Parametreler: KAPALI kenarlar.
        static GameObject Kanal(float L, bool xEksi, bool xArti, bool zEksi, bool zArti)
        {
            var k = Kok();
            var t = k.transform;
            float O = KANAL_DIS, w = KANAL_DUVAR, h = O * 0.5f;
            KutuAB(t, "Taban", new Vector3(0f, 0f, -h), new Vector3(L, w, h), "Metal");
            KutuAB(t, "Tavan", new Vector3(0f, O - w, -h), new Vector3(L, O, h), "Metal");
            if (zEksi) KutuAB(t, "Yan_ZEksi", new Vector3(0f, w, -h), new Vector3(L, O - w, -h + w), "Metal");
            if (zArti) KutuAB(t, "Yan_ZArti", new Vector3(0f, w, h - w), new Vector3(L, O - w, h), "Metal");
            if (xEksi) KutuAB(t, "Yan_XEksi", new Vector3(0f, w, -h + w), new Vector3(w, O - w, h - w), "Metal");
            if (xArti) KutuAB(t, "Yan_XArti", new Vector3(L - w, w, -h + w), new Vector3(L, O - w, h - w), "Metal");
            return k;
        }

        /// İçi boş kulübe: güneybatı köşesi pivot, X×Z taban, H yükseklik, güney duvarda kapı.
        static GameObject Kulube(float X, float Z, float H, float T, float kapiG, float kapiY, bool pencere, string mat)
        {
            var k = Kok();
            var t = k.transform;
            Plaka(t, X, Z, 0.1f, 0.1f, "Zemin", null, default, "Taban");
            var guney = new List<Rect> { new Rect((X - kapiG) * 0.5f, 0f, kapiG, kapiY) };
            Duvar(t, X, H, T, mat, guney, Vector3.zero, 0f, true, "Guney");
            var pen = pencere ? new List<Rect> { new Rect(Z * 0.5f - 0.6f, 1.0f, 1.2f, 1.0f) } : null;
            Duvar(t, X, H, T, mat, pencere ? new List<Rect> { new Rect(X * 0.5f - 0.6f, 1.0f, 1.2f, 1.0f) } : null,
                new Vector3(0f, 0f, Z), 0f, true, "Kuzey");
            Duvar(t, Z, H, T, mat, pen, Vector3.zero, -90f, true, "Bati");
            Duvar(t, Z, H, T, mat, pen, new Vector3(X, 0f, 0f), -90f, true, "Dogu");
            foreach (var p in new[] { new Vector3(0, 0, 0), new Vector3(X, 0, 0), new Vector3(0, 0, Z), new Vector3(X, 0, Z) })
                Kutu(t, "Kose", p + new Vector3(0f, H * 0.5f, 0f), new Vector3(T, H, T), mat);
            KutuAB(t, "Cati", new Vector3(-0.3f, H, -0.3f), new Vector3(X + 0.3f, H + 0.15f, Z + 0.3f), "Cati");
            return k;
        }

        /// İç içe prefab yerleştirir (önce üretilmiş olmalı).
        static GameObject Koy(Transform e, string ad, Vector3 konum, float yaw = 0f)
        {
            if (!_yol.TryGetValue(ad, out string yol))
                throw new Exception("İç içe prefab bulunamadı (isim hatası): " + ad);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (asset == null)
                throw new Exception("İç içe prefab diskte yok: " + yol);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, e);
            go.transform.localPosition = konum;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// Uç uca prefab dizer (duvar sıraları için). Her öğe: (prefab adı, uzunluk).
        static void Sira(Transform e, Vector3 bas, float yaw, params (string ad, float L)[] parcalar)
        {
            Vector3 yon = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 p = bas;
            foreach (var (ad, L) in parcalar)
            {
                Koy(e, ad, p, yaw);
                p += yon * L;
            }
        }
    }
}
