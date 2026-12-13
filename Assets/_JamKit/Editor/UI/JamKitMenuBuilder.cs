using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Bakes the UI_Menus prefab (title, pause, settings, end, fade) from code with palette colours.</summary>
public static class JamKitMenuBuilder
{
    public const string PrefabPath = "Assets/_JamKit/Prefabs/UI/UI_Menus.prefab";

    private static Color text, panel, accent, danger, dim;
    private static Sprite white;
    private static TMP_FontAsset font;

    [MenuItem("Tools/Hadebameyi/Arayüz/Menü prefab'ını yeniden kur")]
    public static void Build()
    {
        JamKitUiSprites.Generate();
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Prefabs/UI");
        GameObject root = Create();
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

    private static GameObject Create()
    {
        Palette palette = Palette.Active;
        text = palette != null ? palette.uiText : new Color(0.95f, 0.92f, 0.86f);
        panel = palette != null ? palette.uiPanel : new Color(0.1f, 0.14f, 0.16f, 0.85f);
        accent = palette != null ? palette.uiAccent : new Color(0.84f, 0.7f, 0.35f);
        danger = palette != null ? palette.uiDanger : new Color(0.85f, 0.3f, 0.25f);
        // Dark enough that the summary lines stay readable over a bright level or an enemy right in view.
        dim = UiBuild.WithAlpha(UiBuild.Darken(panel, 0.5f), 0.82f);
        white = JamKitUiSprites.White;
        font = TMP_Settings.defaultFontAsset;

        var root = new GameObject("UI_Menus", typeof(RectTransform));
        root.layer = 5;
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        var menu = root.AddComponent<MenuController>();
        menu.winColor = accent;
        menu.loseColor = danger;
        menu.clickSound = JamKitAudioSetup.Cue("Isabet");
        Transform t = root.transform;
        Vector2 c = new Vector2(0.5f, 0.5f);

        // Title: game name at ~60 % height with the pulsing prompt under it on the same dark strip (a bright
        // level behind would swallow the prompt), three buttons. The live level is the backdrop.
        menu.titlePanel = Panel(t, "Baslik", false);
        UiBuild.Image(UiBuild.Rect(menu.titlePanel.transform, "Serit", new Vector2(0f, 0.6f), new Vector2(1f, 0.6f), c, Vector2.zero, new Vector2(0f, 200f)), white, UiBuild.WithAlpha(UiBuild.Darken(panel, 0.6f), 0.65f));
        menu.titleName = UiBuild.Text(UiBuild.Rect(menu.titlePanel.transform, "Ad", new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), c, new Vector2(0f, 18f), new Vector2(1400f, 160f)), font, "HADEBAMEYİ", 120f, accent, TextAlignmentOptions.Center);
        menu.titleName.characterSpacing = 12f;
        menu.titlePrompt = UiBuild.Text(UiBuild.Rect(menu.titlePanel.transform, "Istem", new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), c, new Vector2(0f, -74f), new Vector2(900f, 40f)), font, "", 24f, UiBuild.WithAlpha(text, 0.7f), TextAlignmentOptions.Center);
        RectTransform titleButtons = Column(menu.titlePanel.transform, new Vector2(0.5f, 0.3f));
        menu.titleFirst = Button(titleButtons, "BAŞLA", menu.OnStart);
        Button(titleButtons, "AYARLAR", menu.OnSettings);
        Button(titleButtons, "ÇIKIŞ", menu.OnQuit);

