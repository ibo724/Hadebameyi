using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Audio & Music Director workbench for the jam's audio team member:
/// - SoundCue bank with placeholder tracking, inline audition and 1-click Cue creation
/// - Batch WAV DSP processor (A6: normalize, trim silence, 5ms fade, mono, import presets)
/// - MusicSet sync validator & creator + live SurfaceAudio material tester
/// - Project & active scene audio audit + quick jam guide
/// </summary>
public sealed class JamAudioStudioWindow : EditorWindow
{
    private enum Tab { Banka, TopluIslem, MuzikYuzey, Denetim }
    private static readonly string[] TabNames = { "Ses Bankası (Cue)", "Toplu İşleyici (A6)", "Müzik & Yüzeyler", "Denetim & Rehber" };

    private Tab tab;
    private Vector2 scroll;

    // Tab 1: SoundCue bank
    private string cueSearch = "";
    private int cueFilter; // 0: all, 1: placeholder, 2: empty, 3: single clip, 4: _Game only
    private static readonly string[] CueFilterNames = { "Tümü", "Yer tutucular", "Klibi eksik", "Tek klipli", "Yalnız _Game" };
    private readonly List<CueRow> cueRows = new List<CueRow>();
    private string newCueName = "YeniSes";
    private AudioBus newCueBus = AudioBus.Sfx;
    private readonly System.Random rng = new System.Random();

    // Tab 2: Batch processor (A6)
    private string scanFolder = "Assets/_Game/Audio";
    private readonly List<ClipEntry> clipEntries = new List<ClipEntry>();
    private JamAudioProcessor.ProcessOptions options = JamAudioProcessor.ProcessOptions.RecommendedSfx;
    private int presetMode; // 0: SFX, 1: Music/Loop

    // Tab 3: Music & Surface
    private readonly List<MusicSet> musicSets = new List<MusicSet>();
    private string newMusicSetName = "AnaTema";
    private string surfaceTestMaterial = "M_LVL_Metal";

    // Tab 4: Audit
    private readonly List<AuditIssue> auditIssues = new List<AuditIssue>();

    private sealed class CueRow
    {
        public SoundCue Cue;
        public string Path;
        public bool IsPlaceholder;
        public bool IsEmpty;
        public bool HasSfxLabRecipe;
    }

    private sealed class ClipEntry
    {
        public string Path;
        public AudioClip Clip;
        public bool Selected;
        public bool IsWav;
        public JamAudioProcessor.Metrics Metrics;
        public int Channels;
        public int SampleRate;
        public string NameIssue;
        public string LoadError;
    }

    private sealed class AuditIssue
    {
        public MessageType Severity;
        public string Title;
        public string Detail;
        public UnityEngine.Object Target;
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Ses ve Müzik Stüdyosu", priority = 10)]
    [MenuItem("Tools/Hadebameyi/Ses/Ses ve Müzik Stüdyosu", priority = 20)]
    public static void Open()
    {
        var win = GetWindow<JamAudioStudioWindow>("Ses Stüdyosu");
        win.minSize = new Vector2(620f, 540f);
    }

    private void OnEnable()
    {
        RefreshCueBank();
        RefreshMusicSets();
        RunAudit();
    }

    private void OnDisable()
    {
        JamStudioStyle.StopClipPreview();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Ses ve Müzik Stüdyosu",
            "Ses tanımları (Cue), toplu WAV işleme (A6), katmanlı müzik doğrulama, yüzey testi ve ses denetimi.");

        EditorGUILayout.BeginHorizontal();
        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (GUILayout.Button("Sesi Durdur", GUILayout.Width(88f), GUILayout.Height(24f)))
            JamStudioStyle.StopClipPreview();
        if (GUILayout.Button("SFX Lab", GUILayout.Width(72f), GUILayout.Height(24f)))
            SfxLabWindow.Open();
        EditorGUILayout.EndHorizontal();

