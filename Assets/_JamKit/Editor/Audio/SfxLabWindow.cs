using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// SFX Lab: build a sound from layers, audition it, save it as SFX_&lt;Category&gt;_&lt;Name&gt;.wav
/// (44.1 kHz mono) with optional variations and a SoundCue. The recipe is stored in the clip's
/// importer userData, so "SFX Lab'da aç" on a saved clip brings the editable recipe back.
/// </summary>
public sealed class SfxLabWindow : EditorWindow
{
    public const string DefaultFolder = "Assets/_Game/Audio/SFX";
    public const string MusicFolder = "Assets/_Game/Audio/Music";
    private const string MetaTag = "sfxlab:";
    private const string PrefKey = "Hadebameyi.SfxLab.Patch";

    private SfxPatch patch;
    private float[] samples;
    private AudioClip previewClip;
    private Texture2D wave;
    private bool dirty = true;
    private bool autoPlay = true;
    private double renderAt;
    private Vector2 scroll;
    private readonly List<string> history = new List<string>();
    private string lastJson;
    private double lastPush;
    private readonly HashSet<int> open = new HashSet<int>();
    private string folder = DefaultFolder;
    private int variants = 1;
    private bool makeCue = true;
    private int randomCounter;

    private static MethodInfo playPreview, stopPreview;
    private static AudioSource fallbackSource;

    [MenuItem("Tools/Hadebameyi/Ses/SFX Lab")]
    public static void Open()
    {
        var window = GetWindow<SfxLabWindow>("SFX Lab");
        window.minSize = new Vector2(470f, 560f);
    }

    [MenuItem("Assets/SFX Lab'da aç", true)]
    private static bool CanOpenClip() => Selection.activeObject is AudioClip clip && FromClip(clip) != null;

    [MenuItem("Assets/SFX Lab'da aç", false, 2000)]
    private static void OpenClip()
    {
        SfxPatch recipe = FromClip(Selection.activeObject as AudioClip);
        if (recipe == null) return;
        Open();
        GetWindow<SfxLabWindow>().Replace(recipe);
    }

    /// <summary>The recipe saved inside a clip made by the SFX Lab, or null.</summary>
    public static SfxPatch FromClip(AudioClip clip)
    {
        if (clip == null) return null;
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
        if (importer == null || string.IsNullOrEmpty(importer.userData) || !importer.userData.StartsWith(MetaTag)) return null;
        try { return JsonUtility.FromJson<SfxPatch>(importer.userData.Substring(MetaTag.Length)); }
        catch (ArgumentException) { return null; }
    }

    private void OnEnable()
    {
        string json = EditorPrefs.GetString(PrefKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try { patch = JsonUtility.FromJson<SfxPatch>(json); }
            catch (ArgumentException) { patch = null; }
        }
        if (patch == null || patch.layers == null) foreach (var preset in SfxPresets.All()) { patch = preset.make(); break; }
        lastJson = JsonUtility.ToJson(patch);
        dirty = true;
    }

    private void OnDisable()
    {
        if (patch != null) EditorPrefs.SetString(PrefKey, JsonUtility.ToJson(patch));
        StopPreview();
        if (previewClip != null) DestroyImmediate(previewClip);
        if (wave != null) DestroyImmediate(wave);
        if (fallbackSource != null) DestroyImmediate(fallbackSource.gameObject);
    }

    private void Update()
    {
        if (renderAt <= 0d || EditorApplication.timeSinceStartup < renderAt) return;
        renderAt = 0d;
        Rebuild();
        if (autoPlay) Play();
        Repaint();
    }

    private void OnGUI()
    {
        if (patch == null) OnEnable();
        if (dirty && samples == null) Rebuild();
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Space && GUIUtility.keyboardControl == 0)
        {
            Play();
            Event.current.Use();
        }