        // Pause.
        menu.pausePanel = Panel(t, "Duraklat", true);
        Heading(menu.pausePanel.transform, "DURAKLATILDI", text);
        // A game mode may describe the run here (MenuController.PauseSummary); empty otherwise.
        menu.pauseInfo = UiBuild.Text(UiBuild.Rect(menu.pausePanel.transform, "Bilgi", new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.69f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1300f, 210f)), font, "", 24f, UiBuild.WithAlpha(text, 0.8f), TextAlignmentOptions.Top);
        RectTransform pauseButtons = Column(menu.pausePanel.transform, new Vector2(0.5f, 0.45f));
        menu.pauseFirst = Button(pauseButtons, "DEVAM ET", menu.OnResume);
        Button(pauseButtons, "YENİDEN BAŞLAT", menu.OnRestart);
        Button(pauseButtons, "AYARLAR", menu.OnSettings);
        Button(pauseButtons, "ANA MENÜ", menu.OnMainMenu);
        Button(pauseButtons, "OYUNDAN ÇIK", menu.OnQuit);

        // Settings.
        menu.settingsPanel = Panel(t, "Ayarlar", true);
        Heading(menu.settingsPanel.transform, "AYARLAR", text);
        // Two columns: game and controls on the left, sound and crosshair on the right.
        RectTransform rows = Column(menu.settingsPanel.transform, new Vector2(0.31f, 0.66f), 600f, 10f);
        SectionTitle(rows, "OYUN VE KONTROL");
        menu.sensitivity = Slider(rows, "Fare hassasiyeti", 0.02f, 0.4f);
        menu.settingsFirst = menu.sensitivity;
        menu.fieldOfView = Slider(rows, "Görüş açısı", 60f, 100f);
        menu.difficulty = Slider(rows, "Zorluk", 0f, 2f);
        menu.difficulty.wholeNumbers = true;
        menu.invertY = Toggle(rows, "Fareyi ters çevir (Y)");
        menu.cameraShake = Toggle(rows, "Kamera sarsıntısı");
        menu.fullscreen = Toggle(rows, "Tam ekran");
        RectTransform right = Column(menu.settingsPanel.transform, new Vector2(0.69f, 0.66f), 600f, 10f);
        SectionTitle(right, "SES");
        menu.masterVolume = Slider(right, "Ana ses", 0f, 1f);
        menu.musicVolume = Slider(right, "Müzik", 0f, 1f);
        menu.sfxVolume = Slider(right, "Efektler", 0f, 1f);
        menu.mute = Toggle(right, "Sesi kapat");
        SectionTitle(right, "NİŞANGAH");
        menu.crosshairStyle = Slider(right, "Nişangah", 0f, GameSettings.CrosshairStyleNames.Length - 1);
        menu.crosshairStyle.wholeNumbers = true;
        menu.crosshairColor = Slider(right, "Renk", 0f, GameSettings.CrosshairColorNames.Length - 1);
        menu.crosshairColor.wholeNumbers = true;
        menu.crosshairSize = Slider(right, "Boyut", 0.6f, 1.8f);
        RectTransform settingsButtons = Column(menu.settingsPanel.transform, new Vector2(0.5f, 0.17f));
        Button(settingsButtons, "VARSAYILANLAR", menu.OnDefaults);
        Button(settingsButtons, "GERİ", menu.OnBack);

        // End.
        menu.endPanel = Panel(t, "Bitis", true);
        menu.endTitle = Heading(menu.endPanel.transform, "GÖREV TAMAMLANDI", accent);
        menu.endReason = UiBuild.Text(UiBuild.Rect(menu.endPanel.transform, "Sebep", new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), c, Vector2.zero, new Vector2(1000f, 44f)), font, "", 30f, text, TextAlignmentOptions.Center, false);
        // Time on the first line; a game mode may add a few summary lines under it (MenuController.EndSummary).
        menu.endStats = UiBuild.Text(UiBuild.Rect(menu.endPanel.transform, "Istatistik", new Vector2(0.5f, 0.61f), new Vector2(0.5f, 0.61f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1200f, 300f)), font, "", 26f, UiBuild.WithAlpha(text, 0.75f), TextAlignmentOptions.Top);
        RectTransform endButtons = Column(menu.endPanel.transform, new Vector2(0.5f, 0.3f));
        menu.endFirst = Button(endButtons, "YENİDEN DENE  [R]", menu.OnRestart);
        Button(endButtons, "ANA MENÜ", menu.OnMainMenu);
        Button(endButtons, "OYUNDAN ÇIK", menu.OnQuit);

        // Fade overlay on top of everything (darkest palette value, never pure black).
        RectTransform fadeRect = UiBuild.Stretch(t, "Gecis");
        UiBuild.Image(fadeRect, white, UiBuild.Darken(panel, 0.4f) + new Color(0, 0, 0, 1f), true);
        menu.fade = fadeRect.gameObject.AddComponent<CanvasGroup>();
        return root;
    }

    private static CanvasGroup Panel(Transform parent, string name, bool dimBackground)
    {
        RectTransform rect = UiBuild.Stretch(parent, name);
        if (dimBackground) UiBuild.Image(rect, white, dim, true);
        return rect.gameObject.AddComponent<CanvasGroup>();
    }

    private static TextMeshProUGUI Heading(Transform parent, string label, Color color)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI tmp = UiBuild.Text(UiBuild.Rect(parent, "Baslik", new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), c, Vector2.zero, new Vector2(1200f, 100f)), font, label, 72f, color, TextAlignmentOptions.Center);
        tmp.characterSpacing = 8f;
        return tmp;
    }

    private static RectTransform Column(Transform parent, Vector2 anchor, float width = 440f, float spacing = 14f)
    {
        RectTransform rect = UiBuild.Rect(parent, "Sutun", anchor, anchor, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, 0f));
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return rect;
    }

    private static Button Button(RectTransform column, string label, UnityAction action)
    {
        RectTransform rect = UiBuild.Rect(column, "Dugme_" + label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 58f));
        Image image = UiBuild.Image(rect, white, panel, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
        colors.selectedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.colorMultiplier = 1.5f;
        button.colors = colors;
        UiBuild.Image(UiBuild.Rect(rect, "Serit", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 0f)), white, accent);
        UiBuild.Text(UiBuild.Stretch(rect, "Yazi"), font, label, 26f, text, TextAlignmentOptions.Center);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static void SectionTitle(RectTransform column, string label)
    {
        RectTransform rect = UiBuild.Rect(column, "Bolum_" + label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 34f));
        UiBuild.Text(UiBuild.Stretch(rect, "Yazi"), font, label, 20f, accent, TextAlignmentOptions.BottomLeft);
    }

    private static Slider Slider(RectTransform column, string label, float min, float max)
    {
        RectTransform row = Row(column, label);
        RectTransform area = UiBuild.Rect(row, "Kaydirici", new Vector2(0.45f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-10f, 18f));
        UiBuild.Image(area, white, UiBuild.Darken(text, 0.3f));
        RectTransform fillArea = UiBuild.Stretch(area, "DolguAlani");
        RectTransform fill = UiBuild.Stretch(fillArea, "Dolgu");
        UiBuild.Image(fill, white, accent);
        RectTransform handleArea = UiBuild.Stretch(area, "TutamakAlani");
        RectTransform handle = UiBuild.Rect(handleArea, "Tutamak", Vector2.zero, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
        Image handleImage = UiBuild.Image(handle, white, text, true);
        var slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.minValue = min;
        slider.maxValue = max;
        return slider;
    }

    private static Toggle Toggle(RectTransform column, string label)
    {
        RectTransform row = Row(column, label);
        RectTransform box = UiBuild.Rect(row, "Kutu", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(30f, 30f));
        Image background = UiBuild.Image(box, white, UiBuild.WithAlpha(text, 0.35f), true);   // light enough to read when unchecked
        RectTransform check = UiBuild.Rect(box, "Isaret", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
        Image checkImage = UiBuild.Image(check, white, accent);
        var toggle = box.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = checkImage;
        return toggle;
    }

    private static RectTransform Row(RectTransform column, string label)
    {
        RectTransform row = UiBuild.Rect(column, "Satir_" + label, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 46f));
        UiBuild.Image(row, white, UiBuild.WithAlpha(panel, panel.a * 0.7f));
        UiBuild.Text(UiBuild.Rect(row, "Etiket", new Vector2(0f, 0f), new Vector2(0.45f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(-16f, 0f)), font, label, 22f, text, TextAlignmentOptions.Left, false);
        return row;
    }
}
