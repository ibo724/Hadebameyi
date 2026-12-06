using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Art & Look Director workbench for the jam's art team member:
/// - Tab 1: Palette management, 1-click full sync, Greybox-to-Art theming (A3), Art Bible export
/// - Tab 2: Texture Processor (A9) with live Before/After preview, palette quantization, Bayer dithering & seamless tiling
/// - Tab 3: Model & Prop Doctor (A10) normalizing scale/pivot/materials/collider into SM_*.prefab
/// - Tab 4: Slop Auditor & AI Asset Registry (A13)
/// </summary>
public sealed class JamArtStudioWindow : EditorWindow
{
    private enum Tab { PaletTema, DokuIsleyici, ModelDoktoru, SlopAiKayit }
    private static readonly string[] TabNames = { "Palet & Tema (A3)", "Doku İşleyici (A9)", "Model Doktoru (A10)", "Slop & AI Kaydı (A13)" };

    private Tab tab;
    private Vector2 scroll;

    // Tab 1: Palette & Greybox->Art
    private string newPaletteName = "TemaPaleti";
    private JamGreyboxArtMap activeMap;
    private bool themeSelectionOnly;
    private bool themeIncludeDefault = true;

    // Tab 2: Texture processor
    private Texture2D sourceTexture;
    private Palette quantizePalette;
    private JamTextureProcessor.Options texOptions = JamTextureProcessor.Options.DefaultStylized;
    private Texture2D previewTexture;
    private string textureSaveName = "YeniDoku";
    private bool previewDirty = true;
    private static readonly int[] SizeChoices = { 0, 64, 128, 256, 512, 1024 };
    private static readonly string[] SizeLabels = { "Orijinal", "64", "128", "256", "512", "1024" };

    // Tab 3: Model doctor
    private GameObject sourceModel;
    private JamModelDoctor.Inspection modelInspection;
    private JamModelDoctor.BuildSettings modelSettings = new JamModelDoctor.BuildSettings
    {
        PropName = "Prop",
        OutputFolder = "Assets/_Game/Art/Models",
        OverrideHeight = true,
        TargetHeight = 1.0f,
        CenterBottomPivot = true,
        ApplyPaletteMaterial = true,
        PaletteRole = "Esya",
        Collider = JamModelDoctor.ColliderKind.Box,
        AddSurface = true,
        SurfaceType = SurfaceType.Wood,
        MakeCarryable = false,
        CarryMass = 8f,
        CarryKey = "",
    };

    // Tab 4: Slop & AI log
    private List<JamSlopAuditor.Finding> slopFindings = new List<JamSlopAuditor.Finding>();
    private List<JamSlopAuditor.AiAssetRow> aiRows = new List<JamSlopAuditor.AiAssetRow>();
    private UnityEngine.Object aiAssetObject;
    private string aiTool = "Midjourney / Flux";
    private string aiPromptNote = "";
    private string aiLicense = "CC0 / Jam serbest";
    private string aiReviewer = "";
    private int aiStatusIndex;
    private static readonly string[] AiStatuses = { "İncelenecek", "Paletten geçti / Onaylı", "Reddedildi" };

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Sanat ve Görünüm Stüdyosu", priority = 11)]
    [MenuItem("Tools/Hadebameyi/Görünüm/Sanat ve Görünüm Stüdyosu", priority = 20)]
    public static void Open()
    {
        var win = GetWindow<JamArtStudioWindow>("Sanat Stüdyosu");
        win.minSize = new Vector2(640f, 560f);
    }

    private void OnEnable()
    {
        quantizePalette = Palette.Active;
        aiReviewer = Environment.UserName;
        RefreshSlopAndAiLog();
    }