        if (next != tab)
        {
            tab = next;
            if (tab == Tab.Banka) RefreshCueBank();
            else if (tab == Tab.TopluIslem && clipEntries.Count == 0) ScanAudioFolder();
            else if (tab == Tab.MuzikYuzey) RefreshMusicSets();
            else if (tab == Tab.Denetim) RunAudit();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.Banka: DrawCueBankTab(); break;
            case Tab.TopluIslem: DrawBatchProcessorTab(); break;
            case Tab.MuzikYuzey: DrawMusicAndSurfaceTab(); break;
            case Tab.Denetim: DrawAuditTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: CUE BANK
    private void RefreshCueBank()
    {
        cueRows.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:SoundCue"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(path);
            if (cue == null) continue;
            bool empty = cue.clips == null || cue.clips.Length == 0 || cue.clips.All(c => c == null);
            bool placeholder = false;
            bool recipe = false;
            if (!empty)
            {
                foreach (AudioClip c in cue.clips)
                {
                    if (c == null) continue;
                    string cp = AssetDatabase.GetAssetPath(c);
                    if (cp.Contains("/Placeholder/") || c.name.StartsWith("SFX_Yer_") || c.name.StartsWith("MUS_Yer_"))
                        placeholder = true;
                    if (SfxLabWindow.FromClip(c) != null) recipe = true;
                }
            }
            cueRows.Add(new CueRow
            {
                Cue = cue,
                Path = path,
                IsEmpty = empty,
                IsPlaceholder = placeholder,
                HasSfxLabRecipe = recipe,
            });
        }
        cueRows.Sort((a, b) => string.Compare(a.Cue.name, b.Cue.name, StringComparison.OrdinalIgnoreCase));
    }