        DrawToolbar();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUI.BeginChangeCheck();
        DrawPatch();
        DrawWave();
        int structural = DrawLayers();
        if (EditorGUI.EndChangeCheck() || structural != 0) Changed(structural != 0);
        EditorGUILayout.EndScrollView();
        DrawSave();
    }

    // ---- Sections ----

    private void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            if (GUILayout.Button("Ön ayar ▾", EditorStyles.toolbarDropDown, GUILayout.Width(80f)))
            {
                var menu = new GenericMenu();
                foreach (var preset in SfxPresets.All())
                {
                    Func<SfxPatch> make = preset.make;
                    menu.AddItem(new GUIContent(preset.menu), false, () => Replace(make()));
                }
                menu.ShowAsContext();
            }
            if (GUILayout.Button(new GUIContent("Rastgele", "Seçili kategoride yeni bir ses."), EditorStyles.toolbarButton))
                Replace(SfxPresets.Random(patch.category, Environment.TickCount ^ (++randomCounter * 7919)));
            if (GUILayout.Button(new GUIContent("Mutasyon", "Aynı sesin biraz değişmiş hali."), EditorStyles.toolbarButton))
                Replace(SfxPresets.Mutate(patch, Environment.TickCount ^ (++randomCounter * 104729), 0.15f));
            using (new EditorGUI.DisabledScope(history.Count == 0))
                if (GUILayout.Button("Geri al", EditorStyles.toolbarButton)) StepBack();
            using (new EditorGUI.DisabledScope(!CanOpenClip()))
                if (GUILayout.Button(new GUIContent("Seçili klipten aç", "SFX Lab ile kaydedilmiş bir klibin tarifini yükler."), EditorStyles.toolbarButton))
                    Replace(FromClip(Selection.activeObject as AudioClip));
            GUILayout.FlexibleSpace();
            autoPlay = GUILayout.Toggle(autoPlay, new GUIContent("Değişince çal"), EditorStyles.toolbarButton);
            if (GUILayout.Button(new GUIContent("▶ Çal", "Boşluk tuşu da çalar."), EditorStyles.toolbarButton, GUILayout.Width(50f))) Play();
            if (GUILayout.Button("■", EditorStyles.toolbarButton, GUILayout.Width(24f))) StopPreview();
        }
    }

    private void DrawPatch()
    {
        EditorGUILayout.Space(4f);
        patch.name = EditorGUILayout.TextField("Ad", patch.name);
        SfxCategory before = patch.category;
        patch.category = (SfxCategory)EditorGUILayout.EnumPopup("Kategori", patch.category);
        // Music goes to the music folder unless the user picked a folder of their own.
        if (patch.category != before && (patch.category == SfxCategory.Music) != (before == SfxCategory.Music))
        {
            if (patch.category == SfxCategory.Music && folder == DefaultFolder) folder = MusicFolder;
            else if (patch.category != SfxCategory.Music && folder == MusicFolder) folder = DefaultFolder;
        }
        EditorGUILayout.LabelField(" ", SfxPresets.FileName(patch) + ".wav", EditorStyles.miniLabel);
        patch.loop = EditorGUILayout.Toggle(new GUIContent("Döngü (ortam sesi)", "Dikişsiz döner; süre = döngü uzunluğu."), patch.loop);
        patch.duration = EditorGUILayout.Slider(new GUIContent("Süre (sn)", patch.loop ? "Döngü uzunluğu." : "En uzun süre; sondaki sessizlik kırpılır."),
            patch.duration, patch.loop ? 1f : 0.02f, patch.loop ? 30f : 4f);
        patch.volume = EditorGUILayout.Slider("Ses düzeyi", patch.volume, 0f, 1.5f);
        patch.normalize = EditorGUILayout.Toggle(new GUIContent("Düzeyi yükselt", "En yüksek noktayı sabit düzeye çeker. Kapalıysa sessiz sesler sessiz kalır."), patch.normalize);
        patch.drive = EditorGUILayout.Slider(new GUIContent("Sertlik", "Doygunluk: silah ve patlamaya gövde katar."), patch.drive, 0f, 1f);
        patch.room = EditorGUILayout.Slider("Yankı", patch.room, 0f, 1f);
        if (patch.room > 0f) patch.roomSize = EditorGUILayout.Slider("Oda büyüklüğü", patch.roomSize, 0f, 1f);
        patch.seed = EditorGUILayout.IntField(new GUIContent("Tohum", "Gürültünün dokusu. Değiştir: aynı tarif, başka çekim."), patch.seed);
    }

    private void DrawWave()
    {
        EditorGUILayout.Space(4f);
        Rect r = GUILayoutUtility.GetRect(10f, 84f, GUILayout.ExpandWidth(true));
        if (wave != null) GUI.DrawTexture(r, wave, ScaleMode.StretchToFill);
        if (samples != null)
        {
            float peak = SfxSynth.Peak(samples);
            string info = $"{samples.Length / (float)SfxSynth.SampleRate:0.00} sn · tepe {(peak > 0f ? 20f * Mathf.Log10(peak) : -80f):0.0} dB";
            GUI.Label(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 16f), info, EditorStyles.whiteMiniLabel);
        }
        if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
        {
            Play();
            Event.current.Use();
        }
    }

    /// <summary>Returns non-zero when layers were added, removed or moved this frame.</summary>
    private int DrawLayers()
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Katmanlar", EditorStyles.boldLabel);
        int remove = -1, up = -1, down = -1, copy = -1;
        for (int i = 0; i < patch.layers.Count; i++)
        {
            SfxLayer l = patch.layers[i];
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    l.enabled = EditorGUILayout.Toggle(l.enabled, GUILayout.Width(16f));
                    bool expanded = open.Contains(i);
                    bool now = EditorGUILayout.Foldout(expanded, Summary(i, l), true);
                    if (now != expanded) { if (now) open.Add(i); else open.Remove(i); }
                    if (GUILayout.Button(new GUIContent("▲", "Yukarı taşı"), EditorStyles.miniButtonLeft, GUILayout.Width(24f)) && i > 0) up = i;
                    if (GUILayout.Button(new GUIContent("▼", "Aşağı taşı"), EditorStyles.miniButtonMid, GUILayout.Width(24f)) && i < patch.layers.Count - 1) down = i + 1;
                    if (GUILayout.Button(new GUIContent("Kopya", "Katmanı çoğalt"), EditorStyles.miniButtonMid, GUILayout.Width(44f))) copy = i;
                    if (GUILayout.Button(new GUIContent("✕", "Sil"), EditorStyles.miniButtonRight, GUILayout.Width(24f))) remove = i;
                }
                if (open.Contains(i)) DrawLayer(l);
            }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("+ Ton")) return AddLayer(new SfxLayer { source = SfxSource.Sine, pitch = 220f, pitchEnd = 220f, gain = 0.4f, decay = 0.08f });
            if (GUILayout.Button("+ Gürültü")) return AddLayer(new SfxLayer { source = SfxSource.Noise, gain = 0.4f, decay = 0.05f, highCut = 2000f });
            if (GUILayout.Button("+ Metal")) return AddLayer(new SfxLayer { source = SfxSource.Metal, pitch = 1500f, pitchEnd = 1500f, gain = 0.2f, attack = 0.0008f, decay = 0.02f });
        }
        if (remove >= 0) { patch.layers.RemoveAt(remove); open.Clear(); return 1; }
        if (down > 0) up = down;
        if (up > 0)
        {
            (patch.layers[up - 1], patch.layers[up]) = (patch.layers[up], patch.layers[up - 1]);
            open.Clear();
            return 1;
        }
        if (copy >= 0)
        {
            patch.layers.Insert(copy + 1, JsonUtility.FromJson<SfxLayer>(JsonUtility.ToJson(patch.layers[copy])));
            open.Clear();
            open.Add(copy + 1);
            return 1;
        }
        return 0;
    }

    private int AddLayer(SfxLayer layer)
    {
        patch.layers.Add(layer);
        open.Add(patch.layers.Count - 1);
        return 1;
    }

    private void DrawLayer(SfxLayer l)
    {
        l.source = (SfxSource)EditorGUILayout.EnumPopup("Kaynak", l.source);
        l.shape = (SfxShape)EditorGUILayout.EnumPopup("Zarf", l.shape);
        l.gain = EditorGUILayout.Slider("Düzey", l.gain, 0f, 1f);
        if (l.shape != SfxShape.Sustain || !patch.loop)
        {
            l.delay = EditorGUILayout.Slider("Gecikme (sn)", l.delay, 0f, 3f);
            l.attack = EditorGUILayout.Slider(l.shape == SfxShape.Swell ? "Giriş (sn)" : "Atak (sn)", l.attack, 0f, 1f);
        }
        if (l.shape != SfxShape.Sustain)
            l.decay = EditorGUILayout.Slider(l.shape == SfxShape.Swell ? "Çıkış (sn)" : "Sönüm (sn)", l.decay, 0.001f, 2f);
        if (l.source != SfxSource.Noise)
        {
            l.pitch = EditorGUILayout.Slider("Perde (Hz)", l.pitch, 20f, 8000f);
            l.sweep = EditorGUILayout.Slider(new GUIContent("Kayma süresi (sn)", "0 = perde sabit."), l.sweep, 0f, 1f);
            if (l.sweep > 0f) l.pitchEnd = EditorGUILayout.Slider("Varış perdesi (Hz)", l.pitchEnd, 20f, 8000f);
            else l.pitchEnd = l.pitch;
        }
        l.lowCut = EditorGUILayout.Slider(new GUIContent("Altını kes (Hz)", "0 = kapalı."), l.lowCut, 0f, 8000f);
        l.highCut = EditorGUILayout.Slider(new GUIContent("Üstünü kes (Hz)", "20000 = kapalı."), l.highCut, 60f, 20000f);
        if (l.shape != SfxShape.Sustain)
        {
            l.repeats = EditorGUILayout.IntSlider(new GUIContent("Tekrar", "Arpej, çift tık, mekanizma tıkırtısı."), l.repeats, 1, 16);
            if (l.repeats > 1)
            {
                l.gap = EditorGUILayout.Slider("Tekrar arası (sn)", l.gap, 0.005f, 1f);
                l.steps = EditorGUILayout.TextField(new GUIContent("Yarım tonlar", "Her tekrarın perde farkı: \"0 4 7 12\" majör arpej, \"0 -4\" iki ton."), l.steps);
            }
        }
        l.lfoRate = EditorGUILayout.Slider(new GUIContent("Dalgalanma (Hz)", "Ses düzeyi titrer (hırlama, rüzgâr esintisi)."), l.lfoRate, 0f, 40f);
        if (l.lfoRate > 0f) l.lfoDepth = EditorGUILayout.Slider("Dalgalanma derinliği", l.lfoDepth, 0f, 1f);
    }

    private void DrawSave()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                folder = EditorGUILayout.TextField("Klasör", folder);
                if (GUILayout.Button("…", GUILayout.Width(24f)))
                {
                    string picked = EditorUtility.OpenFolderPanel("Ses klasörü", folder, "");
                    string root = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
                    if (!string.IsNullOrEmpty(picked) && picked.StartsWith(root)) folder = picked.Substring(root.Length + 1);
                }
            }
            variants = EditorGUILayout.IntSlider(new GUIContent("Varyasyon", "Birkaç hafif farklı çekim (_01, _02...): adım ve atış sesleri tekrar ediyormuş gibi duyulmaz."), variants, 1, 6);
            makeCue = EditorGUILayout.Toggle(new GUIContent("Ses Tanımı da oluştur", "Kliplerin hepsini içeren bir SoundCue (Cue_...)."), makeCue);
            string baseName = SfxPresets.FileName(patch);
            EditorGUILayout.LabelField(" ", variants > 1 ? $"{baseName}_01 … _{variants:00}.wav" : baseName + ".wav", EditorStyles.miniLabel);
            if (GUILayout.Button("Kaydet", GUILayout.Height(26f))) Save();
        }
    }

    // ---- Actions ----

    private void Replace(SfxPatch next)
    {
        if (next == null) return;
        patch = next;
        if (patch.category == SfxCategory.Music && folder == DefaultFolder) folder = MusicFolder;
        else if (patch.category != SfxCategory.Music && folder == MusicFolder) folder = DefaultFolder;
        open.Clear();
        if (patch.layers.Count <= 2) for (int i = 0; i < patch.layers.Count; i++) open.Add(i);
        GUIUtility.keyboardControl = 0;
        Changed(true);
    }

    private void Changed(bool structural)
    {
        string json = JsonUtility.ToJson(patch);
        if (json == lastJson) return;
        double now = EditorApplication.timeSinceStartup;
        // Slider drags change the patch every frame; keep one undo step per gesture.
        if (lastJson != null && (structural || now - lastPush > 0.6d))
        {
            history.Add(lastJson);
            if (history.Count > 40) history.RemoveAt(0);
        }
        lastPush = now;
        lastJson = json;
        dirty = true;
        renderAt = now + 0.2d;
    }

    private void StepBack()
    {
        if (history.Count == 0) return;
        patch = JsonUtility.FromJson<SfxPatch>(history[history.Count - 1]);
        history.RemoveAt(history.Count - 1);
        lastJson = JsonUtility.ToJson(patch);
        open.Clear();
        GUIUtility.keyboardControl = 0;
        dirty = true;
        renderAt = EditorApplication.timeSinceStartup + 0.05d;
    }

    private void Rebuild()
    {
        samples = SfxSynth.Render(patch);
        if (previewClip != null) DestroyImmediate(previewClip);
        previewClip = SfxSynth.ToClip(samples, "SfxLabPreview");
        BuildWave();
        dirty = false;
    }

    private void Play()
    {
        if (dirty || previewClip == null) Rebuild();
        StopPreview();
        if (PlayPreview(previewClip, patch.loop)) return;
        if (fallbackSource == null)
        {
            var go = new GameObject("SfxLabPreview") { hideFlags = HideFlags.HideAndDontSave };
            fallbackSource = go.AddComponent<AudioSource>();
        }
        fallbackSource.clip = previewClip;
        fallbackSource.loop = patch.loop;
        fallbackSource.Play();
    }

    private static bool PlayPreview(AudioClip clip, bool loop)
    {
        if (playPreview == null)
        {
            Type util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            playPreview = util?.GetMethod("PlayPreviewClip", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
        }
        if (playPreview == null) return false;
        playPreview.Invoke(null, new object[] { clip, 0, loop });
        return true;
    }

    private static void StopPreview()
    {
        if (stopPreview == null)
        {
            Type util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            stopPreview = util?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }
        stopPreview?.Invoke(null, null);
        if (fallbackSource != null) fallbackSource.Stop();
    }

    private void BuildWave()
    {
        const int width = 512, height = 84;
        if (wave == null)
            wave = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
        var pixels = new Color32[width * height];
        var back = new Color32(30, 31, 36, 255);
        var axis = new Color32(64, 66, 74, 255);
        Color accent = KitStyleAccent();
        var fore = (Color32)accent;
        for (int i = 0; i < pixels.Length; i++) pixels[i] = back;
        for (int x = 0; x < width; x++) pixels[height / 2 * width + x] = axis;
        int n = samples.Length;
        for (int x = 0; x < width && n > 0; x++)
        {
            int from = (int)((long)x * n / width), to = Mathf.Max(from + 1, (int)((long)(x + 1) * n / width));
            float min = 0f, max = 0f;
            for (int i = from; i < to && i < n; i++)
            {
                min = Mathf.Min(min, samples[i]);
                max = Mathf.Max(max, samples[i]);
            }
            int y0 = Mathf.Clamp(Mathf.RoundToInt((min * 0.5f + 0.5f) * (height - 1)), 0, height - 1);
            int y1 = Mathf.Clamp(Mathf.RoundToInt((max * 0.5f + 0.5f) * (height - 1)), 0, height - 1);
            for (int y = y0; y <= y1; y++) pixels[y * width + x] = fore;
        }
        wave.SetPixels32(pixels);
        wave.Apply();
    }

    private static Color KitStyleAccent()
    {
        Palette palette = Palette.Active;
        return palette != null ? palette.uiAccent : new Color(1f, 0.7f, 0.35f);
    }

    private void Save()
    {
        folder = folder.Trim().TrimEnd('/');
        if (!folder.StartsWith("Assets"))
        {
            EditorUtility.DisplayDialog("SFX Lab", "Klasör Assets altında olmalı.", "Tamam");
            return;
        }
        string baseName = SfxPresets.FileName(patch);
        string root = Directory.GetParent(Application.dataPath).FullName;
        var paths = new List<string>();
        for (int v = 0; v < variants; v++) paths.Add($"{folder}/{(variants > 1 ? $"{baseName}_{v + 1:00}" : baseName)}.wav");
        int existing = 0;
        foreach (string path in paths) if (File.Exists(Path.Combine(root, path))) existing++;
        if (existing > 0 && !EditorUtility.DisplayDialog("SFX Lab", $"{existing} dosya zaten var. Üzerine yazılsın mı?", "Üzerine yaz", "Vazgeç"))
            return;

        JamKitEditorUtil.EnsureFolder(folder);
        var clips = new List<AudioClip>();
        for (int v = 0; v < paths.Count; v++)
        {
            // Variation 1 is the sound as heard; the others are small mutations with their own noise seed.
            SfxPatch take = v == 0 ? patch.Clone() : SfxPresets.Mutate(patch, patch.seed + v * 7919, 0.05f);
            float[] data = SfxSynth.Render(take);
            File.WriteAllBytes(Path.Combine(root, paths[v]), SfxSynth.ToWav(data));
            AssetDatabase.ImportAsset(paths[v], ImportAssetOptions.ForceSynchronousImport);
            ConfigureImporter(paths[v], take, data.Length);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[v]);
            if (clip != null) clips.Add(clip);
        }
        if (makeCue && clips.Count > 0) WriteCue($"{folder}/Cue_{patch.category}_{SfxPresets.SafeName(patch.name)}.asset", clips);
        AssetDatabase.SaveAssets();
        if (clips.Count > 0) EditorGUIUtility.PingObject(clips[0]);
        ShowNotification(new GUIContent($"Kaydedildi: {clips.Count} klip"));
    }

    /// <summary>Mono, PCM for short clips / Vorbis for loops, no normalize; stores the recipe in userData.</summary>
    public static void ConfigureImporter(string path, SfxPatch take, int length)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return;
        importer.forceToMono = true;
        importer.loadInBackground = false;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        bool longClip = take.loop || length > SfxSynth.SampleRate * 3;
        settings.loadType = longClip ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = longClip ? 0.7f : 1f;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        importer.defaultSampleSettings = settings;
        importer.userData = MetaTag + JsonUtility.ToJson(take);
        // Normalize has no public property; turn it off so the recipe's level is what plays.
        var serialized = new SerializedObject(importer);
        SerializedProperty normalize = serialized.FindProperty("m_Normalize");
        if (normalize != null && normalize.propertyType == SerializedPropertyType.Boolean)
        {
            normalize.boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        importer.SaveAndReimport();
    }

    private void WriteCue(string path, List<AudioClip> clips)
    {
        var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
        bool created = cue == null;
        if (created) cue = CreateInstance<SoundCue>();
        cue.clips = clips.ToArray();
        bool flat = patch.category == SfxCategory.UI || patch.category == SfxCategory.Ambience || patch.category == SfxCategory.Music;
        cue.bus = patch.category == SfxCategory.UI ? AudioBus.Ui : patch.category == SfxCategory.Ambience ? AudioBus.Ambient
            : patch.category == SfxCategory.Music ? AudioBus.Music : AudioBus.Sfx;
        cue.loop = patch.loop;
        cue.spatialBlend = flat ? 0f : 1f;
        cue.pitchVariance = patch.category == SfxCategory.Footstep ? 0.08f : flat ? 0f : 0.05f;
        if (created) AssetDatabase.CreateAsset(cue, path);
        else EditorUtility.SetDirty(cue);
    }

    // ---- Labels ----

    private static string Summary(int index, SfxLayer l)
    {
        bool high = l.lowCut > 0f, low = l.highCut < 20000f;
        string band = high && low ? $"{l.lowCut:0}–{l.highCut:0} Hz" : high ? $"{l.lowCut:0} Hz üstü" : low ? $"{l.highCut:0} Hz altı" : "tam bant";
        string what = l.source == SfxSource.Noise
            ? $"{Label(l.source)} · {band}"
            : $"{Label(l.source)} · {l.pitch:0} Hz{(l.sweep > 0f ? $" → {l.pitchEnd:0}" : "")}";
        string repeat = l.repeats > 1 ? $" · ×{l.repeats}" : "";
        return $"{index + 1}. {what}{repeat} · {Label(l.shape)}";
    }

    private static string Label(Enum value)
    {
        FieldInfo field = value.GetType().GetField(value.ToString());
        var attribute = field?.GetCustomAttribute<InspectorNameAttribute>();
        string text = attribute != null ? attribute.displayName : value.ToString();
        int paren = text.IndexOf(" (", StringComparison.Ordinal);
        return paren > 0 ? text.Substring(0, paren) : text;
    }
}
