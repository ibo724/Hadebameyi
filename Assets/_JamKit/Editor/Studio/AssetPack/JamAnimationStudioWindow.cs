using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Animation & Signature Style Studio (14th Studio Window):
/// - Tab 1: Switch all 120+ AssetPack prefabs between 4 'Hadebameyi Maket-Cizgi' style presets in 1 click
/// - Tab 2: Browse & live-scrub all 52 stylized AnimationClips (Character, Weapon, World/Prop, UI) in SceneView
/// - Tab 3: One-click spawn rigged characters (with optional gun), animated hero props & Pack 9 landmarks
/// </summary>
public sealed class JamAnimationStudioWindow : EditorWindow
{
    private enum Tab { StilSablonu, AnimasyonKutuphanesi, KarakterVeHareketli }
    private static readonly string[] TabNames = { "Stil Şablonu (Maket-Çizgi)", "Animasyon Kütüphanesi (75)", "Karakter, Prop & Tabela" };

    private enum AnimCategory { Tumu, Karakter, Silah, Dunya, UI }
    private static readonly string[] CategoryNames = { "Tümü", "Karakter (22)", "Silah/FPS (15)", "Dünya / Prop (30)", "UI / HUD (8)" };

    private sealed class ClipRow
    {
        public AnimationClip Clip;
        public string Name;
        public string Path;
        public AnimCategory Category;
        public float Length;
        public bool Loop;
        public int Curves;
    }

    private Tab tab;
    private AnimCategory catFilter = AnimCategory.Tumu;
    private string search = "";
    private Vector2 scroll;
    private readonly List<ClipRow> clips = new List<ClipRow>();
    private ClipRow previewClip;
    private float previewNorm;
    private bool equipRifleOnSpawn = true;
    private JamAnimationPackBuilder.StylePreset activePreset = JamAnimationPackBuilder.StylePreset.MaketCizgiKlasik;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Animasyon ve Stil Stüdyosu", priority = 24)]
    public static void Open()
    {
        var win = GetWindow<JamAnimationStudioWindow>("Animasyon & Stil Stüdyosu");
        win.minSize = new Vector2(640f, 540f);
        win.RefreshClips();
        win.Show();
    }

    private void OnEnable() => RefreshClips();