    private void DrawCueBankTab()
    {
        int total = cueRows.Count;
        int realCount = cueRows.Count(r => !r.IsEmpty && !r.IsPlaceholder);
        float progress = total > 0 ? (float)realCount / total : 1f;
        JamStudioStyle.DrawProgressBar(
            $"Gerçek ses ilerlemesi: {realCount} / {total} ses tanımı hazır ({Mathf.RoundToInt(progress * 100f)}%)",
            progress,
            progress >= 0.8f ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor);

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        cueSearch = EditorGUILayout.TextField("Ara", cueSearch);
        cueFilter = EditorGUILayout.Popup(cueFilter, CueFilterNames, GUILayout.Width(130f));
        if (GUILayout.Button("Yenile", GUILayout.Width(64f))) RefreshCueBank();
        EditorGUILayout.EndHorizontal();

        // Quick create Cue from selected clips
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Hızlı Ses Tanımı (Cue) Oluşturucu", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        newCueName = EditorGUILayout.TextField("Ad (Cue_<Ad>)", newCueName);
        newCueBus = (AudioBus)EditorGUILayout.EnumPopup(newCueBus, GUILayout.Width(100f));
        AudioClip[] selectedClips = Selection.objects.OfType<AudioClip>().ToArray();
        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(newCueName)))
        {
            string label = selectedClips.Length > 0 ? $"Oluştur ({selectedClips.Length} seçili klip)" : "Boş Cue Oluştur";
            if (GUILayout.Button(label, GUILayout.Width(185f))) CreateCueFromSelection(selectedClips);
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField("İpucu: Project penceresinde birden fazla .wav seçip tek tıkla varyasyonlu SoundCue oluşturabilirsin.", JamStudioStyle.MiniWrap);
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(4f);
        int shown = 0;
        foreach (CueRow row in cueRows)
        {
            if (row.Cue == null) continue;
            if (!string.IsNullOrEmpty(cueSearch) && row.Cue.name.IndexOf(cueSearch, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (cueFilter == 1 && !row.IsPlaceholder) continue;
            if (cueFilter == 2 && !row.IsEmpty) continue;
            if (cueFilter == 3 && (row.Cue.clips == null || row.Cue.clips.Length != 1)) continue;
            if (cueFilter == 4 && !row.Path.StartsWith("Assets/_Game/")) continue;

            shown++;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            // Audition button
            using (new EditorGUI.DisabledScope(row.IsEmpty))
            {
                if (GUILayout.Button("▶", GUILayout.Width(28f), GUILayout.Height(22f)))
                {
                    AudioClip pick = row.Cue.PickClip(n => rng.Next(n));
                    if (pick != null) JamStudioStyle.PlayClipPreview(pick, row.Cue.loop);
                }
            }

            // Status badge
            if (row.IsEmpty) JamStudioStyle.DrawBadge("BOŞ", JamStudioStyle.ErrorColor, 58f);
            else if (row.IsPlaceholder) JamStudioStyle.DrawBadge("YER TUT.", JamStudioStyle.WarnColor, 68f);
            else JamStudioStyle.DrawBadge("HAZIR", JamStudioStyle.OkColor, 58f);

            // Name + meta
            int clipCount = row.Cue.clips != null ? row.Cue.clips.Count(c => c != null) : 0;
            string meta = $"{row.Cue.bus} · {clipCount} klip · {(row.Cue.spatialBlend > 0.5f ? "3B" : "2B")}";
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(row.Cue.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(meta, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            // Quick drag-drop first clip replacement
            AudioClip first = row.Cue.clips != null && row.Cue.clips.Length > 0 ? row.Cue.clips[0] : null;
            EditorGUI.BeginChangeCheck();
            var swapped = (AudioClip)EditorGUILayout.ObjectField(first, typeof(AudioClip), false, GUILayout.Width(150f));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(row.Cue, "Ses klibi değiştir");
                if (swapped == null) row.Cue.clips = new AudioClip[0];
                else if (row.Cue.clips == null || row.Cue.clips.Length == 0) row.Cue.clips = new[] { swapped };
                else row.Cue.clips[0] = swapped;
                EditorUtility.SetDirty(row.Cue);
                AssetDatabase.SaveAssets();
                RefreshCueBank();
                GUIUtility.ExitGUI();
            }

            if (GUILayout.Button("Seç", GUILayout.Width(44f)))
            {
                Selection.activeObject = row.Cue;
                EditorGUIUtility.PingObject(row.Cue);
            }
            EditorGUILayout.EndHorizontal();
        }
        if (shown == 0) EditorGUILayout.HelpBox("Filtreye uyan ses tanımı bulunamadı.", MessageType.Info);
    }

    private void CreateCueFromSelection(AudioClip[] clips)
    {
        string safe = JamStudioStyle.SanitizeAscii(newCueName, "YeniSes");
        string folder = newCueBus == AudioBus.Music ? "Assets/_Game/Audio/Music" : "Assets/_Game/Audio/SFX";
        JamKitEditorUtil.EnsureFolder(folder);
        string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/Cue_{safe}.asset");
        var cue = CreateInstance<SoundCue>();
        cue.bus = newCueBus;
        cue.clips = clips ?? new AudioClip[0];
        cue.spatialBlend = newCueBus == AudioBus.Sfx ? 1f : 0f;
        cue.pitchVariance = newCueBus == AudioBus.Sfx ? 0.06f : 0f;
        AssetDatabase.CreateAsset(cue, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = cue;
        EditorGUIUtility.PingObject(cue);
        RefreshCueBank();
    }

    // ------------------------------------------------------------------ TAB 2: BATCH PROCESSOR (A6)
    private void ScanAudioFolder()
    {
        clipEntries.Clear();
        string[] searchFolders = AssetDatabase.IsValidFolder(scanFolder) ? new[] { scanFolder } : new[] { "Assets/_Game" };
        string root = JamStudioStyle.ProjectRoot;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", searchFolders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) continue;
            bool isWav = path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);
            var entry = new ClipEntry
            {
                Path = path,
                Clip = clip,
                Selected = true,
                IsWav = isWav,
                Channels = clip.channels,
                SampleRate = clip.frequency,
                NameIssue = JamAudioProcessor.CheckAudioFileName(path),
            };
            if (isWav)
            {
                string full = Path.Combine(root, path);
                if (File.Exists(full))
                {
                    if (JamAudioProcessor.TryDecodeWav(File.ReadAllBytes(full), out JamAudioProcessor.WavData wav, out string err))
                    {
                        entry.Metrics = JamAudioProcessor.Analyze(wav, options.SilenceThresholdDb);
                        entry.Channels = wav.Channels;
                        entry.SampleRate = wav.SampleRate;
                    }
                    else entry.LoadError = err;
                }
            }
            clipEntries.Add(entry);
        }
        clipEntries.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase));
    }

