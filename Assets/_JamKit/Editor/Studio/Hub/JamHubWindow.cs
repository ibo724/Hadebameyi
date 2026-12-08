using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central Jam Hub & QA workbench (A21, A4, A18, A20):
/// - Tab 1: Project health pulse, 6 role quick-launch cards, persisted "Theme Arrived (First 2h)" checklist
/// - Tab 2: Active Scene Validator (A4) with Auto-Fix buttons & Markdown report export
/// - Tab 3: Interactive Bug Board parsing Documents/Jam/Hata_Listesi.md with inline screenshots & XYZ teleport
/// - Tab 4: Itch.io Media Capture (A20) & _Game Import Auditor (A18)
/// </summary>
public sealed class JamHubWindow : EditorWindow
{
    private enum Tab { Merkez, Dogrulama, HataPanosu, MedyaImport }
    private static readonly string[] TabNames = { "Jam Merkezi (A21)", "Sahne Doğrulayıcı (A4)", "Hata Panosu (QA)", "Medya & Import" };

    private const string ChecklistPrefPrefix = "Hadebameyi.JamHub.Check.";
    private static readonly (string id, string role, string text)[] FirstTwoHourSteps =
    {
        ("idea", "Herkes", "0:00–0:30 · Tek cümlelik oyun fikri ve mekanik paketi seçildi."),
        ("art", "Görsel/UI", "0:30–0:45 · Tema paleti (PAL_) klonlandı, Sanat Kılavuzu üretildi, HUD/Menüler senkronlandı."),
        ("level", "Level", "0:30–0:45 · Yeni level sahnesi açıldı, kütüphane parçalarıyla kaba yerleşim kuruldu."),
        ("audio", "Ses", "0:30–0:45 · Tema ses listesi çıkarıldı, ilk yer tutucu Cue'lar değişmeye başladı."),
        ("loop", "Herkes", "1:30–2:00 · Başla → Hedef → Kazan/Kaybet → Yeniden ilk oynanabilir döngü test edildi."),
        ("build", "Lider/QA", "2:00 · İlk Windows build alındı, F8 hata bildirimi ile test kaydı açıldı."),
    };

    private Tab tab;
    private Vector2 scroll;

    // Tab 2: Validator
    private bool includeLdRules = true;
    private bool includeCombatLdRules = true;
    private JamSceneValidator.Report validationReport;

    // Tab 3: Bug Board
    private List<JamBugBoard.BugRow> bugs = new List<JamBugBoard.BugRow>();
    private int bugStatusFilter; // 0: all, 1: Açık, 2: İnceleniyor, 3: Çözüldü
    private static readonly string[] BugFilterNames = { "Tümü", "Açık", "İnceleniyor", "Çözüldü" };
    private string quickBugText = "";
    private int quickBugSeverity = 1;
    private Texture2D bugPreviewTex;
    private string bugPreviewPath = "";

    // Tab 4: Media & Import
    private string itchTitle = "Hadebameyi";
    private string itchPitch = "";
    private string itchTeam = "Halil (Takım Lideri) · Game Dev · Ses & Müzik · Level Design · Görsel & UI · QA";
    private string generatedItchText = "";
    private List<JamImportAuditor.Item> importIssues = new List<JamImportAuditor.Item>();

    [MenuItem("Tools/Hadebameyi/Jam Merkezi (Tüm Araçlar)", priority = 1)]
    public static void OpenHub() => OpenTab(Tab.Merkez);

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Sahne Doğrulayıcı ve QA", priority = 14)]
    [MenuItem("Tools/Hadebameyi/Level/Sahneyi Doğrula (A4)", priority = 25)]
    public static void OpenValidator() => OpenTab(Tab.Dogrulama);

    private static void OpenTab(Tab initial)
    {
        var win = GetWindow<JamHubWindow>("Jam Merkezi");
        win.minSize = new Vector2(680f, 580f);
        win.tab = initial;
        if (initial == Tab.Dogrulama) win.RunValidation();
        else if (initial == Tab.HataPanosu) win.LoadBugs();
        else if (initial == Tab.MedyaImport) win.ScanImports();
        win.Show();
    }

    private void OnEnable()
    {
        LoadBugs();
        RunValidation();
    }