    private void RefreshClips()
    {
        clips.Clear();
        ScanFolder(JamAnimationPackBuilder.CharAnimFolder, AnimCategory.Karakter);
        ScanFolder(JamAnimationPackBuilder.WeaponAnimFolder, AnimCategory.Silah);
        ScanFolder(JamAnimationPackBuilder.WorldAnimFolder, AnimCategory.Dunya);
        ScanFolder(JamAnimationPackBuilder.UiAnimFolder, AnimCategory.UI);
        clips.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    private void ScanFolder(string folder, AnimCategory cat)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) continue;
            clips.Add(new ClipRow
            {
                Clip = clip,
                Name = clip.name,
                Path = path,
                Category = cat,
                Length = clip.length,
                Loop = clip.isLooping,
                Curves = AnimationUtility.GetCurveBindings(clip).Length,
            });
        }
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Animasyon ve Stil Stüdyosu — Hadebameyi Maket-Çizgi",
            "Tek elden çıkmış anti-slop görsel stil ön ayarları, 75 stilize animasyon klibi, 6 karakter + zırh/FPS kolları, 13 hareketli mekanizma, 15 tabela ve 185+ prefab.");

        tab = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.StilSablonu: DrawStyleTab(); break;
            case Tab.AnimasyonKutuphanesi: DrawAnimLibraryTab(); break;
            case Tab.KarakterVeHareketli: DrawSpawnerTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    private void DrawStyleTab()
    {
        Palette pal = Palette.Active;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("İmza Görsel Stil Şablonu", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge($"Etkin Palet: {(pal != null ? pal.name : "Varsayılan")}", pal != null ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
        JamStudioStyle.DrawBadge($"Klip Sayısı: {clips.Count}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Stil: {activePreset}", JamStudioStyle.OkColor);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6f);
        EditorGUILayout.HelpBox(
            "Tüm AssetPack modelleri (124+ FBX) Blender aşamasında pişirilmiş taban temas AO'su (Vertex Color) ve keskin pahlı mimari silüetlere sahiptir. Aşağıdan tek tıkla 4 görsel stilden birini tüm 165+ prefab'a uygulayabilirsin.",
            MessageType.Info);

        DrawPresetButton(
            "1 · Maket-Çizgi Klasik (Önerilen İmza Stil)",
            "Keskin iki tonlu cel (0.032), güçlü taban AO'su (0.46), temiz kenar ışığı ve hafif yüzey dokusu.",
            JamAnimationPackBuilder.StylePreset.MaketCizgiKlasik);
        DrawPresetButton(
            "2 · Keskin Çizgi Roman (Comic Ink)",
            "Jilet gibi sert gölge sınırı (0.012), yüksek kontrast taban gölgesi (0.56) ve güçlü parlak rim.",
            JamAnimationPackBuilder.StylePreset.KeskinCizgiRoman);
        DrawPresetButton(
            "3 · Karanlık Endüstriyel / Korku",
            "Derin alt gölgelendirme, parlak vurgu/tehlike emisyonu (×1.45) ve soğuk loş kenar ışığı.",
            JamAnimationPackBuilder.StylePreset.KaranlikEndustriyel);
        DrawPresetButton(
            "4 · Pastel Minyatür (Diorama / Monument Valley)",
            "Yumuşak geçiş, sakin dokusuz yüzeyler ve zarif mimari maket dengesi.",
            JamAnimationPackBuilder.StylePreset.PastelMinyatur);

        EditorGUILayout.Space(8f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Animasyon & Stil Vitrini Sahnesini Aç", GUILayout.Height(28f)))
        {
            if (File.Exists(Path.Combine(JamStudioStyle.ProjectRoot, JamAnimationPackBuilder.AnimShowcaseScenePath)))
                EditorSceneManager.OpenScene(JamAnimationPackBuilder.AnimShowcaseScenePath);
            else
                JamAnimationPackBuilder.BuildAnimationShowcaseScene();
        }
        if (GUILayout.Button("Tüm Animasyon & Paketleri Yeniden Kur", GUILayout.Height(28f), GUILayout.Width(240f)))
        {
            JamAnimationPackBuilder.BuildAllAnimationsAndNewPacks();
            RefreshClips();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private void DrawPresetButton(string title, string desc, JamAnimationPackBuilder.StylePreset preset)
    {
        EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.LabelField(desc, EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.EndVertical();
        if (GUILayout.Button(activePreset == preset ? "Uygulandı ✓" : "Uygula", GUILayout.Width(96f), GUILayout.Height(34f)))
        {
            activePreset = preset;
            JamAnimationPackBuilder.ApplyStylePreset(preset);
            SceneView.RepaintAll();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawAnimLibraryTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        catFilter = (AnimCategory)GUILayout.Toolbar((int)catFilter, CategoryNames, GUILayout.Height(22f));
        if (GUILayout.Button("Yenile", GUILayout.Width(58f), GUILayout.Height(22f))) RefreshClips();
        EditorGUILayout.EndHorizontal();
        search = EditorGUILayout.TextField("Ara", search);

        // Live EditMode Pose Scrubber!
        if (previewClip != null && previewClip.Clip != null)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Canlı Önizleme: {previewClip.Name} ({previewClip.Length:F2} sn)", EditorStyles.boldLabel);
            GameObject target = Selection.activeGameObject;
            if (target == null)
            {
                EditorGUILayout.LabelField("Sahnede bir karakter veya hareketli prop seç; kaydırıcıyı oynatınca anlık pozu gör.", EditorStyles.miniLabel);
            }
            else
            {
                float next = EditorGUILayout.Slider($"Zaman ({previewNorm * previewClip.Length:F2} s) · {target.name}", previewNorm, 0f, 1f);
                if (!Mathf.Approximately(next, previewNorm))
                {
                    previewNorm = next;
                    previewClip.Clip.SampleAnimation(target, previewNorm * previewClip.Length);
                    SceneView.RepaintAll();
                }
            }
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndVertical();

        IEnumerable<ClipRow> filtered = clips;
        if (catFilter != AnimCategory.Tumu) filtered = filtered.Where(c => c.Category == catFilter);
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(c => c.Name.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

        foreach (ClipRow row in filtered)
        {
            EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
            EditorGUILayout.LabelField(row.Name, EditorStyles.boldLabel, GUILayout.Width(210f));
            JamStudioStyle.DrawBadge(row.Category.ToString(), JamStudioStyle.InfoColor);
            JamStudioStyle.DrawBadge($"{row.Length:F2} s", JamStudioStyle.InfoColor);
            JamStudioStyle.DrawBadge(row.Loop ? "Döngü" : "Tek Sefer", row.Loop ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Önizle", GUILayout.Width(60f)))
            {
                previewClip = row;
                previewNorm = 0.35f;
                if (Selection.activeGameObject != null)
                {
                    row.Clip.SampleAnimation(Selection.activeGameObject, previewNorm * row.Length);
                    SceneView.RepaintAll();
                }
            }
            if (GUILayout.Button("Seç", GUILayout.Width(44f)))
            {
                Selection.activeObject = row.Clip;
                EditorGUIUtility.PingObject(row.Clip);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawSpawnerTab()
    {
        JamStudioStyle.DrawSection("Rig'li Stilize Karakterler (12 Kemik + AC_AP_Karakter)");
        equipRifleOnSpawn = EditorGUILayout.ToggleLeft("Karakter sahneye çıkarken sağ eline (Weapon_R) tüfek tak", equipRifleOnSpawn);
        DrawSpawnGrid(JamAnimationPackBuilder.CharPrefabsFolder, attachRifle: true);

        JamStudioStyle.DrawSection("Hareketli Hero Mekanizmalar & Prop'lar (Otomatik Animator)");
        DrawSpawnGrid(JamAnimationPackBuilder.AnimPropPrefabsFolder, attachRifle: false);

        JamStudioStyle.DrawSection("Pack 9 — Yer İşaretleri, Dikeylik ve Hikâye Detayları");
        DrawSpawnGrid(JamAnimationPackBuilder.LandmarkPrefabsFolder, attachRifle: false);

        JamStudioStyle.DrawSection("Pack 10 — Yönlendirme & Tehlike Tabelaları (Duvara Sıfır Montaj)");
        DrawSpawnGrid(JamAnimationPackBuilder.SignPrefabsFolder, attachRifle: false);

        JamStudioStyle.DrawSection("Pack 11 — Geniş Mimari, Boss Arenası ve Avlu Parçaları");
        DrawSpawnGrid(JamAnimationPackBuilder.Pack11PrefabsFolder, attachRifle: false);

        JamStudioStyle.DrawSection("Pack 13 (P0) — Birebir Kütüphane İkizleri (Siper, Kasa, Merdiven, Zıplama)");
        DrawSpawnGrid(JamAnimationPackBuilder.Pack13PrefabsFolder, attachRifle: false);

        JamStudioStyle.DrawSection("Pack 14 (P1) — Oynanış, Düğme, Hedef Manken, Bilgi Panoları & Poligon");
        DrawSpawnGrid(JamAnimationPackBuilder.Pack14PrefabsFolder, attachRifle: false);
    }

    private void DrawSpawnGrid(string folder, bool attachRifle)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            EditorGUILayout.HelpBox("Henüz kurulmamış: 'Stil Şablonu' sekmesinden paketleri kur.", MessageType.Warning);
            return;
        }
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null)
            .OrderBy(p => p.name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        int cols = 2;
        for (int i = 0; i < prefabs.Count; i += cols)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < cols; c++)
            {
                if (i + c >= prefabs.Count) { GUILayout.FlexibleSpace(); continue; }
                GameObject pf = prefabs[i + c];
                if (GUILayout.Button($"+ {pf.name}", GUILayout.Height(26f)))
                    SpawnInScene(pf, attachRifle && equipRifleOnSpawn && pf.name.StartsWith("CHR_AP_"));
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void SpawnInScene(GameObject prefab, bool withRifle)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(go, "AssetPack Nesnesi Ekle");
        Vector3 pos = Vector3.zero;
        if (SceneView.lastActiveSceneView != null)
        {
            Vector3 pivot = SceneView.lastActiveSceneView.pivot;
            pos = new Vector3(Mathf.Round(pivot.x * 4f) * 0.25f, 0f, Mathf.Round(pivot.z * 4f) * 0.25f);
        }
        go.transform.position = pos;

        if (withRifle)
        {
            Transform socket = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Weapon_R");
            var rifle = AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAssetPackBuilder.PrefabsFolder}/04_DisMekan_Silah/AP_WPN_Tufek.prefab");
            if (socket != null && rifle != null)
            {
                var gun = (GameObject)PrefabUtility.InstantiatePrefab(rifle);
                gun.transform.SetParent(socket, false);
                gun.transform.localPosition = Vector3.zero;
                gun.transform.localRotation = Quaternion.identity;
                foreach (Collider col in gun.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
            }
        }
        Selection.activeGameObject = go;
        SceneView.FrameLastActiveSceneView();
    }
}