    private void DrawBatchProcessorTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Tarama Klasörü", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        scanFolder = EditorGUILayout.TextField(scanFolder);
        if (GUILayout.Button("Tara", GUILayout.Width(70f))) ScanAudioFolder();
        if (GUILayout.Button("Seçili Klipleri Al", GUILayout.Width(120f))) LoadSelectedClipsIntoBatch();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // DSP Options
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("WAV Toplu DSP Ayarları", EditorStyles.boldLabel);
        int nextPreset = GUILayout.Toolbar(presetMode, new[] { "SFX Ön Ayarı", "Müzik / Döngü Ön Ayarı" }, GUILayout.Width(240f));
        if (nextPreset != presetMode)
        {
            presetMode = nextPreset;
            options = presetMode == 0 ? JamAudioProcessor.ProcessOptions.RecommendedSfx : JamAudioProcessor.ProcessOptions.RecommendedMusic;
        }
        EditorGUILayout.EndHorizontal();

        options.Normalize = EditorGUILayout.Toggle("Tepe Normalizasyonu (dB)", options.Normalize);
        if (options.Normalize) options.TargetPeakDb = EditorGUILayout.Slider("  Hedef Tepe (dB)", options.TargetPeakDb, -6f, -0.1f);
        options.TrimSilence = EditorGUILayout.Toggle("Baş / Son Sessizliği Kırp", options.TrimSilence);
        if (options.TrimSilence)
        {
            options.SilenceThresholdDb = EditorGUILayout.Slider("  Sessizlik Eşiği (dB)", options.SilenceThresholdDb, -70f, -24f);
            options.TrimPadMs = EditorGUILayout.Slider("  Güvenlik Payı (ms)", options.TrimPadMs, 0f, 40f);
        }
        options.ApplyEdgeFades = EditorGUILayout.Toggle("Tıkırtı Önleyici Kenar Solması", options.ApplyEdgeFades);
        if (options.ApplyEdgeFades) options.FadeMs = EditorGUILayout.Slider("  Solma Süresi (ms)", options.FadeMs, 1f, 30f);
        options.ForceMono = EditorGUILayout.Toggle("Mono'ya İndirge (3B SFX için önerilir)", options.ForceMono);