    private void OnDisable()
    {
        if (bugPreviewTex != null) DestroyImmediate(bugPreviewTex);
        bugPreviewTex = null;
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Hadebameyi Jam Merkezi",
            "6 kişilik ekip için tüm stüdyolar, ilk 2 saat kontrol listesi, sahne doğrulama (A4), hata panosu ve itch.io teslim kiti.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.Dogrulama) RunValidation();
            else if (tab == Tab.HataPanosu) LoadBugs();
            else if (tab == Tab.MedyaImport) ScanImports();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.Merkez: DrawHubTab(); break;
            case Tab.Dogrulama: DrawValidatorTab(); break;
            case Tab.HataPanosu: DrawBugBoardTab(); break;
            case Tab.MedyaImport: DrawMediaAndImportTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: JAM HUB (A21)
    private void DrawHubTab()
    {
        // Project pulse bar
        Scene activeScene = SceneManager.GetActiveScene();
        Palette activePalette = Palette.Active;
        string[] gameScenes = JamKitBuildScenes.GameScenePaths();
        int openBugs = bugs.Count(b => !b.IsEmptyPlaceholder && !string.Equals(b.Status, "Çözüldü", StringComparison.OrdinalIgnoreCase));

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Proje Nabzı", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge($"Sahne: {(string.IsNullOrEmpty(activeScene.name) ? "(Adsız)" : activeScene.name)}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Palet: {(activePalette != null ? activePalette.name : "YOK!")}", activePalette != null ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);
        JamStudioStyle.DrawBadge($"_Game Sahne: {gameScenes.Length}", gameScenes.Length > 0 ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
        JamStudioStyle.DrawBadge($"Açık Hata: {openBugs}", openBugs == 0 ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Vitrin'i Aç", GUILayout.Height(26f))) EditorApplication.ExecuteMenuItem("Tools/Hadebameyi/Vitrin/Vitrin sahnesini aç");
        if (GUILayout.Button("Yeni Level Sahnesi", GUILayout.Height(26f))) EditorApplication.ExecuteMenuItem("Tools/Hadebameyi/Yeni level sahnesi");
        if (GUILayout.Button("Hızlı Yerleştirme Paleti (A2)", GUILayout.Height(26f))) JamAssetPaletteWindow.Open();
        if (GUILayout.Button("Windows Build (Yayın)", GUILayout.Height(26f))) JamKitBuild.BuildWindowsMenu();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("AssetPack Katalog Sahnesi", GUILayout.Height(24f)))
        {
            if (File.Exists(Path.Combine(JamStudioStyle.ProjectRoot, JamAssetPackBuilder.CatalogScenePath)))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(JamAssetPackBuilder.CatalogScenePath);
            else
                JamAssetPackBuilder.BuildCatalogScene();
        }
        if (GUILayout.Button("Animasyon & Stil Stüdyosu (62 Klip)", GUILayout.Height(24f)))
            JamAnimationStudioWindow.Open();
        if (GUILayout.Button("Etkin Paleti AssetPack'e Uygula", GUILayout.Height(24f), GUILayout.Width(195f)))
            JamAnimationPackBuilder.ApplyStylePreset(JamAnimationPackBuilder.StylePreset.MaketCizgiKlasik);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // 6 Role Launcher Cards
        JamStudioStyle.DrawSection("Rolünü Seç — Kendi Stüdyonu Aç");

        EditorGUILayout.BeginHorizontal();
        DrawRoleCard("Ses ve Müzik", "Ses Bankası, A6 Toplu WAV İşleyici, Müzik Senkron, Yüzey Testi",
            ("Ses Stüdyosu", () => JamAudioStudioWindow.Open()),
            ("SFX Lab (A5)", () => SfxLabWindow.Open()));
        DrawRoleCard("Görsel ve Sanat", "Palet & Greybox→Sanat (A3), Doku (A9), Model (A10), Prop (A11), Işık (G1)",
            ("Sanat Stüdyosu", () => JamArtStudioWindow.Open()),
            ("Prop Atölyesi", () => JamPropWorkshopWindow.Open()));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawRoleCard("Arayüz (UI) & Metin", "WCAG Kontrast, Türkçe Yazı Tipi, Hazır Ekranlar, Düşman Replik & Kopya",
            ("UI Stüdyosu", () => JamUiStudioWindow.Open()),
            ("Metin & Bark", () => JamNarrativeStudioWindow.Open()));
        DrawRoleCard("Game Dev & Işık", "Silah TTK Matrisi, Silah ve Vuruş Atölyesi, Düşman Sihirbazı, Bulmaca Kurucu, G1 Işık Mikseri",
            ("Oynanış Stüdyosu", () => JamDesignStudioWindow.Open()),
            ("Silah Atölyesi", () => WeaponWorkshopWindow.Open()),
            ("Işık & Atmosfer", () => JamLightingStudioWindow.Open()));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawRoleCard("Level Designer", "LD Ders & Denetim Penceresi, Prefab Paleti (A2), Sahne Doğrulayıcı (A4)",
            ("Yerleştirme Paleti", () => JamAssetPaletteWindow.Open()),
            ("LD Ders Penceresi", () => EditorApplication.ExecuteMenuItem("Tools/Level Design/Ders Penceresi")));
        DrawRoleCard("Çaylak / Akademi / QA", "5 Dal Canlı Ders & Sözlük, Oyun Testi Masası, Hata Panosu",
            ("Jam Akademisi", () => JamAcademyWindow.Open()),
            ("Oyun Testi Masası", () => JamPlaytestBenchWindow.Open()));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawRoleCard("Oyun Hissi & VFX (A12)", "Feedback Tarifleri, Canlı VFX/Decal Testi, Ortam Tozu, Ease Eğrileri",
            ("His & VFX Stüdyosu", () => JamFeelVfxStudioWindow.Open()),
            ("Işık & Atmosfer", () => JamLightingStudioWindow.Open()));
        DrawRoleCard("Performans & Build (WebGL)", "Üçgen/Gölge Röntgeni, Statik Batching, Boyut Bütçesi, Yayın Kontrolü",
            ("Performans Doktoru", () => JamPerformanceDoctorWindow.Open()),
            ("Hata Panosu", () => { tab = Tab.HataPanosu; LoadBugs(); }));
        EditorGUILayout.EndHorizontal();

        // Theme Arrived interactive checklist
        JamStudioStyle.DrawSection("\"Tema Geldi\" — İlk 2 Saat Kontrol Listesi");
        int done = FirstTwoHourSteps.Count(s => EditorPrefs.GetBool(ChecklistPrefPrefix + s.id, false));
        JamStudioStyle.DrawProgressBar($"İlk 2 saat ilerlemesi: {done} / {FirstTwoHourSteps.Length}", (float)done / FirstTwoHourSteps.Length, JamStudioStyle.OkColor);

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        foreach ((string id, string role, string text) in FirstTwoHourSteps)
        {
            string key = ChecklistPrefPrefix + id;
            bool ticked = EditorPrefs.GetBool(key, false);
            EditorGUILayout.BeginHorizontal();
            bool nextVal = EditorGUILayout.ToggleLeft($"[{role}]  {text}", ticked);
            if (nextVal != ticked) EditorPrefs.SetBool(key, nextVal);
            EditorGUILayout.EndHorizontal();
        }
        if (done > 0 && GUILayout.Button("Listeyi Sıfırla", GUILayout.Width(110f)))
        {
            foreach ((string id, _, _) in FirstTwoHourSteps) EditorPrefs.DeleteKey(ChecklistPrefPrefix + id);
        }
        EditorGUILayout.EndVertical();
    }

    private static void DrawRoleCard(string title, string desc, params (string label, Action action)[] buttons)
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField(title, JamStudioStyle.SubHeader);
        EditorGUILayout.LabelField(desc, JamStudioStyle.MiniWrap, GUILayout.MinHeight(28f));
        EditorGUILayout.BeginHorizontal();
        foreach ((string label, Action action) in buttons)
            if (GUILayout.Button(label, GUILayout.Height(24f))) action?.Invoke();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    // ------------------------------------------------------------------ TAB 2: SCENE VALIDATOR (A4)
    private void RunValidation()
    {
        validationReport = JamSceneValidator.ValidateActiveScene(includeLdRules, includeCombatLdRules);
    }

    private void DrawValidatorTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        includeLdRules = EditorGUILayout.ToggleLeft("LD kurallarını dahil et", includeLdRules, GUILayout.Width(160f));
        using (new EditorGUI.DisabledScope(!includeLdRules))
            includeCombatLdRules = EditorGUILayout.ToggleLeft("Çatışma / siper LD kuralları", includeCombatLdRules, GUILayout.Width(185f));
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Aktif Sahneyi Doğrula", GUILayout.Height(24f), GUILayout.Width(160f)))
            RunValidation();
        if (validationReport != null && GUILayout.Button("Rapor (.md) Yaz", GUILayout.Height(24f), GUILayout.Width(115f)))
        {
            string path = JamSceneValidator.ExportReport(validationReport);
            Debug.Log("Sahne raporu kaydedildi: " + path);
            EditorUtility.RevealInFinder(path);
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        if (validationReport == null) return;

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Sahne: {validationReport.SceneName}", JamStudioStyle.SubHeader);
        JamStudioStyle.DrawBadge($"{validationReport.ErrorCount} Hata", validationReport.ErrorCount > 0 ? JamStudioStyle.ErrorColor : JamStudioStyle.OkColor, 68f);
        JamStudioStyle.DrawBadge($"{validationReport.WarningCount} Uyarı", validationReport.WarningCount > 0 ? JamStudioStyle.WarnColor : JamStudioStyle.OkColor, 74f);
        JamStudioStyle.DrawBadge($"{validationReport.InfoCount} Bilgi", JamStudioStyle.InfoColor, 68f);
        EditorGUILayout.EndHorizontal();

        if (validationReport.Findings.Count == 0)
        {
            EditorGUILayout.HelpBox("Sahne tertemiz! Hiç hata veya uyarı bulunmadı.", MessageType.Info);
            return;
        }

        foreach (JamSceneValidator.Finding f in validationReport.Findings)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            Color col = f.Level == JamSceneValidator.Severity.Error ? JamStudioStyle.ErrorColor
                : f.Level == JamSceneValidator.Severity.Warning ? JamStudioStyle.WarnColor : JamStudioStyle.InfoColor;
            JamStudioStyle.DrawBadge(f.Category, col, 128f);
            EditorGUILayout.LabelField(f.Message, JamStudioStyle.Wrap);
            if (f.FixAction != null && GUILayout.Button(f.FixLabel ?? "Düzelt", GUILayout.Width(118f)))
            {
                f.FixAction();
                RunValidation();
                GUIUtility.ExitGUI();
            }
            if (f.Target != null && GUILayout.Button("Seç", GUILayout.Width(42f)))
            {
                Selection.activeObject = f.Target;
                EditorGUIUtility.PingObject(f.Target);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    // ------------------------------------------------------------------ TAB 3: BUG BOARD (QA)
    private void LoadBugs()
    {
        bugs = JamBugBoard.LoadFromDisk();
    }

    private void DrawBugBoardTab()
    {
        EditorGUILayout.BeginHorizontal();
        bugStatusFilter = GUILayout.Toolbar(bugStatusFilter, BugFilterNames, GUILayout.Height(22f));
        if (GUILayout.Button("Yenile", GUILayout.Width(64f))) LoadBugs();
        if (GUILayout.Button("Değişiklikleri Kaydet", GUILayout.Width(145f)))
        {
            JamBugBoard.SaveToDisk(bugs);
            Debug.Log("Hata Panosu: Documents/Jam/Hata_Listesi.md kaydedildi.");
        }
        EditorGUILayout.EndHorizontal();

        // Quick Add Bug from Editor
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Editörden Hızlı Hata Ekle (Documents/Jam/Hata_Listesi.md)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        quickBugText = EditorGUILayout.TextField(quickBugText);
        quickBugSeverity = EditorGUILayout.Popup(quickBugSeverity, JamBugBoard.Severities, GUILayout.Width(80f));
        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(quickBugText)))
        {
            if (GUILayout.Button("+ Ekle", GUILayout.Width(65f))) AddQuickBug();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        if (bugPreviewTex != null)
        {
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Ekran Görüntüsü Önizleme: " + Path.GetFileName(bugPreviewPath), EditorStyles.miniBoldLabel);
            if (GUILayout.Button("Kapat", GUILayout.Width(56f)))
            {
                DestroyImmediate(bugPreviewTex);
                bugPreviewTex = null;
                bugPreviewPath = "";
            }
            EditorGUILayout.EndHorizontal();
            Rect r = GUILayoutUtility.GetRect(320f, 180f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(r, bugPreviewTex, ScaleMode.ScaleToFit, false);
            EditorGUILayout.EndVertical();
        }

        int shown = 0;
        foreach (JamBugBoard.BugRow row in bugs)
        {
            if (row.IsEmptyPlaceholder) continue;
            if (bugStatusFilter == 1 && !string.Equals(row.Status, "Açık", StringComparison.OrdinalIgnoreCase)) continue;
            if (bugStatusFilter == 2 && !string.Equals(row.Status, "İnceleniyor", StringComparison.OrdinalIgnoreCase)) continue;
            if (bugStatusFilter == 3 && !string.Equals(row.Status, "Çözüldü", StringComparison.OrdinalIgnoreCase)) continue;

            shown++;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            Color sevCol = row.Severity == "Yüksek" ? JamStudioStyle.ErrorColor : row.Severity == "Düşük" ? JamStudioStyle.InfoColor : JamStudioStyle.WarnColor;
            JamStudioStyle.DrawBadge($"#{row.Number} · {row.Severity}", sevCol, 86f);
            EditorGUILayout.LabelField($"{row.Place}  ·  {row.Reporter}  ({row.Date})", EditorStyles.miniBoldLabel);

            if (JamBugBoard.TryParsePlace(row.Place, out _, out Vector3 pos))
            {
                if (GUILayout.Button("Konuma Git", GUILayout.Width(82f)))
                    JamStudioStyle.FocusScenePosition(pos, 5f);
            }
            string shot = row.ExtractScreenshotRelativePath();
            if (!string.IsNullOrEmpty(shot) && GUILayout.Button("Görsel", GUILayout.Width(54f)))
                ShowBugScreenshot(shot);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(row.Description.Replace("<br>", "\n"), JamStudioStyle.Wrap);

            EditorGUILayout.BeginHorizontal();
            int sevIdx = Mathf.Max(0, Array.IndexOf(JamBugBoard.Severities, row.Severity));
            sevIdx = EditorGUILayout.Popup("Önem", sevIdx, JamBugBoard.Severities, GUILayout.Width(170f));
            row.Severity = JamBugBoard.Severities[sevIdx];

            row.Owner = EditorGUILayout.TextField("Sorumlu", row.Owner, GUILayout.Width(200f));

            int stIdx = Mathf.Max(0, Array.IndexOf(JamBugBoard.Statuses, row.Status));
            stIdx = EditorGUILayout.Popup("Durum", stIdx, JamBugBoard.Statuses, GUILayout.Width(190f));
            row.Status = JamBugBoard.Statuses[stIdx];
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }
        if (shown == 0) EditorGUILayout.HelpBox("Bu filtrede kayıtlı hata yok. Oyun içinde F8 ile ya da yukarıdan yeni hata ekleyebilirsin.", MessageType.Info);
    }

    private void AddQuickBug()
    {
        Scene s = SceneManager.GetActiveScene();
        Vector3 p = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        int next = bugs.Count == 0 ? 1 : bugs.Max(b => b.Number) + 1;
        bugs.RemoveAll(b => b.IsEmptyPlaceholder);
        bugs.Add(new JamBugBoard.BugRow
        {
            Number = next,
            Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            Reporter = Environment.UserName,
            Place = $"{s.name} ({p.x:0.#}; {p.y:0.#}; {p.z:0.#})",
            Description = quickBugText.Trim(),
            Severity = JamBugBoard.Severities[quickBugSeverity],
            Status = "Açık",
        });
        quickBugText = "";
        JamBugBoard.SaveToDisk(bugs);
        Debug.Log("Hata Panosu: yeni hata kaydedildi (#" + next + ").");
    }

    private void ShowBugScreenshot(string relativeToJamFolder)
    {
        string full = Path.Combine(JamStudioStyle.ProjectRoot, "Documents", "Jam", relativeToJamFolder);
        if (!File.Exists(full))
        {
            Debug.LogWarning("Hata ekran görüntüsü bulunamadı: " + full);
            return;
        }
        byte[] bytes = File.ReadAllBytes(full);
        if (bugPreviewTex != null) DestroyImmediate(bugPreviewTex);
        bugPreviewTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        bugPreviewTex.LoadImage(bytes);
        bugPreviewPath = full;
    }

    // ------------------------------------------------------------------ TAB 4: MEDIA & IMPORT (A20 + A18)
    private void ScanImports()
    {
        importIssues = JamImportAuditor.ScanGameAssets();
    }

    private void DrawMediaAndImportTab()
    {
        JamStudioStyle.DrawSection("Yüksek Çözünürlüklü Ekran Görüntüsü ve İtch.io Kapağı (A20)");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Edit Mode'da bile çalışır; çıktılar git'i şişirmeden Logs/Captures/Itch/ altına kaydedilir.", JamStudioStyle.MiniWrap);

        Camera sceneCam = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : null;
        Camera gameCam = Camera.main;

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(sceneCam == null))
        {
            if (GUILayout.Button("Scene Kamerası · İtch Kapak (630×500)", GUILayout.Height(26f)))
                CaptureAndReveal(sceneCam, 630, 500, "ItchKapak");
            if (GUILayout.Button("Scene Kamerası · 1080p", GUILayout.Height(26f)))
                CaptureAndReveal(sceneCam, 1920, 1080, "Ekran1080p");
            if (GUILayout.Button("Scene Kamerası · 4K", GUILayout.Height(26f)))
                CaptureAndReveal(sceneCam, 3840, 2160, "Ekran4K");
        }
        EditorGUILayout.EndHorizontal();

        using (new EditorGUI.DisabledScope(gameCam == null))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Ana Kamera (Main) · İtch Kapak (630×500)", GUILayout.Height(24f)))
                CaptureAndReveal(gameCam, 630, 500, "OyunKapak");
            if (GUILayout.Button("Ana Kamera (Main) · 1080p", GUILayout.Height(24f)))
                CaptureAndReveal(gameCam, 1920, 1080, "Oyun1080p");
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Itch description generator
        JamStudioStyle.DrawSection("İtch.io Sayfa Açıklaması Üretici");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        itchTitle = EditorGUILayout.TextField("Oyun Adı", itchTitle);
        itchPitch = EditorGUILayout.TextField("Kısa Tanıtım", itchPitch);
        itchTeam = EditorGUILayout.TextField("Ekip Satırı", itchTeam);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Metni Üret", GUILayout.Height(24f)))
            generatedItchText = JamMediaCapture.BuildItchDescription(itchTitle, itchPitch, itchTeam);
        using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(generatedItchText)))
        {
            if (GUILayout.Button("Panoya Kopyala", GUILayout.Height(24f), GUILayout.Width(130f)))
            {
                EditorGUIUtility.systemCopyBuffer = generatedItchText;
                Debug.Log("İtch.io açıklama metni panoya kopyalandı.");
            }
        }
        EditorGUILayout.EndHorizontal();
        if (!string.IsNullOrEmpty(generatedItchText))
            generatedItchText = EditorGUILayout.TextArea(generatedItchText, GUILayout.Height(120f));
        EditorGUILayout.EndVertical();

        // Import Auditor (A18)
        JamStudioStyle.DrawSection($"_Game İçe Aktarma ve Adlandırma Denetimi (A18) — {importIssues.Count} bulgu");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(100f))) ScanImports();
        if (GUILayout.Button("Önerilen Jam Import Ayarlarını _Game'e Uygula", GUILayout.Height(24f)))
        {
            int n = JamImportAuditor.ApplyRecommendedGameImports();
            ScanImports();
            Debug.Log($"Import Denetleyici: {n} varlığın import ayarları optimize edildi.");
        }
        EditorGUILayout.EndHorizontal();

        if (importIssues.Count == 0)
        {
            EditorGUILayout.HelpBox("Assets/_Game içindeki ses, doku ve model dosyalarının import ve adlandırması temiz.", MessageType.Info);
        }
        else
        {
            foreach (JamImportAuditor.Item item in importIssues)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                JamStudioStyle.DrawBadge(item.Kind, JamStudioStyle.WarnColor, 95f);
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(Path.GetFileName(item.Path), EditorStyles.boldLabel);
                EditorGUILayout.LabelField(item.Issue, EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();
                if (item.Asset != null && GUILayout.Button("Seç", GUILayout.Width(42f))) Selection.activeObject = item.Asset;
                EditorGUILayout.EndHorizontal();
            }
        }
    }

    private static void CaptureAndReveal(Camera cam, int w, int h, string label)
    {
        string path = JamMediaCapture.CaptureCamera(cam, w, h, label);
        if (!string.IsNullOrEmpty(path))
        {
            Debug.Log($"Medya Yakalama: {w}×{h} PNG kaydedildi → {path}");
            EditorUtility.RevealInFinder(path);
        }
    }
}
