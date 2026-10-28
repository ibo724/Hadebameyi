// Kütüphane yerleştirme araçları (sadece editör).
//   A) Otomatik oturtma: kütüphane prefabı sahneye bırakılınca X/Z ızgaraya, Y alttaki yüzeye oturur.
//   B) Devam ettir: seçili parçanın bir kopyasını bitiş ucuna ekler (düz, sola veya sağa dönerek).
// Kısayollar Edit > Shortcuts > "Level Design/Kütüphane" altında değiştirilebilir.
// Sadece PrefabKutuphanesi/Prefablar altındaki prefabların örneklerine dokunur (B seçili her objede çalışır).

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace SeviyeTasarim.EditorAraclari
{
    [InitializeOnLoad]
    public static class KutuphaneYerlestirme
    {
        const string AnahtarOto = "SeviyeTasarim.OtoOturt";
        const string AnahtarIzgara = "SeviyeTasarim.Izgara";
        const string KutuphaneKlasoru = "Assets/_LevelProject/PrefabKutuphanesi/Prefablar/";
        const string Menu = "Tools/Level Design/Prefab Kütüphanesi/Yerleştirme/";

        static readonly HashSet<int> _bekleyen = new HashSet<int>();
        static readonly HashSet<int> _kendiOlusturdugum = new HashSet<int>();
        static int _undoGrubu = -1;
        static bool _islemPlanli;

        static KutuphaneYerlestirme()
        {
            ObjectChangeEvents.changesPublished += Degisiklikler;
        }

        public static bool OtoOturt
        {
            get => EditorPrefs.GetBool(AnahtarOto, true);
            set => EditorPrefs.SetBool(AnahtarOto, value);
        }

        public static float Izgara
        {
            get => EditorPrefs.GetFloat(AnahtarIzgara, 0.25f);
            set => EditorPrefs.SetFloat(AnahtarIzgara, Mathf.Max(0.05f, value));
        }

        // ================================================================== A) OTOMATİK OTURTMA
        static void Degisiklikler(ref ObjectChangeEventStream akis)
        {
            if (!OtoOturt) return;
            for (int i = 0; i < akis.length; i++)
            {
                if (akis.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy) continue;
                akis.GetCreateGameObjectHierarchyEvent(i, out CreateGameObjectHierarchyEventArgs e);
                _bekleyen.Add(e.instanceId);
            }
            if (_bekleyen.Count == 0 || _islemPlanli) return;
            _islemPlanli = true;
            _undoGrubu = Undo.GetCurrentGroup();
            EditorApplication.delayCall += BekleyenleriIsle;
        }

        static void BekleyenleriIsle()
        {
            _islemPlanli = false;
            var liste = new List<int>(_bekleyen);
            _bekleyen.Clear();

            foreach (int id in liste)
            {
                if (_kendiOlusturdugum.Remove(id)) continue;          // "Devam ettir" zaten tam yerine koydu
                var go = EditorUtility.EntityIdToObject(id) as GameObject;
                if (go == null || !KutuphaneOrnegi(go)) continue;
                if (PrefabStageUtility.GetPrefabStage(go) != null) continue; // prefab düzenleme modunda dokunma
                if (YerindeKopya(go)) continue;                        // Ctrl+D / yapıştır: aynı yerde kalsın
                Oturt(go, true);
            }

            if (_undoGrubu >= 0) Undo.CollapseUndoOperations(_undoGrubu);
            _undoGrubu = -1;
        }

        /// Kütüphane prefabının sahnedeki kök örneği mi?
        static bool KutuphaneOrnegi(GameObject go)
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) return false;
            var kaynak = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (kaynak == null) return false;
            string yol = AssetDatabase.GetAssetPath(kaynak);
            return yol.StartsWith(KutuphaneKlasoru);
        }

        /// Aynı ebeveyn altında, aynı prefabdan, aynı yerde başka bir örnek var mı (yerinde çoğaltma)?
        static bool YerindeKopya(GameObject go)
        {
            var kaynak = PrefabUtility.GetCorrespondingObjectFromSource(go);
            Transform t = go.transform;
            IEnumerable<Transform> kardesler = t.parent != null ? Cocuklar(t.parent) : Kokler(go);
            foreach (var k in kardesler)
            {
                if (k == t) continue;
                if ((k.position - t.position).sqrMagnitude > 1e-6f) continue;
                if (Quaternion.Angle(k.rotation, t.rotation) > 0.1f) continue;
                if (PrefabUtility.GetCorrespondingObjectFromSource(k.gameObject) == kaynak) return true;
            }
            return false;
        }

        static IEnumerable<Transform> Cocuklar(Transform p)
        {
            for (int i = 0; i < p.childCount; i++) yield return p.GetChild(i);
        }

        static IEnumerable<Transform> Kokler(GameObject go)
        {
            foreach (var r in go.scene.GetRootGameObjects()) yield return r.transform;
        }

        /// X/Z'yi ızgaraya, yönü 90°'nin katına, Y'yi (istenirse) alttaki yüzeye oturtur.
        static void Oturt(GameObject go, bool yuzeyeIndir)
        {
            Transform t = go.transform;
            float g = Izgara;
            Vector3 p = t.position;
            p.x = Mathf.Round(p.x / g) * g;
            p.z = Mathf.Round(p.z / g) * g;
            if (yuzeyeIndir) p.y = YuzeyYuksekligi(go, p);

            Vector3 e = t.eulerAngles;
            bool duz = Mathf.Abs(Mathf.DeltaAngle(e.x, 0f)) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(e.z, 0f)) < 0.5f;

            Undo.RecordObject(t, "Kütüphane: ızgaraya oturt");
            t.position = p;
            if (duz) t.rotation = Quaternion.Euler(0f, Mathf.Round(e.y / 90f) * 90f, 0f);
        }

        static float YuzeyYuksekligi(GameObject go, Vector3 p)
        {
            Physics.SyncTransforms();
            var kendi = new HashSet<Collider>(go.GetComponentsInChildren<Collider>(true));
            // 1) Bırakıldığı noktanın hemen altı (normal durum: bir yüzeyin üstüne bırakıldı)
            if (EnYakinAlt(new Vector3(p.x, p.y + 0.05f, p.z), 2000f, kendi, out float y)) return y;
            // 2) Boşluğa ya da zeminin altına düştüyse: o X/Z'deki en üst yüzey
            if (EnYakinAlt(new Vector3(p.x, p.y + 2000f, p.z), 4000f, kendi, out y)) return y;
            float g = Izgara;
            return Mathf.Round(p.y / g) * g;
        }

        static bool EnYakinAlt(Vector3 baslangic, float mesafe, HashSet<Collider> haric, out float y)
        {
            y = 0f;
            float enYakin = float.MaxValue;
            bool bulundu = false;
            foreach (var h in Physics.RaycastAll(baslangic, Vector3.down, mesafe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (haric.Contains(h.collider)) continue;
                if (h.distance < enYakin) { enYakin = h.distance; y = h.point.y; bulundu = true; }
            }
            return bulundu;
        }

        // ================================================================== B) DEVAM ETTİR
        [Shortcut("Level Design/Kütüphane/Devam Ettir (düz)", KeyCode.D, ShortcutModifiers.Alt)]
        [MenuItem(Menu + "Devam Ettir (düz)", false, 40)]
        public static void DevamDuz() => Devam(0f);

        [Shortcut("Level Design/Kütüphane/Sola Dönerek Devam", KeyCode.Q, ShortcutModifiers.Alt)]
        [MenuItem(Menu + "Sola Dönerek Devam", false, 41)]
        public static void DevamSola() => Devam(-90f);

        [Shortcut("Level Design/Kütüphane/Sağa Dönerek Devam", KeyCode.W, ShortcutModifiers.Alt)]
        [MenuItem(Menu + "Sağa Dönerek Devam", false, 42)]
        public static void DevamSaga() => Devam(90f);

        [Shortcut("Level Design/Kütüphane/Geriye Devam", KeyCode.S, ShortcutModifiers.Alt | ShortcutModifiers.Shift)]
        [MenuItem(Menu + "Geriye Devam", false, 43)]
        public static void DevamGeri() => Devam(180f);

        [Shortcut("Level Design/Kütüphane/Seçiliyi Izgaraya Oturt", KeyCode.O, ShortcutModifiers.Alt)]
        [MenuItem(Menu + "Seçiliyi Izgaraya Oturt", false, 60)]
        public static void SeciliyiOturt()
        {
            var secim = Selection.GetFiltered<GameObject>(SelectionMode.TopLevel | SelectionMode.Editable);
            int grup = Undo.GetCurrentGroup();
            foreach (var go in secim) Oturt(go, false);
            Undo.CollapseUndoOperations(grup);
        }

        [MenuItem(Menu + "Otomatik Oturtma Açık", false, 80)]
        static void OtoDegistir() => OtoOturt = !OtoOturt;

        [MenuItem(Menu + "Otomatik Oturtma Açık", true)]
        static bool OtoDegistirKontrol()
        {
            UnityEditor.Menu.SetChecked(Menu + "Otomatik Oturtma Açık", OtoOturt);
            return true;
        }

        /// Seçili her parçanın bir kopyasını, kendi +X ekseni boyunca bitiş ucuna koyar.
        /// donus: 0 düz, -90 sola, +90 sağa, 180 geri (dünya Y ekseninde).
        public static void Devam(float donus)
        {
            var secim = Selection.GetFiltered<GameObject>(SelectionMode.TopLevel | SelectionMode.Editable);
            if (secim.Length == 0)
            {
                var sv = SceneView.lastActiveSceneView;
                if (sv != null) sv.ShowNotification(new GUIContent("Önce bir parça seç"), 1.5f);
                return;
            }

            int grup = Undo.GetCurrentGroup();
            var yeniler = new List<Object>();
            foreach (var go in secim)
            {
                if (!YerelSinir(go.transform, out Bounds b)) continue;
                Transform t = go.transform;

                Quaternion R = t.rotation;
                Quaternion R2 = Quaternion.Euler(0f, donus, 0f) * R;
                Vector3 bitis, P2;
                if (Mathf.Approximately(donus, 180f))
                {
                    // Geriye: kopya, parçanın başlangıç ucunun öncesine aynı yönde eklenir.
                    R2 = R;
                    P2 = t.position - R * new Vector3(b.max.x - b.min.x, 0f, 0f);
                }
                else
                {
                    bitis = t.TransformPoint(new Vector3(b.max.x, 0f, 0f));
                    P2 = bitis - R2 * new Vector3(b.min.x * t.lossyScale.x, 0f, 0f);
                }

                GameObject kopya;
                if (PrefabUtility.IsAnyPrefabInstanceRoot(go) && PrefabUtility.GetCorrespondingObjectFromSource(go) is GameObject kaynak)
                    kopya = (GameObject)PrefabUtility.InstantiatePrefab(kaynak, t.parent);
                else
                {
                    kopya = Object.Instantiate(go, t.parent);
                    kopya.name = go.name;
                }
                kopya.transform.SetPositionAndRotation(P2, R2);
                kopya.transform.localScale = t.localScale;
                kopya.transform.SetSiblingIndex(t.GetSiblingIndex() + 1);
                Undo.RegisterCreatedObjectUndo(kopya, "Kütüphane: devam ettir");
                _kendiOlusturdugum.Add(kopya.GetInstanceID());
                yeniler.Add(kopya);
            }
            Undo.CollapseUndoOperations(grup);
            if (yeniler.Count > 0) Selection.objects = yeniler.ToArray();
        }

        /// Kökün yerel uzayında, görünür mesh'lerin (yoksa çarpışmaların) sınır kutusu.
        static bool YerelSinir(Transform kok, out Bounds b)
        {
            b = default;
            bool var_ = false;
            Matrix4x4 dunyadanYerele = kok.worldToLocalMatrix;
            foreach (var mf in kok.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Matrix4x4 m = dunyadanYerele * mf.transform.localToWorldMatrix;
                Kapsa(ref b, ref var_, mf.sharedMesh.bounds, m);
            }
            if (!var_)
                foreach (var c in kok.GetComponentsInChildren<Collider>())
                    Kapsa(ref b, ref var_, c.bounds, dunyadanYerele);
            return var_;
        }

        static void Kapsa(ref Bounds b, ref bool var_, Bounds kaynak, Matrix4x4 m)
        {
            Vector3 mn = kaynak.min, mx = kaynak.max;
            for (int i = 0; i < 8; i++)
            {
                var p = m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? mn.x : mx.x, (i & 2) == 0 ? mn.y : mx.y, (i & 4) == 0 ? mn.z : mx.z));
                if (!var_) { b = new Bounds(p, Vector3.zero); var_ = true; }
                else b.Encapsulate(p);
            }
        }
    }

    // ================================================================== SAHNE PENCERESİ PANELİ
    [Overlay(typeof(SceneView), "seviye-kutuphane-yerlestirme", "Kütüphane Yerleştirme", true)]
    public class KutuphaneYerlestirmePaneli : IMGUIOverlay
    {
        static readonly float[] Izgaralar = { 0.25f, 0.5f, 1f };
        static readonly string[] IzgaraYazilari = { "0.25", "0.5", "1" };

        public override void OnGUI()
        {
            KutuphaneYerlestirme.OtoOturt = GUILayout.Toggle(KutuphaneYerlestirme.OtoOturt, "Bırakınca oturt");

            int secili = System.Array.IndexOf(Izgaralar, KutuphaneYerlestirme.Izgara);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Izgara", GUILayout.Width(42));
            int yeni = GUILayout.Toolbar(secili, IzgaraYazilari);
            GUILayout.EndHorizontal();
            if (yeni != secili && yeni >= 0) KutuphaneYerlestirme.Izgara = Izgaralar[yeni];

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("↶ Sol", "Sola dönerek devam (Alt+Q)"))) KutuphaneYerlestirme.DevamSola();
            if (GUILayout.Button(new GUIContent("Devam", "Düz devam (Alt+D)"))) KutuphaneYerlestirme.DevamDuz();
            if (GUILayout.Button(new GUIContent("Sağ ↷", "Sağa dönerek devam (Alt+W)"))) KutuphaneYerlestirme.DevamSaga();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(new GUIContent("Geri", "Başlangıç ucunun önüne ekle (Alt+Shift+S)"))) KutuphaneYerlestirme.DevamGeri();
            if (GUILayout.Button(new GUIContent("Oturt", "Seçiliyi ızgaraya oturt (Alt+O)"))) KutuphaneYerlestirme.SeciliyiOturt();
            GUILayout.EndHorizontal();
        }
    }
}