        EditorGUILayout.Space(4f);
        int selectedCount = clipEntries.Count(c => c.Selected);
        int selectedWavCount = clipEntries.Count(c => c.Selected && c.IsWav && string.IsNullOrEmpty(c.LoadError));
        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(selectedWavCount == 0))
        {
            if (GUILayout.Button($"Seçili {selectedWavCount} WAV'ı İşle (DSP)", GUILayout.Height(28f)))
                RunBatchDsp();
        }
        using (new EditorGUI.DisabledScope(selectedCount == 0))
        {
            if (GUILayout.Button($"Seçili {selectedCount} Klibe Jam Import Ayarlarını Uygula", GUILayout.Height(28f)))
                ApplyJamImportSettings();
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        if (clipEntries.Count == 0)
        {
            EditorGUILayout.HelpBox($"'{scanFolder}' içinde ses dosyası yok. AI veya kayıt seslerini _Game/Audio/SFX ya da _Game/Audio/Music içine atıp 'Tara'ya bas.", MessageType.Info);
            return;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Hepsini Seç", GUILayout.Width(90f))) foreach (ClipEntry c in clipEntries) c.Selected = true;
        if (GUILayout.Button("Seçimi Kaldır", GUILayout.Width(95f))) foreach (ClipEntry c in clipEntries) c.Selected = false;
        EditorGUILayout.LabelField($"Toplam {clipEntries.Count} klip ({selectedCount} seçili)", EditorStyles.miniLabel);
        EditorGUILayout.EndHorizontal();

        foreach (ClipEntry c in clipEntries)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            c.Selected = EditorGUILayout.Toggle(c.Selected, GUILayout.Width(18f));
            if (GUILayout.Button("▶", GUILayout.Width(26f))) JamStudioStyle.PlayClipPreview(c.Clip, false);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(Path.GetFileName(c.Path), EditorStyles.boldLabel);
            if (c.IsWav && string.IsNullOrEmpty(c.LoadError))
            {
                string info = $"{c.Metrics.DurationSeconds:0.00}s · {c.SampleRate} Hz · {(c.Channels == 1 ? "Mono" : c.Channels + "ch")} · Tepe {c.Metrics.PeakDb:0.0} dB · RMS {c.Metrics.RmsDb:0.0} dB";
                if (c.Metrics.LeadingSilenceSeconds > 0.03f || c.Metrics.TrailingSilenceSeconds > 0.05f)
                    info += $" · Sessizlik +{c.Metrics.LeadingSilenceSeconds * 1000f:0}ms / -{c.Metrics.TrailingSilenceSeconds * 1000f:0}ms";
                EditorGUILayout.LabelField(info, EditorStyles.miniLabel);
            }
            else if (!string.IsNullOrEmpty(c.LoadError))
            {
                EditorGUILayout.LabelField("WAV okunamadı: " + c.LoadError, EditorStyles.miniLabel);
            }
            else
            {
                EditorGUILayout.LabelField($"WAV dışı biçim (yalnız Import ayarı uygulanır) · {c.SampleRate} Hz · {c.Channels}ch", EditorStyles.miniLabel);
            }
            if (!string.IsNullOrEmpty(c.NameIssue))
                EditorGUILayout.LabelField("Ad uyarısı: " + c.NameIssue, EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            if (c.Metrics.Clipping) JamStudioStyle.DrawBadge("CLIP!", JamStudioStyle.ErrorColor, 48f);
            else if (!string.IsNullOrEmpty(c.NameIssue)) JamStudioStyle.DrawBadge("AD", JamStudioStyle.WarnColor, 38f);
            else if (c.IsWav) JamStudioStyle.DrawBadge("WAV", JamStudioStyle.OkColor, 42f);

            if (GUILayout.Button("Seç", GUILayout.Width(42f))) Selection.activeObject = c.Clip;
            EditorGUILayout.EndHorizontal();
        }
    }

    private void LoadSelectedClipsIntoBatch()
    {
        clipEntries.Clear();
        string root = JamStudioStyle.ProjectRoot;
        foreach (AudioClip clip in Selection.objects.OfType<AudioClip>())
        {
            string path = AssetDatabase.GetAssetPath(clip);
            bool isWav = path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);
            var entry = new ClipEntry
            {
                Path = path,
                Clip = clip,
                Selected = true,
                IsWav = isWav,
                Channels = clip.channels,
                SampleRate = clip.frequency,
                NameIssue = JamAudioProcessor.CheckAudioFileName(path),
            };
            if (isWav && File.Exists(Path.Combine(root, path)))
            {
                if (JamAudioProcessor.TryDecodeWav(File.ReadAllBytes(Path.Combine(root, path)), out JamAudioProcessor.WavData wav, out string err))
                    entry.Metrics = JamAudioProcessor.Analyze(wav, options.SilenceThresholdDb);
                else entry.LoadError = err;
            }
            clipEntries.Add(entry);
        }
    }

    private void RunBatchDsp()
    {
        string root = JamStudioStyle.ProjectRoot;
        int processed = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (ClipEntry c in clipEntries)
            {
                if (!c.Selected || !c.IsWav || !string.IsNullOrEmpty(c.LoadError)) continue;
                string full = Path.Combine(root, c.Path);
                if (!File.Exists(full)) continue;
                if (!JamAudioProcessor.TryDecodeWav(File.ReadAllBytes(full), out JamAudioProcessor.WavData wav, out _)) continue;
                JamAudioProcessor.WavData output = JamAudioProcessor.Process(wav, options);
                File.WriteAllBytes(full, JamAudioProcessor.EncodeWav16(output));
                processed++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();
        ScanAudioFolder();
        Debug.Log($"Ses Stüdyosu: {processed} WAV dosyası işlendi.");
    }

    private void ApplyJamImportSettings()
    {
        int updated = 0;
        foreach (ClipEntry c in clipEntries)
        {
            if (!c.Selected) continue;
            var importer = AssetImporter.GetAtPath(c.Path) as AudioImporter;
            if (importer == null) continue;
            bool isMusic = c.Path.IndexOf("/Music/", StringComparison.OrdinalIgnoreCase) >= 0 || c.Clip.name.StartsWith("MUS_");
            bool isLong = c.Clip.length > 5f;
            importer.forceToMono = !isMusic;
            importer.loadInBackground = isMusic;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (isMusic)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            else if (isLong)
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.75f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.PCM;
                s.quality = 1f;
            }
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
            updated++;
        }
        Debug.Log($"Ses Stüdyosu: {updated} ses dosyasının Import ayarları uygulandı.");
    }

    // ------------------------------------------------------------------ TAB 3: MUSIC & SURFACES
    private void RefreshMusicSets()
    {
        musicSets.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:MusicSet"))
        {
            var set = AssetDatabase.LoadAssetAtPath<MusicSet>(AssetDatabase.GUIDToAssetPath(guid));
            if (set != null) musicSets.Add(set);
        }
    }

    private void DrawMusicAndSurfaceTab()
    {
        JamStudioStyle.DrawSection("Müzik Setleri ve Katman Senkron Doğrulaması");

        EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
        newMusicSetName = EditorGUILayout.TextField("Yeni Müzik Seti (MSET_)", newMusicSetName);
        if (GUILayout.Button("3 Katmanlı Set Oluştur", GUILayout.Width(165f))) CreateMusicSet();
        if (GUILayout.Button("Yenile", GUILayout.Width(60f))) RefreshMusicSets();
        EditorGUILayout.EndHorizontal();

        foreach (MusicSet set in musicSets)
        {
            if (set == null) continue;
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(set.name, EditorStyles.boldLabel);
            bool synced = IsMusicSetSynced(set, out string syncMsg);
            JamStudioStyle.DrawBadge(synced ? "SENKRON" : "UYUMSUZ", synced ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor, 76f);
            if (GUILayout.Button("Seç", GUILayout.Width(45f))) Selection.activeObject = set;
            EditorGUILayout.EndHorizontal();

            if (!synced) EditorGUILayout.HelpBox(syncMsg, MessageType.Warning);

            if (set.layers != null)
            {
                foreach (MusicSet.Layer layer in set.layers)
                {
                    if (layer == null) continue;
                    EditorGUILayout.BeginHorizontal();
                    using (new EditorGUI.DisabledScope(layer.clip == null))
                    {
                        if (GUILayout.Button("▶", GUILayout.Width(26f))) JamStudioStyle.PlayClipPreview(layer.clip, true);
                    }
                    EditorGUILayout.LabelField(layer.name, GUILayout.Width(95f));
                    DrawLevelPill("Sakin 0", layer.ActiveAt(0));
                    DrawLevelPill("Gerilim 1", layer.ActiveAt(1));
                    DrawLevelPill("Çatışma 2", layer.ActiveAt(2));
                    string clipInfo = layer.clip != null ? $"{layer.clip.name} ({layer.clip.length:0.00}s)" : "KLİP YOK";
                    EditorGUILayout.LabelField(clipInfo, EditorStyles.miniLabel);
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndVertical();
        }

        // Surface Audio tester
        JamStudioStyle.DrawSection("Yüzey Sesleri (SurfaceAudio) ve Malzeme Adı Testi");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        surfaceTestMaterial = EditorGUILayout.TextField("Malzeme adını dene", surfaceTestMaterial);
        bool matched = SurfaceAudio.Match(surfaceTestMaterial, out SurfaceType detected);
        JamStudioStyle.DrawBadge(matched ? detected.ToString() : "Varsayılan: Concrete",
            matched ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor, 145f);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField("Malzeme veya fizik malzemesi adı bu kelimeleri içerirse adım/isabet sesi otomatik değişir.", JamStudioStyle.MiniWrap);

        SurfaceAudio surfaces = SurfaceAudio.Active;
        if (surfaces != null)
        {
            EditorGUILayout.Space(4f);
            foreach (SurfaceAudio.Entry entry in surfaces.entries)
            {
                if (entry == null) continue;
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.LabelField(entry.type.ToString(), EditorStyles.boldLabel, GUILayout.Width(80f));
                using (new EditorGUI.DisabledScope(entry.footstep == null || !entry.footstep.HasClips))
                {
                    if (GUILayout.Button("Adım ▶", GUILayout.Width(68f)))
                        JamStudioStyle.PlayClipPreview(entry.footstep.PickClip(n => rng.Next(n)));
                }
                using (new EditorGUI.DisabledScope(entry.impact == null || !entry.impact.HasClips))
                {
                    if (GUILayout.Button("İsabet ▶", GUILayout.Width(72f)))
                        JamStudioStyle.PlayClipPreview(entry.impact.PickClip(n => rng.Next(n)));
                }
                EditorGUILayout.LabelField(entry.keywords, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }
            if (GUILayout.Button("JamKitSurfaces Dosyasını Inspector'da Aç"))
                Selection.activeObject = surfaces;
        }
        else
        {
            EditorGUILayout.HelpBox("Resources/JamKitSurfaces bulunamadı. Kurulum → Ses temelini kur çalıştır.", MessageType.Warning);
        }
        EditorGUILayout.EndVertical();
    }

    private static void DrawLevelPill(string label, bool active)
    {
        JamStudioStyle.DrawBadge(label, active ? JamStudioStyle.InfoColor : new Color(0.5f, 0.5f, 0.5f, 0.5f), 68f);
    }

    private void CreateMusicSet()
    {
        string safe = JamStudioStyle.SanitizeAscii(newMusicSetName, "AnaTema");
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Audio/Music");
        string path = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Audio/Music/MSET_{safe}.asset");
        var set = CreateInstance<MusicSet>();
        set.layers = new[]
        {
            new MusicSet.Layer { name = "Zemin", volume = 0.7f, minLevel = 0, maxLevel = 3 },
            new MusicSet.Layer { name = "Gerilim", volume = 0.55f, minLevel = 1, maxLevel = 3 },
            new MusicSet.Layer { name = "Catisma", volume = 0.65f, minLevel = 2, maxLevel = 3 },
        };
        set.victoryStinger = JamKitAudioSetup.Cue("Kazanma");
        set.defeatStinger = JamKitAudioSetup.Cue("Kaybetme");
        AssetDatabase.CreateAsset(set, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = set;
        EditorGUIUtility.PingObject(set);
        RefreshMusicSets();
    }

    public static bool IsMusicSetSynced(MusicSet set, out string message)
    {
        message = "";
        if (set == null || set.layers == null || set.layers.Length == 0)
        {
            message = "Hiç katman yok.";
            return false;
        }
        float? refLen = null;
        int? refRate = null;
        foreach (MusicSet.Layer layer in set.layers)
        {
            if (layer == null || layer.clip == null)
            {
                message = $"'{layer?.name ?? "?"}' katmanında ses klibi eksik.";
                return false;
            }
            if (refLen == null)
            {
                refLen = layer.clip.length;
                refRate = layer.clip.frequency;
            }
            else
            {
                if (Mathf.Abs(layer.clip.length - refLen.Value) > 0.05f)
                {
                    message = $"Katman uzunlukları farklı ({refLen.Value:0.00}s vs {layer.clip.length:0.00}s). Müzik Yönetmeni senkron kayar!";
                    return false;
                }
                if (layer.clip.frequency != refRate.Value)
                {
                    message = $"Örnekleme hızları farklı ({refRate.Value} Hz vs {layer.clip.frequency} Hz).";
                    return false;
                }
            }
        }
        return true;
    }

    // ------------------------------------------------------------------ TAB 4: AUDIT & GUIDE
    private void RunAudit()
    {
        auditIssues.Clear();

        // 1. AudioListener count in active scene
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (listeners.Length > 1)
        {
            auditIssues.Add(new AuditIssue
            {
                Severity = MessageType.Error,
                Title = $"Sahnede {listeners.Length} adet AudioListener var",
                Detail = "Birden fazla AudioListener konsolda sürekli uyarı üretir ve 3B sesi bozar. Yalnız ana kamerada (veya oyuncuda) kalsın.",
                Target = listeners[0],
            });
        }

        // 2. AudioSources bypassing mixer
        foreach (AudioSource src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (src.outputAudioMixerGroup == null)
            {
                auditIssues.Add(new AuditIssue
                {
                    Severity = MessageType.Warning,
                    Title = $"Mixer'a bağlı olmayan AudioSource: {src.gameObject.name}",
                    Detail = "Ayarlar menüsündeki ses kaydırıcıları bu kaynağı kısmayacaktır. JamKit_Mixer gruplarından birini bağla veya SoundEmitter kullan.",
                    Target = src.gameObject,
                });
            }
        }

        // 3. MusicSet sync checks
        foreach (string guid in AssetDatabase.FindAssets("t:MusicSet"))
        {
            var set = AssetDatabase.LoadAssetAtPath<MusicSet>(AssetDatabase.GUIDToAssetPath(guid));
            if (!IsMusicSetSynced(set, out string msg))
            {
                auditIssues.Add(new AuditIssue
                {
                    Severity = MessageType.Warning,
                    Title = $"Müzik Seti uyarısı: {set.name}",
                    Detail = msg,
                    Target = set,
                });
            }
        }

        // 4. Empty SoundCues
        foreach (string guid in AssetDatabase.FindAssets("t:SoundCue"))
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(guid));
            if (cue != null && (cue.clips == null || cue.clips.Length == 0 || cue.clips.All(c => c == null)))
            {
                auditIssues.Add(new AuditIssue
                {
                    Severity = MessageType.Warning,
                    Title = $"Boş Ses Tanımı: {cue.name}",
                    Detail = "Hiç ses klibi atanmamış, çağrıldığında sessiz kalır.",
                    Target = cue,
                });
            }
        }

        // 5. Naming check in _Game/Audio
        if (AssetDatabase.IsValidFolder("Assets/_Game/Audio"))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string issue = JamAudioProcessor.CheckAudioFileName(path);
                if (issue != null)
                {
                    auditIssues.Add(new AuditIssue
                    {
                        Severity = MessageType.Warning,
                        Title = $"Adlandırma uyarısı: {Path.GetFileName(path)}",
                        Detail = issue,
                        Target = AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                    });
                }
            }
        }
    }

    private void DrawAuditTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Ses Denetimi ({auditIssues.Count} bulgu)", JamStudioStyle.Header);
        if (GUILayout.Button("Yeniden Denetle", GUILayout.Width(130f))) RunAudit();
        EditorGUILayout.EndHorizontal();

        if (auditIssues.Count == 0)
        {
            EditorGUILayout.HelpBox("Harika! Aktif sahnede ve ses varlıklarında önemli bir sorun bulunmadı.", MessageType.Info);
        }
        else
        {
            foreach (AuditIssue issue in auditIssues)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                EditorGUILayout.BeginVertical();
                EditorGUILayout.LabelField(issue.Title, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(issue.Detail, JamStudioStyle.MiniWrap);
                EditorGUILayout.EndVertical();
                if (issue.Target != null && GUILayout.Button("Seç", GUILayout.Width(48f)))
                {
                    Selection.activeObject = issue.Target;
                    EditorGUIUtility.PingObject(issue.Target);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        JamStudioStyle.DrawSection("Jam Ses Sorumlusu Hızlı Akış Rehberi");
        EditorGUILayout.HelpBox(
            "1) Yeni SFX veya AI seslerini Assets/_Game/Audio/SFX/ altına SFX_<Kategori>_<Ad>.wav diye koy.\n" +
            "2) 'Toplu İşleyici (A6)' sekmesinde Tara → DSP İşle (Normalizasyon + Sessizlik Kırpma + 5ms Solma + Mono) → Import Ayarlarını Uygula.\n" +
            "3) 'Ses Bankası' sekmesinde 'Yer tutucular' filtresini aç ve her Cue_'nun klibini kendi gerçeğiyle sürükle-bırak değiştir (kod ve sahne bağlantıları bozulmaz!).\n" +
            "4) Müzik için 3 aynı uzunlukta döngü (Zemin / Gerilim / Çatışma) dışa aktar, 'Müzik & Yüzeyler' sekmesinden MSET_ oluşturup senkron kontrolünden geçir.",
            MessageType.None);
    }
}
