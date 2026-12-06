using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// UI & Accessibility Director workbench for the jam's UI member:
/// - Tab 1: Palette UI theme & WCAG contrast check, Turkish glyph font scanner, HUD/Menu rebuild
/// - Tab 2: 1-click palette-styled UI screen templates (Credits, Controls, Note/Dialogue, Timer/Score) & widget spawner
/// - Tab 3: Active scene Canvas / EventSystem / TMP / RaycastTarget auditor
/// </summary>
public sealed class JamUiStudioWindow : EditorWindow
{
    private enum Tab { TemaFont, Sablonlar, Denetim }
    private static readonly string[] TabNames = { "Tema, Kontrast & Yazı Tipi", "Hazır Paneller & Bileşenler", "Arayüz Denetimi" };

    public const string TurkishTestChars = "çğıöşüÇĞİÖŞÜ";

    private Tab tab;
    private Vector2 scroll;

    // Tab 1: Fonts
    private readonly List<FontEntry> fonts = new List<FontEntry>();

    // Tab 2: Credits customization
    private string creditsTitle = "HADEBAMEYİ";
    private string creditsBody =
        "Takım Lideri & Altyapı: Halil\n" +
        "Oynanış & Kod: (Üye 2)\n" +
        "Ses & Müzik: (Üye 3)\n" +
        "Level Tasarımı: (Üye 4)\n" +
        "Görsel & Arayüz: (Üye 5)\n" +
        "Test & Tasarım Desteği: (Üye 6)\n\n" +
        "Unity 6 · Hadebameyi Jam Kiti";
    private string widgetLabel = "YENİ DÜĞME";

    // Tab 3: Audit
    private readonly List<UiIssue> issues = new List<UiIssue>();

    private sealed class FontEntry
    {
        public TMP_FontAsset Font;
        public string Path;
        public bool SupportsTurkish;
        public string MissingChars;
    }

    private sealed class UiIssue
    {
        public MessageType Severity;
        public string Category;
        public string Message;
        public UnityEngine.Object Target;
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Arayüz (UI) Stüdyosu", priority = 12)]
    [MenuItem("Tools/Hadebameyi/Arayüz/Arayüz (UI) Stüdyosu", priority = 20)]
    public static void Open()
    {
        var win = GetWindow<JamUiStudioWindow>("Arayüz (UI) Stüdyosu");
        win.minSize = new Vector2(620f, 540f);
    }