    private void OnDisable()
    {
        if (previewTexture != null) DestroyImmediate(previewTexture);
        previewTexture = null;
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Sanat ve Görünüm Stüdyosu",
            "Tek sanat yönü: Palet & Greybox→Sanat (A3), AI Doku İşleyici (A9), Model Doktoru (A10), Slop & AI Kaydı (A13).");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.SlopAiKayit) RefreshSlopAndAiLog();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.PaletTema: DrawPaletteAndThemeTab(); break;
            case Tab.DokuIsleyici: DrawTextureProcessorTab(); break;
            case Tab.ModelDoktoru: DrawModelDoctorTab(); break;
            case Tab.SlopAiKayit: DrawSlopAndAiTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: PALETTE & THEME (A3)
    private void DrawPaletteAndThemeTab()
    {
        Palette active = Palette.Active;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Etkin Palet: " + (active != null ? active.name : "(Atanmamış)"), JamStudioStyle.SubHeader);
        if (active != null && GUILayout.Button("Inspector'da Aç", GUILayout.Width(115f)))
            Selection.activeObject = active;
        EditorGUILayout.EndHorizontal();

        if (active != null)
        {
            if (!string.IsNullOrEmpty(active.style))
                EditorGUILayout.LabelField("Stil: " + active.style, JamStudioStyle.MiniWrap);
            DrawPaletteSwatchStrip(active);

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Tümünü Senkronla (Malzeme + HUD + Menü + VFX)", GUILayout.Height(28f)))
                SyncAllWithPalette(active);
            if (GUILayout.Button("Sanat Kılavuzu (.md) Üret", GUILayout.Height(28f), GUILayout.Width(190f)))
            {
                string written = JamSlopAuditor.WriteArtBible(active);
                Debug.Log("Sanat kılavuzu yazıldı: " + written);
                EditorUtility.DisplayDialog("Sanat Kılavuzu", "Documents/Jam/Sanat_Kilavuzu.md etkin paletten üretildi.", "Tamam");
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Clone / switch palettes
        JamStudioStyle.DrawSection("Paletler ve Yeni Jam Paleti Oluştur");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        newPaletteName = EditorGUILayout.TextField("Yeni Palet Adı (PAL_)", newPaletteName);
        if (GUILayout.Button("Etkin Paletten Klonla (_Game/Art)", GUILayout.Width(210f)))
            CloneActivePalette();
        EditorGUILayout.EndHorizontal();

        foreach (string guid in AssetDatabase.FindAssets("t:Palette"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var p = AssetDatabase.LoadAssetAtPath<Palette>(path);
            if (p == null) continue;
            bool isActive = p == active;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            if (isActive) JamStudioStyle.DrawBadge("ETKİN", JamStudioStyle.OkColor, 54f);
            else GUILayout.Space(58f);
            EditorGUILayout.LabelField(p.name, isActive ? EditorStyles.boldLabel : EditorStyles.label, GUILayout.Width(200f));
            DrawMiniSwatches(p);
            if (!isActive && GUILayout.Button("Etkin Yap", GUILayout.Width(72f)))
            {
                PaletteTools.SetActive(p);
                PaletteTools.Generate(p);
                quantizePalette = p;
                GUIUtility.ExitGUI();
            }
            if (GUILayout.Button("Seç", GUILayout.Width(42f))) Selection.activeObject = p;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Greybox -> Art (A3)
        JamStudioStyle.DrawSection("Greybox'tan Sanata (A3) — Tek Tıkla Tema & Prefab Dönüşümü");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Prefab Kütüphanesi (M_LVL_*) ve Default-Material parçalarını etkin paletin Jam/Matte malzemelerine çevirir (Ctrl+Z ile geri alınır).", JamStudioStyle.MiniWrap);
        activeMap = (JamGreyboxArtMap)EditorGUILayout.ObjectField("Özel Eşleme Dosyası (isteğe bağlı)", activeMap, typeof(JamGreyboxArtMap), false);
        themeSelectionOnly = EditorGUILayout.Toggle("Yalnız seçili nesnelere uygula", themeSelectionOnly);
        themeIncludeDefault = EditorGUILayout.Toggle("Default-Material nesneleri de dönüştür", themeIncludeDefault);

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(active == null))
        {
            if (GUILayout.Button("Palet Temasını Sahneye Uygula", GUILayout.Height(26f)))
            {
                int n = JamGreyboxArtMap.ApplyPaletteTheme(active, themeSelectionOnly, themeIncludeDefault, activeMap);
                Debug.Log($"Sanat Stüdyosu: {n} renderer etkin palet malzemelerine dönüştürüldü.");
            }
        }
        if (GUILayout.Button("Yeni Eşleme Dosyası Oluştur", GUILayout.Height(26f), GUILayout.Width(190f)))
            CreateGreyboxMap();
        EditorGUILayout.EndHorizontal();

        using (new EditorGUI.DisabledScope(activeMap == null))
        {
            if (GUILayout.Button("Eşleme Dosyasındaki Greybox Prefab'larını Sanat Prefab'ıyla Değiştir", GUILayout.Height(24f)))
            {
                int swapped = JamGreyboxArtMap.SwapPrefabs(activeMap, themeSelectionOnly);
                Debug.Log($"Sanat Stüdyosu: {swapped} prefab değiştirildi.");
            }
        }
        EditorGUILayout.EndVertical();

        // Quick atmosphere strip
        JamStudioStyle.DrawSection("Hızlı Atmosfer Ön Ayarı");
        EditorGUILayout.BeginHorizontal();
        foreach (string guid in AssetDatabase.FindAssets("t:AtmospherePreset"))
        {
            var atm = AssetDatabase.LoadAssetAtPath<AtmospherePreset>(AssetDatabase.GUIDToAssetPath(guid));
            if (atm == null) continue;
            if (GUILayout.Button(atm.name.Replace("ATM_", ""), GUILayout.Height(24f)))
                AtmosphereTools.Apply(atm);
        }
        EditorGUILayout.EndHorizontal();
    }

    private static void SyncAllWithPalette(Palette palette)
    {
        PaletteTools.SetActive(palette);
        PaletteTools.Generate(palette);
        JamKitHudBuilder.Build();
        JamKitMenuBuilder.Build();
        JamKitVfxAssets.Build();
        AssetDatabase.SaveAssets();
        Debug.Log($"Sanat Stüdyosu: '{palette.name}' ile malzemeler, HUD, Menüler ve VFX/Decal varlıkları senkronlandı.");
    }

    private void CloneActivePalette()
    {
        string safe = JamStudioStyle.SanitizeAscii(newPaletteName, "TemaPaleti");
        if (!safe.StartsWith("PAL_")) safe = "PAL_" + safe;
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Art/Materials");
        string path = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Art/{safe}.asset");
        Palette clone = Palette.Active != null ? Instantiate(Palette.Active) : CreateInstance<Palette>();
        AssetDatabase.CreateAsset(clone, path);
        AssetDatabase.SaveAssets();
        PaletteTools.SetActive(clone);
        PaletteTools.Generate(clone);
        Selection.activeObject = clone;
        EditorGUIUtility.PingObject(clone);
    }

    private void CreateGreyboxMap()
    {
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Art");
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/Art/MAP_GreyboxSanat.asset");
        var map = CreateInstance<JamGreyboxArtMap>();
        AssetDatabase.CreateAsset(map, path);
        AssetDatabase.SaveAssets();
        activeMap = map;
        Selection.activeObject = map;
    }

    private static void DrawPaletteSwatchStrip(Palette p)
    {
        if (p.entries == null || p.entries.Length == 0) return;
        Rect r = EditorGUILayout.GetControlRect(false, 26f);
        float w = r.width / p.entries.Length;
        for (int i = 0; i < p.entries.Length; i++)
        {
            Rect cell = new Rect(r.x + i * w, r.y, w - 2f, 18f);
            Rect shade = new Rect(r.x + i * w, r.y + 18f, w - 2f, 8f);
            EditorGUI.DrawRect(cell, p.entries[i].color);
            EditorGUI.DrawRect(shade, Palette.ShadeOf(p.entries[i]));
        }
    }

    private static void DrawMiniSwatches(Palette p)
    {
        if (p.entries == null || p.entries.Length == 0) return;
        Rect r = EditorGUILayout.GetControlRect(false, 16f, GUILayout.ExpandWidth(true));
        int count = Mathf.Min(p.entries.Length, 12);
        float w = Mathf.Min(18f, r.width / count);
        for (int i = 0; i < count; i++)
            EditorGUI.DrawRect(new Rect(r.x + i * (w + 1f), r.y, w, r.height), p.entries[i].color);
    }

    // ------------------------------------------------------------------ TAB 2: TEXTURE PROCESSOR (A9)
    private void DrawTextureProcessorTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUI.BeginChangeCheck();
        var nextSource = (Texture2D)EditorGUILayout.ObjectField("Kaynak Doku (AI / Ham)", sourceTexture, typeof(Texture2D), false);
        if (nextSource != sourceTexture)
        {
            sourceTexture = nextSource;
            if (sourceTexture != null)
            {
                string stem = sourceTexture.name;
                if (stem.StartsWith("T_")) stem = stem.Substring(2);
                textureSaveName = JamStudioStyle.SanitizeAscii(stem, "Doku");
            }
            previewDirty = true;
        }
        quantizePalette = (Palette)EditorGUILayout.ObjectField("Hedef Palet", quantizePalette != null ? quantizePalette : Palette.Active, typeof(Palette), false);

        int sizeIdx = Array.IndexOf(SizeChoices, texOptions.TargetSize);
        if (sizeIdx < 0) sizeIdx = 3;
        sizeIdx = EditorGUILayout.Popup("Hedef Çözünürlük (px)", sizeIdx, SizeLabels);
        texOptions.TargetSize = SizeChoices[sizeIdx];
        texOptions.PointDownscale = EditorGUILayout.Toggle("Keskin Küçültme (Point)", texOptions.PointDownscale);
        texOptions.MakeSeamless = EditorGUILayout.Toggle("Döşenebilir Yap (Seamless Tile)", texOptions.MakeSeamless);
        if (texOptions.MakeSeamless)
            texOptions.SeamlessBlendWidth = EditorGUILayout.Slider("  Kenar Karışım Genişliği", texOptions.SeamlessBlendWidth, 0.05f, 0.4f);
        texOptions.QuantizeToPalette = EditorGUILayout.Toggle("Palet Renklerine İndirge", texOptions.QuantizeToPalette);
        if (texOptions.QuantizeToPalette)
        {
            texOptions.IncludePaletteShades = EditorGUILayout.Toggle("  Palet Gölge Tonlarını da Dahil Et", texOptions.IncludePaletteShades);
            texOptions.DitherStrength = EditorGUILayout.Slider("  Bayer 4×4 Dither Gücü", texOptions.DitherStrength, 0f, 1f);
        }
        texOptions.PointFilterImport = EditorGUILayout.Toggle("Import'ta Point Filtre (Retro/Stilize)", texOptions.PointFilterImport);
        if (EditorGUI.EndChangeCheck()) previewDirty = true;
        EditorGUILayout.EndVertical();

        if (sourceTexture != null)
        {
            if (previewDirty || previewTexture == null) RebuildTexturePreview();

            EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
            DrawPreviewTile("ÖNCE (Orijinal)", sourceTexture, $"{sourceTexture.width}×{sourceTexture.height}");
            DrawPreviewTile("SONRA (İşlenmiş)", previewTexture, previewTexture != null ? $"{previewTexture.width}×{previewTexture.height}" : "-");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            textureSaveName = EditorGUILayout.TextField("Kayıt Adı (T_<Ad>.png)", textureSaveName);
            string targetPath = $"Assets/_Game/Art/Textures/T_{JamStudioStyle.SanitizeAscii(textureSaveName, "Doku")}.png";
            EditorGUILayout.LabelField("Hedef: " + targetPath, EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("İşle ve PNG Olarak Kaydet", GUILayout.Height(28f)))
                SaveSingleProcessedTexture(targetPath);
            if (GUILayout.Button("Kaydet + Jam/Matte Malzeme Oluştur", GUILayout.Height(28f)))
            {
                Texture2D saved = SaveSingleProcessedTexture(targetPath);
                if (saved != null) CreateMatteMaterialForTexture(saved);
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }
        else
        {
            EditorGUILayout.HelpBox("Ham veya AI üretimi bir dokuyu yukarıya sürükle. Önizlemede palete indirgenmiş ve döşenebilir hâlini anında görürsün.", MessageType.Info);
        }

        // Batch button for selected textures in Project window
        Texture2D[] selectedTex = Selection.objects.OfType<Texture2D>().ToArray();
        if (selectedTex.Length > 1)
        {
            if (GUILayout.Button($"Project'te Seçili {selectedTex.Length} Dokuyu Toplu İşle (_Game/Art/Textures)", GUILayout.Height(26f)))
                BatchProcessSelectedTextures(selectedTex);
        }
    }

    private void RebuildTexturePreview()
    {
        previewDirty = false;
        if (sourceTexture == null) return;
        JamTextureProcessor.ImageBuffer src = JamTextureProcessor.ReadTexture(sourceTexture);
        if (src == null) return;
        Palette p = quantizePalette != null ? quantizePalette : Palette.Active;
        Color[] colors = JamTextureProcessor.CollectPaletteColors(p, texOptions.IncludePaletteShades);
        JamTextureProcessor.ImageBuffer processed = JamTextureProcessor.Process(src.Pixels, src.Width, src.Height, colors, texOptions);
        if (previewTexture != null) DestroyImmediate(previewTexture);
        previewTexture = JamTextureProcessor.BufferToTexture(processed, texOptions.PointFilterImport);
    }

    private static void DrawPreviewTile(string title, Texture2D tex, string info)
    {
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField($"{title}  ({info})", EditorStyles.miniBoldLabel);
        Rect r = GUILayoutUtility.GetRect(180f, 180f, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.14f, 1f));
        if (tex != null)
        {
            float size = Mathf.Min(r.width, r.height) - 8f;
            Rect img = new Rect(r.x + (r.width - size) * 0.5f, r.y + (r.height - size) * 0.5f, size, size);
            GUI.DrawTexture(img, tex, ScaleMode.ScaleToFit, false);
        }
        EditorGUILayout.EndVertical();
    }

    private Texture2D SaveSingleProcessedTexture(string targetPath)
    {
        JamTextureProcessor.ImageBuffer src = JamTextureProcessor.ReadTexture(sourceTexture);
        if (src == null) return null;
        Palette p = quantizePalette != null ? quantizePalette : Palette.Active;
        Color[] colors = JamTextureProcessor.CollectPaletteColors(p, texOptions.IncludePaletteShades);
        JamTextureProcessor.ImageBuffer processed = JamTextureProcessor.Process(src.Pixels, src.Width, src.Height, colors, texOptions);
        Texture2D saved = JamTextureProcessor.SavePng(processed, targetPath, texOptions);
        Selection.activeObject = saved;
        EditorGUIUtility.PingObject(saved);
        Debug.Log("Doku İşleyici: kaydedildi → " + targetPath);
        return saved;
    }

    private static void CreateMatteMaterialForTexture(Texture2D tex)
    {
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Art/Materials");
        string stem = tex.name.StartsWith("T_") ? tex.name.Substring(2) : tex.name;
        string matPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Art/Materials/M_{stem}.mat");
        Shader matte = Shader.Find("Jam/Matte") ?? Shader.Find("Universal Render Pipeline/Lit");
        var mat = new Material(matte);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_ShadeColor", new Color(0.65f, 0.7f, 0.78f, 1f));
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, matPath);
        AssetDatabase.SaveAssets();
        Selection.activeObject = mat;
    }

    private void BatchProcessSelectedTextures(Texture2D[] textures)
    {
        Palette p = quantizePalette != null ? quantizePalette : Palette.Active;
        Color[] colors = JamTextureProcessor.CollectPaletteColors(p, texOptions.IncludePaletteShades);
        int count = 0;
        foreach (Texture2D tex in textures)
        {
            JamTextureProcessor.ImageBuffer src = JamTextureProcessor.ReadTexture(tex);
            if (src == null) continue;
            JamTextureProcessor.ImageBuffer processed = JamTextureProcessor.Process(src.Pixels, src.Width, src.Height, colors, texOptions);
            string stem = tex.name.StartsWith("T_") ? tex.name.Substring(2) : tex.name;
            string path = $"Assets/_Game/Art/Textures/T_{JamStudioStyle.SanitizeAscii(stem, "Doku")}.png";
            JamTextureProcessor.SavePng(processed, path, texOptions);
            count++;
        }
        Debug.Log($"Doku İşleyici: {count} doku toplu olarak işlendi ve Assets/_Game/Art/Textures altına kaydedildi.");
    }

    // ------------------------------------------------------------------ TAB 3: MODEL DOCTOR (A10)
    private void DrawModelDoctorTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        var nextModel = (GameObject)EditorGUILayout.ObjectField("Kaynak Model / Prefab", sourceModel, typeof(GameObject), true);
        if (nextModel != sourceModel)
        {
            sourceModel = nextModel;
            if (sourceModel != null)
            {
                modelInspection = JamModelDoctor.Inspect(sourceModel);
                string stem = sourceModel.name.StartsWith("SM_") ? sourceModel.name.Substring(3) : sourceModel.name;
                modelSettings.PropName = JamStudioStyle.SanitizeAscii(stem, "Prop");
                if (modelInspection.Size.y > 0.01f)
                    modelSettings.TargetHeight = Mathf.Clamp(Mathf.Round(modelInspection.Size.y * 10f) / 10f, 0.2f, 5f);
            }
        }
        if (sourceModel == null && Selection.activeGameObject != null)
        {
            if (GUILayout.Button($"Seçili Nesneyi İncele: {Selection.activeGameObject.name}"))
            {
                sourceModel = Selection.activeGameObject;
                modelInspection = JamModelDoctor.Inspect(sourceModel);
                modelSettings.PropName = JamStudioStyle.SanitizeAscii(sourceModel.name, "Prop");
            }
        }
        EditorGUILayout.EndVertical();

        if (sourceModel == null)
        {
            EditorGUILayout.HelpBox("İçe aktardığın bir .fbx/.obj/.glb modelini veya sahnedeki bir prop'u sürükle. Boyunu oyuncuya (1,8 m) göre kontrol edip alt-merkez pivotlu, palet malzemeli, collider'lı temiz SM_ prefab üretebilirsin.", MessageType.Info);
            return;
        }

        // Diagnostics card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Model Röntgeni", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Boyut (G × Y × D): {modelInspection.Size.x:0.00} m × {modelInspection.Size.y:0.00} m × {modelInspection.Size.z:0.00} m   (Oyuncu 1,8 m oranı: {modelInspection.PlayerHeightRatio * 100f:0}%)");
        EditorGUILayout.LabelField($"Mesh: {modelInspection.MeshCount} · Üçgen: {modelInspection.TriangleCount:N0} · Malzeme: {modelInspection.MaterialSlots}");
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge(modelInspection.PivotAtBottom ? "PİVOT TABANDA" : $"PİVOT KAYIK ({modelInspection.BottomOffsetY:+0.00;-0.00}m)",
            modelInspection.PivotAtBottom ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
        JamStudioStyle.DrawBadge(modelInspection.HasCollider ? "COLLIDER VAR" : "COLLIDER YOK",
            modelInspection.HasCollider ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);
        if (modelInspection.TriangleCount > 15000)
            JamStudioStyle.DrawBadge("YÜKSEK POLİGON!", JamStudioStyle.ErrorColor);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Build settings card
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Temiz SM_ Prefab Ayarları", EditorStyles.boldLabel);
        modelSettings.PropName = EditorGUILayout.TextField("Prefab Adı (SM_<Ad>)", modelSettings.PropName);
        modelSettings.OutputFolder = EditorGUILayout.TextField("Hedef Klasör", modelSettings.OutputFolder);
        modelSettings.OverrideHeight = EditorGUILayout.Toggle("Hedef Yüksekliğe Ölçekle (m)", modelSettings.OverrideHeight);
        if (modelSettings.OverrideHeight)
            modelSettings.TargetHeight = EditorGUILayout.Slider("  Hedef Yükseklik (m)", modelSettings.TargetHeight, 0.15f, 4.5f);
        modelSettings.CenterBottomPivot = EditorGUILayout.Toggle("Pivotu Taban Merkezine Al", modelSettings.CenterBottomPivot);
        modelSettings.ApplyPaletteMaterial = EditorGUILayout.Toggle("Etkin Palet Malzemesi Ata (Jam/Matte)", modelSettings.ApplyPaletteMaterial);
        if (modelSettings.ApplyPaletteMaterial)
        {
            Palette active = Palette.Active;
            if (active != null && active.entries != null && active.entries.Length > 0)
            {
                string[] roles = active.entries.Select(e => e.role).ToArray();
                int idx = Mathf.Max(0, Array.IndexOf(roles, modelSettings.PaletteRole));
                idx = EditorGUILayout.Popup("  Palet Rolü", idx, roles);
                modelSettings.PaletteRole = roles[idx];
            }
            else
            {
                modelSettings.PaletteRole = EditorGUILayout.TextField("  Palet Rolü", modelSettings.PaletteRole);
            }
        }
        modelSettings.Collider = (JamModelDoctor.ColliderKind)EditorGUILayout.EnumPopup("Collider Türü", modelSettings.Collider);
        modelSettings.AddSurface = EditorGUILayout.Toggle("Yüzey Ses Etiketi (Surface) Ekle", modelSettings.AddSurface);
        if (modelSettings.AddSurface)
            modelSettings.SurfaceType = (SurfaceType)EditorGUILayout.EnumPopup("  Yüzey Türü", modelSettings.SurfaceType);
        modelSettings.MakeCarryable = EditorGUILayout.Toggle("Taşınabilir (Carryable + Rigidbody) Yap", modelSettings.MakeCarryable);
        if (modelSettings.MakeCarryable)
        {
            modelSettings.CarryMass = EditorGUILayout.Slider("  Kütle (kg, >40 = itilir)", modelSettings.CarryMass, 0.5f, 60f);
            modelSettings.CarryKey = EditorGUILayout.TextField("  Yuva Anahtarı (opsiyonel)", modelSettings.CarryKey);
        }

        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Temiz SM_ Prefab Oluştur", GUILayout.Height(30f)))
        {
            GameObject created = JamModelDoctor.CreateCleanPropPrefab(sourceModel, modelSettings);
            if (created != null) Debug.Log("Model Doktoru: prefab oluşturuldu → " + AssetDatabase.GetAssetPath(created));
        }
        EditorGUILayout.EndVertical();
    }

    // ------------------------------------------------------------------ TAB 4: SLOP & AI LOG (A13)
    private void RefreshSlopAndAiLog()
    {
        slopFindings = JamSlopAuditor.ScanActiveSceneAndArt();
        aiRows = JamSlopAuditor.LoadAiLog();
    }

    private void DrawSlopAndAiTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Görsel Slop Denetimi ({slopFindings.Count} bulgu)", JamStudioStyle.SubHeader);
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(100f))) RefreshSlopAndAiLog();
        EditorGUILayout.EndHorizontal();

        if (slopFindings.Count == 0)
        {
            EditorGUILayout.HelpBox("Aktif sahne ve _Game/Art temiz görünüyor! Default-Material, ham gökyüzü veya aşırı büyük doku bulunmadı.", MessageType.Info);
        }
        else
        {
            foreach (JamSlopAuditor.Finding f in slopFindings)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                Color badgeColor = f.Severity == MessageType.Error ? JamStudioStyle.ErrorColor : JamStudioStyle.WarnColor;
                JamStudioStyle.DrawBadge(f.Category, badgeColor, 110f);
                EditorGUILayout.LabelField(f.Message, JamStudioStyle.Wrap);
                if (f.Target != null && GUILayout.Button("Seç", GUILayout.Width(44f)))
                {
                    Selection.activeObject = f.Target;
                    EditorGUIUtility.PingObject(f.Target);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        // AI Asset Log (Documents/Jam/AI_Varlik_Kaydi.md)
        JamStudioStyle.DrawSection($"AI Varlık Kaydı ({aiRows.Count} kayıt) — Documents/Jam/AI_Varlik_Kaydi.md");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Yeni AI Varlığı Kaydet", EditorStyles.boldLabel);
        aiAssetObject = EditorGUILayout.ObjectField("Varlık Dosyası", aiAssetObject, typeof(UnityEngine.Object), false);
        aiTool = EditorGUILayout.TextField("Kullanılan AI Aracı", aiTool);
        aiPromptNote = EditorGUILayout.TextField("İstem / Düzenleme Notu", aiPromptNote);
        aiLicense = EditorGUILayout.TextField("Lisans / Beyan", aiLicense);
        aiReviewer = EditorGUILayout.TextField("İnceleyen", aiReviewer);
        aiStatusIndex = EditorGUILayout.Popup("Durum", aiStatusIndex, AiStatuses);

        using (new EditorGUI.DisabledScope(aiAssetObject == null))
        {
            if (GUILayout.Button("AI Varlık Kaydına Ekle", GUILayout.Height(26f)))
            {
                string assetPath = AssetDatabase.GetAssetPath(aiAssetObject);
                JamSlopAuditor.AppendAiLog(assetPath, aiTool, aiPromptNote, aiLicense, aiReviewer, AiStatuses[aiStatusIndex]);
                aiPromptNote = "";
                RefreshSlopAndAiLog();
                Debug.Log("AI Varlık Kaydı güncellendi: " + assetPath);
            }
        }
        EditorGUILayout.EndVertical();

        foreach (JamSlopAuditor.AiAssetRow r in aiRows)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"#{r.Number}", GUILayout.Width(28f));
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField($"{Path.GetFileName(r.AssetPath)}  ({r.Tool})", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{r.AssetPath} · {r.PromptNote} · İnceleyen: {r.Reviewer}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            Color statusCol = r.Status.Contains("Onay") ? JamStudioStyle.OkColor
                : r.Status.Contains("Red") ? JamStudioStyle.ErrorColor : JamStudioStyle.WarnColor;
            JamStudioStyle.DrawBadge(r.Status, statusCol, 130f);
            EditorGUILayout.EndHorizontal();
        }
    }
}