    private void OnEnable()
    {
        ScanFonts();
        RunUiAudit();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Arayüz (UI) Stüdyosu",
            "Palet kontrast kontrolü, Türkçe karakterli TMP yazı tipi tarayıcı, hazır jam ekranları ve sahne UI denetimi.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.TemaFont) ScanFonts();
            else if (tab == Tab.Denetim) RunUiAudit();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.TemaFont: DrawThemeAndFontTab(); break;
            case Tab.Sablonlar: DrawTemplatesTab(); break;
            case Tab.Denetim: DrawAuditTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: THEME & FONTS
    private void DrawThemeAndFontTab()
    {
        Palette p = Palette.Active;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Etkin Palet Arayüz Renkleri ve Okunabilirlik (WCAG 2.1)", EditorStyles.boldLabel);

        if (p == null)
        {
            EditorGUILayout.HelpBox("Etkin palet yok. Sanat Stüdyosu'ndan bir paleti etkin yap.", MessageType.Warning);
        }
        else
        {
            Color backdrop = new Color(0.18f, 0.2f, 0.22f, 1f);
            Color panelSolid = JamStudioStyle.CompositeOver(p.uiPanel, backdrop);

            DrawContrastRow("Yazı / Panel", p.uiText, panelSolid);
            DrawContrastRow("Vurgu / Panel", p.uiAccent, panelSolid);
            DrawContrastRow("Tehlike / Panel", p.uiDanger, panelSolid);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("UI_HUD Prefab'ını Yeniden Kur", GUILayout.Height(26f)))
            {
                JamKitHudBuilder.Build();
                Debug.Log("UI Stüdyosu: UI_HUD etkin palet ve yazı tipiyle yeniden kuruldu.");
            }
            if (GUILayout.Button("UI_Menus Prefab'ını Yeniden Kur", GUILayout.Height(26f)))
            {
                JamKitMenuBuilder.Build();
                Debug.Log("UI Stüdyosu: UI_Menus etkin palet ve yazı tipiyle yeniden kuruldu.");
            }
            EditorGUILayout.EndHorizontal();
            if (GUILayout.Button("Etkin Paleti Inspector'da Düzenle", GUILayout.Height(22f)))
                Selection.activeObject = p;
        }
        EditorGUILayout.EndVertical();

        JamStudioStyle.DrawSection("TMP Yazı Tipleri ve Türkçe Karakter Testi (" + TurkishTestChars + ")");
        EditorGUILayout.BeginHorizontal();
        TMP_FontAsset currentDefault = TMP_Settings.defaultFontAsset;
        EditorGUILayout.LabelField("Varsayılan TMP Yazı Tipi: " + (currentDefault != null ? currentDefault.name : "(YOK)"), EditorStyles.miniBoldLabel);
        if (GUILayout.Button("Tara", GUILayout.Width(60f))) ScanFonts();
        EditorGUILayout.EndHorizontal();

        foreach (FontEntry entry in fonts)
        {
            if (entry.Font == null) continue;
            bool isDefault = entry.Font == currentDefault;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            if (isDefault) JamStudioStyle.DrawBadge("VARSAYILAN", JamStudioStyle.InfoColor, 82f);
            else GUILayout.Space(86f);

            JamStudioStyle.DrawBadge(entry.SupportsTurkish ? "TR TAMAM" : "TR EKSİK",
                entry.SupportsTurkish ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor, 74f);

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(entry.Font.name, EditorStyles.boldLabel);
            string sub = entry.SupportsTurkish ? entry.Path : "Eksik harfler: " + entry.MissingChars;
            EditorGUILayout.LabelField(sub, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            if (GUILayout.Button("Sahneye Uygula", GUILayout.Width(105f)))
                ApplyFontToScene(entry.Font);
            if (GUILayout.Button("Seç", GUILayout.Width(42f)))
            {
                Selection.activeObject = entry.Font;
                EditorGUIUtility.PingObject(entry.Font);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawContrastRow(string label, Color fg, Color bg)
    {
        float ratio = JamStudioStyle.ContrastRatio(fg, bg);
        string grade = ratio >= 7f ? $"AAA ({ratio:0.0}:1)" : ratio >= 4.5f ? $"AA ({ratio:0.0}:1)" : $"DÜŞÜK ({ratio:0.0}:1)";
        Color badge = ratio >= 7f ? JamStudioStyle.OkColor : ratio >= 4.5f ? JamStudioStyle.InfoColor : JamStudioStyle.ErrorColor;

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(115f));
        Rect preview = GUILayoutUtility.GetRect(150f, 22f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(preview, bg);
        var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = fg;
        GUI.Label(preview, "Örnek Metin · ÇĞİÖŞÜ", style);
        JamStudioStyle.DrawBadge(grade, badge, 108f);
        EditorGUILayout.EndHorizontal();
    }

    private void ScanFonts()
    {
        fonts.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null) continue;
            string missing = FindMissingTurkishChars(font);
            fonts.Add(new FontEntry
            {
                Font = font,
                Path = path,
                SupportsTurkish = string.IsNullOrEmpty(missing),
                MissingChars = missing,
            });
        }
    }

    public static string FindMissingTurkishChars(TMP_FontAsset font)
    {
        if (font == null) return TurkishTestChars;
        var missing = new System.Text.StringBuilder();
        foreach (char ch in TurkishTestChars)
            if (!font.HasCharacter(ch, true, true)) missing.Append(ch);
        return missing.ToString();
    }

    private static void ApplyFontToScene(TMP_FontAsset font)
    {
        TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Undo.RecordObjects(texts, "Yazı tipini sahneye uygula");
        foreach (TMP_Text t in texts)
        {
            t.font = font;
            EditorUtility.SetDirty(t);
        }
        Debug.Log($"UI Stüdyosu: {texts.Length} TMP metninin yazı tipi '{font.name}' olarak güncellendi.");
    }

    // ------------------------------------------------------------------ TAB 2: TEMPLATES & WIDGETS
    private void DrawTemplatesTab()
    {
        JamStudioStyle.DrawSection("Hazır Ekran Şablonları (Sahneye Ekle veya _Game/UI Prefab'ı Yap)");

        // Credits card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("1. Krediler Paneli (UI_Krediler)", EditorStyles.boldLabel);
        creditsTitle = EditorGUILayout.TextField("Oyun Başlığı", creditsTitle);
        EditorGUILayout.LabelField("Ekip / Krediler Metni", EditorStyles.miniLabel);
        creditsBody = EditorGUILayout.TextArea(creditsBody, GUILayout.Height(76f));
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Ekle", GUILayout.Height(24f))) SpawnCreditsPanel(false);
        if (GUILayout.Button("Assets/_Game/UI/UI_Krediler.prefab Kaydet", GUILayout.Height(24f))) SpawnCreditsPanel(true);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Controls card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("2. Kontroller Kartı (UI_Kontroller)", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("JamKit tuş haritasını (Klavye/Fare + Gamepad) otomatik olarak palet renkli temiz bir karta yazar.", JamStudioStyle.MiniWrap);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Ekle", GUILayout.Height(24f))) SpawnControlsPanel(false);
        if (GUILayout.Button("Assets/_Game/UI/UI_Kontroller.prefab Kaydet", GUILayout.Height(24f))) SpawnControlsPanel(true);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Note / Lore card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("3. Not / Diyalog Okuma Paneli (UI_NotPaneli)", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Mektup, bilgisayar ekranı, görev brifingi veya diyalog satırları için hazır başlık + gövde + kapatma paneli.", JamStudioStyle.MiniWrap);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Ekle", GUILayout.Height(24f))) SpawnNotePanel(false);
        if (GUILayout.Button("Assets/_Game/UI/UI_NotPaneli.prefab Kaydet", GUILayout.Height(24f))) SpawnNotePanel(true);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Timer & Score HUD card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("4. Zamanlayıcı & Skor HUD Kartı (UI_SayacKarti)", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Sağ üst köşeye oturan, UI_HUD ile aynı görsel dilde geri sayım / puan kutusu.", JamStudioStyle.MiniWrap);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Ekle", GUILayout.Height(24f))) SpawnScoreTimerCard(false);
        if (GUILayout.Button("Assets/_Game/UI/UI_SayacKarti.prefab Kaydet", GUILayout.Height(24f))) SpawnScoreTimerCard(true);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Quick widget spawner
        JamStudioStyle.DrawSection("Seçili Canvas / Panel Altına Hızlı Bileşen Ekle");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        widgetLabel = EditorGUILayout.TextField("Etiket / Metin", widgetLabel);
        RectTransform targetParent = Selection.activeTransform as RectTransform;
        EditorGUILayout.LabelField(targetParent != null ? "Hedef: " + targetParent.name : "Hedef seçili değil → otomatik yeni Canvas oluşturulur.", EditorStyles.miniLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Palet Butonu", GUILayout.Height(24f))) SpawnStyledWidget(targetParent, "Button");
        if (GUILayout.Button("+ Başlık Metni", GUILayout.Height(24f))) SpawnStyledWidget(targetParent, "Heading");
        if (GUILayout.Button("+ Bilgi Kutusu", GUILayout.Height(24f))) SpawnStyledWidget(targetParent, "Panel");
        if (GUILayout.Button("+ Dikey Sütun", GUILayout.Height(24f))) SpawnStyledWidget(targetParent, "Column");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private static void ReadTheme(out Color text, out Color panel, out Color accent, out Color danger, out Sprite white, out TMP_FontAsset font)
    {
        JamKitUiSprites.Generate();
        Palette p = Palette.Active;
        text = p != null ? p.uiText : new Color(0.95f, 0.92f, 0.86f);
        panel = p != null ? p.uiPanel : new Color(0.1f, 0.14f, 0.16f, 0.88f);
        accent = p != null ? p.uiAccent : new Color(0.84f, 0.7f, 0.35f);
        danger = p != null ? p.uiDanger : new Color(0.85f, 0.3f, 0.25f);
        white = JamKitUiSprites.White;
        font = TMP_Settings.defaultFontAsset;
    }

    private static GameObject CreateOverlayCanvas(string name, int sortOrder)
    {
        var root = new GameObject(name, typeof(RectTransform));
        root.layer = 5;
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        return root;
    }

    private static void FinalizePanel(GameObject root, string prefabName, bool saveAsPrefab)
    {
        if (saveAsPrefab)
        {
            JamKitEditorUtil.EnsureFolder("Assets/_Game/UI");
            string path = $"Assets/_Game/UI/{prefabName}.prefab";
            try
            {
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                Selection.activeObject = saved;
                EditorGUIUtility.PingObject(saved);
                Debug.Log("UI Stüdyosu: prefab kaydedildi → " + path);
            }
            finally
            {
                DestroyImmediate(root);
            }
        }
        else
        {
            Undo.RegisterCreatedObjectUndo(root, "Arayüz paneli ekle");
            Selection.activeGameObject = root;
        }
    }

    private void SpawnCreditsPanel(bool saveAsPrefab)
    {
        ReadTheme(out Color text, out Color panel, out Color accent, out _, out Sprite white, out TMP_FontAsset font);
        GameObject root = CreateOverlayCanvas("UI_Krediler", 110);
        RectTransform dim = UiBuild.Stretch(root.transform, "ArkaPlan");
        UiBuild.Image(dim, white, UiBuild.WithAlpha(UiBuild.Darken(panel, 0.45f), 0.85f), true);

        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform card = UiBuild.Rect(dim, "Kart", c, c, c, Vector2.zero, new Vector2(960f, 640f));
        UiBuild.Image(card, white, panel, true);
        UiBuild.Image(UiBuild.Rect(card, "UstSerit", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 6f)), white, accent);
        UiBuild.Text(UiBuild.Rect(card, "Baslik", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(-60f, 70f)), font, creditsTitle, 52f, accent, TextAlignmentOptions.Center);
        UiBuild.Text(UiBuild.Rect(card, "Ekip", Vector2.zero, Vector2.one, c, new Vector2(0f, -20f), new Vector2(-96f, -220f)), font, creditsBody, 28f, text, TextAlignmentOptions.Center, false);
        UiBuild.Text(UiBuild.Rect(card, "AltBilgi", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(-60f, 36f)), font, "Oynadığınız için teşekkürler!", 22f, UiBuild.WithAlpha(text, 0.7f), TextAlignmentOptions.Center, false);
        FinalizePanel(root, "UI_Krediler", saveAsPrefab);
    }

    private static void SpawnControlsPanel(bool saveAsPrefab)
    {
        ReadTheme(out Color text, out Color panel, out Color accent, out _, out Sprite white, out TMP_FontAsset font);
        GameObject root = CreateOverlayCanvas("UI_Kontroller", 105);
        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform card = UiBuild.Rect(root.transform, "KontrolKarti", c, c, c, Vector2.zero, new Vector2(860f, 580f));
        UiBuild.Image(card, white, panel, true);
        UiBuild.Image(UiBuild.Rect(card, "SolSerit", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f)), white, accent);
        UiBuild.Text(UiBuild.Rect(card, "Baslik", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(-60f, 56f)), font, "KONTROLLER", 42f, accent, TextAlignmentOptions.Left);

        string controls =
            "WASD / Oklar          Yürü\n" +
            "Sol Shift             Koş\n" +
            "Space / C (Ctrl)      Zıpla / Çömel\n" +
            "E                     Etkileşim · Al · Bırak\n" +
            "Sol / Sağ Fare        Ateş (Fırlat) / Nişan\n" +
            "R / V / Q / F         Şarjör / Yakın Dövüş / Bomba / Fener\n" +
            "1–4 · Tekerlek        Silah Değiştir\n" +
            "Esc                   Duraklat";
        UiBuild.Text(UiBuild.Rect(card, "Liste", Vector2.zero, Vector2.one, c, new Vector2(0f, -24f), new Vector2(-72f, -130f)), font, controls, 26f, text, TextAlignmentOptions.TopLeft, false);
        FinalizePanel(root, "UI_Kontroller", saveAsPrefab);
    }

    private static void SpawnNotePanel(bool saveAsPrefab)
    {
        ReadTheme(out Color text, out Color panel, out Color accent, out _, out Sprite white, out TMP_FontAsset font);
        GameObject root = CreateOverlayCanvas("UI_NotPaneli", 90);
        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform card = UiBuild.Rect(root.transform, "NotKarti", c, c, c, Vector2.zero, new Vector2(780f, 520f));
        UiBuild.Image(card, white, panel, true);
        UiBuild.Image(UiBuild.Rect(card, "UstSerit", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f)), white, accent);
        UiBuild.Text(UiBuild.Rect(card, "Baslik", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-64f, 48f)), font, "GÜNLÜK KAYDI #01", 34f, accent, TextAlignmentOptions.Left);
        UiBuild.Text(UiBuild.Rect(card, "Govde", Vector2.zero, Vector2.one, c, new Vector2(0f, -10f), new Vector2(-64f, -160f)), font, "Not metni buraya gelecek. İpucu, şifre veya hikâye detayını burada paylaşabilirsin.", 26f, text, TextAlignmentOptions.TopLeft, false);
        UiBuild.Text(UiBuild.Rect(card, "KapatIpucu", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-64f, 34f)), font, "[E] veya [Esc]  Kapat", 20f, UiBuild.WithAlpha(text, 0.65f), TextAlignmentOptions.Right, false);
        FinalizePanel(root, "UI_NotPaneli", saveAsPrefab);
    }

    private static void SpawnScoreTimerCard(bool saveAsPrefab)
    {
        ReadTheme(out Color text, out Color panel, out Color accent, out _, out Sprite white, out TMP_FontAsset font);
        GameObject root = CreateOverlayCanvas("UI_SayacKarti", 15);
        RectTransform card = UiBuild.Rect(root.transform, "Sayac", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -40f), new Vector2(280f, 92f));
        UiBuild.Image(card, white, panel, false);
        UiBuild.Image(UiBuild.Rect(card, "Serit", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(6f, 0f)), white, accent);
        UiBuild.Text(UiBuild.Rect(card, "Baslik", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-12f, -8f), new Vector2(-36f, 24f)), font, "SÜRE / SKOR", 18f, accent, TextAlignmentOptions.Right);
        UiBuild.Text(UiBuild.Rect(card, "Deger", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-12f, -12f), new Vector2(-36f, -34f)), font, "02:00", 40f, text, TextAlignmentOptions.Right);
        FinalizePanel(root, "UI_SayacKarti", saveAsPrefab);
    }

    private void SpawnStyledWidget(RectTransform parent, string kind)
    {
        ReadTheme(out Color text, out Color panel, out Color accent, out _, out Sprite white, out TMP_FontAsset font);
        if (parent == null)
        {
            GameObject canvas = CreateOverlayCanvas("UI_OzelCanvas", 20);
            Undo.RegisterCreatedObjectUndo(canvas, "Canvas oluştur");
            parent = (RectTransform)canvas.transform;
        }
        Vector2 c = new Vector2(0.5f, 0.5f);
        RectTransform created;
        switch (kind)
        {
            case "Button":
                created = UiBuild.Rect(parent, "Dugme_" + JamStudioStyle.SanitizeAscii(widgetLabel, "Yeni"), c, c, c, Vector2.zero, new Vector2(360f, 58f));
                Image img = UiBuild.Image(created, white, panel, true);
                var btn = created.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                UiBuild.Image(UiBuild.Rect(created, "Serit", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 0f)), white, accent);
                UiBuild.Text(UiBuild.Stretch(created, "Yazi"), font, widgetLabel, 26f, text, TextAlignmentOptions.Center);
                break;
            case "Heading":
                created = UiBuild.Rect(parent, "Baslik", c, c, c, Vector2.zero, new Vector2(600f, 70f));
                UiBuild.Text(created, font, widgetLabel, 48f, accent, TextAlignmentOptions.Center);
                break;
            case "Column":
                created = UiBuild.Rect(parent, "Sutun", c, c, c, Vector2.zero, new Vector2(420f, 260f));
                var layout = created.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 12f;
                layout.childControlWidth = true;
                layout.childControlHeight = false;
                break;
            default:
                created = UiBuild.Rect(parent, "BilgiKutusu", c, c, c, Vector2.zero, new Vector2(460f, 140f));
                UiBuild.Image(created, white, panel, false);
                UiBuild.Text(UiBuild.Stretch(created, "Metin"), font, widgetLabel, 24f, text, TextAlignmentOptions.Center, false);
                break;
        }
        Undo.RegisterCreatedObjectUndo(created.gameObject, "UI bileşeni ekle");
        Selection.activeGameObject = created.gameObject;
    }

    // ------------------------------------------------------------------ TAB 3: UI AUDIT
    private void RunUiAudit()
    {
        issues.Clear();

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        EventSystem[] eventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        if (canvases.Length > 0 && eventSystems.Length == 0)
        {
            issues.Add(new UiIssue
            {
                Severity = MessageType.Error,
                Category = "EventSystem",
                Message = "Sahnede Canvas var ama EventSystem yok; menü düğmelerine tıklanamaz!",
            });
        }
        if (eventSystems.Length > 1)
        {
            issues.Add(new UiIssue
            {
                Severity = MessageType.Warning,
                Category = "EventSystem",
                Message = $"Sahnede {eventSystems.Length} adet EventSystem var; yalnız biri kalmalı.",
                Target = eventSystems[1].gameObject,
            });
        }
        foreach (EventSystem es in eventSystems)
        {
            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                issues.Add(new UiIssue
                {
                    Severity = MessageType.Error,
                    Category = "Girdi Modülü",
                    Message = $"'{es.name}' eski StandaloneInputModule kullanıyor! Bu projede yalnızca InputSystemUIInputModule çalışır.",
                    Target = es.gameObject,
                });
            }
        }

        foreach (Canvas canvas in canvases)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                issues.Add(new UiIssue
                {
                    Severity = MessageType.Warning,
                    Category = "Ölçekleme",
                    Message = $"'{canvas.name}' ScaleWithScreenSize (1920×1080) kullanmıyor; farklı ekranlarda taşma yapabilir.",
                    Target = canvas.gameObject,
                });
            }
        }

        foreach (TMP_Text tmp in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp.font == null)
            {
                issues.Add(new UiIssue
                {
                    Severity = MessageType.Error,
                    Category = "Eksik Font",
                    Message = $"'{tmp.name}' TMP metninde yazı tipi atanmamış.",
                    Target = tmp.gameObject,
                });
                continue;
            }
            if (!string.IsNullOrEmpty(tmp.text))
            {
                foreach (char ch in tmp.text)
                {
                    if (TurkishTestChars.IndexOf(ch) >= 0 && !tmp.font.HasCharacter(ch, true, true))
                    {
                        issues.Add(new UiIssue
                        {
                            Severity = MessageType.Warning,
                            Category = "Türkçe Harf",
                            Message = $"'{tmp.name}' içindeki '{ch}' harfi '{tmp.font.name}' yazı tipinde eksik (kare □ çıkabilir).",
                            Target = tmp.gameObject,
                        });
                        break;
                    }
                }
            }
            if (tmp.fontSize < 14f)
            {
                issues.Add(new UiIssue
                {
                    Severity = MessageType.Warning,
                    Category = "Okunabilirlik",
                    Message = $"'{tmp.name}' yazı boyutu çok küçük ({tmp.fontSize:0} pt). 1080p'de en az 18 pt önerilir.",
                    Target = tmp.gameObject,
                });
            }
        }
    }

    private void DrawAuditTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Aktif Sahne Arayüz Denetimi ({issues.Count} bulgu)", JamStudioStyle.SubHeader);
        if (GUILayout.Button("Yeniden Denetle", GUILayout.Width(130f))) RunUiAudit();
        EditorGUILayout.EndHorizontal();

        if (issues.Count == 0)
        {
            EditorGUILayout.HelpBox("Aktif sahnedeki tüm Canvas, EventSystem ve TMP yazı tipleri sağlıklı görünüyor!", MessageType.Info);
            return;
        }

        foreach (UiIssue issue in issues)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            Color col = issue.Severity == MessageType.Error ? JamStudioStyle.ErrorColor : JamStudioStyle.WarnColor;
            JamStudioStyle.DrawBadge(issue.Category, col, 102f);
            EditorGUILayout.LabelField(issue.Message, JamStudioStyle.Wrap);
            if (issue.Target != null && GUILayout.Button("Seç", GUILayout.Width(44f)))
            {
                Selection.activeObject = issue.Target;
                EditorGUIUtility.PingObject(issue.Target);
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
