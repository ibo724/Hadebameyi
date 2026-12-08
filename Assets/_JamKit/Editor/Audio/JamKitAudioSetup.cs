using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Creates the kit AudioMixer (Master → Music, SFX, Ambient, UI with exposed volumes), the
/// Resources AudioConfig, and placeholder SoundCues made from the Villa synthesized sounds.
/// Unity has no public mixer-authoring API, so the mixer is built through the editor's
/// internal AudioMixerController; if that ever fails, build it by hand (see Kit Rehberi).
/// </summary>
public static class JamKitAudioSetup
{
    public const string MixerPath = "Assets/_JamKit/Audio/JamKit_Mixer.mixer";
    public const string ConfigPath = "Assets/_JamKit/Resources/JamKitAudioConfig.asset";
    public const string PlaceholderFolder = "Assets/_JamKit/Audio/Placeholder";
    public const string CueFolder = "Assets/_JamKit/Audio/Cues";
    private const string VillaAudio = "Assets/_LevelProject/FPS/Audio/Generated/";

    private static readonly (string source, string name, AudioBus bus, bool loop, float spatial)[] Placeholders =
    {
        ("VO_Generated_00_CarbineShot", "Silah_Ates", AudioBus.Sfx, false, 0f),
        ("VO_Generated_01_Reload", "Silah_Doldur", AudioBus.Sfx, false, 0f),
        ("VO_Generated_02_Hurt", "Oyuncu_Hasar", AudioBus.Sfx, false, 0f),
        ("VO_Generated_03_DataCollected", "Gorev_Tamam", AudioBus.Ui, false, 0f),
        ("VO_Generated_04_Pickup", "Toplama", AudioBus.Sfx, false, 0f),
        ("VO_Generated_05_EmptyTrigger", "Silah_Bos", AudioBus.Sfx, false, 0f),
        ("VO_Generated_06_Footstep", "Adim", AudioBus.Sfx, false, 0f),
        ("VO_Generated_07_GuardAlert", "Dusman_Uyari", AudioBus.Sfx, false, 1f),
        ("VO_Generated_08_Success", "Kazanma", AudioBus.Ui, false, 0f),
        ("VO_Generated_09_Failure", "Kaybetme", AudioBus.Ui, false, 0f),
        ("VO_Generated_10_HitConfirmation", "Isabet", AudioBus.Ui, false, 0f),
        ("VO_Generated_11_DoorMechanism", "Kapi", AudioBus.Sfx, false, 1f),
        ("VO_Generated_12_ReloadReady", "Silah_Hazir", AudioBus.Sfx, false, 0f),
        ("VO_Generated_13_SoftFootstep", "Adim_Yumusak", AudioBus.Sfx, false, 0f),
        ("VO_Generated_Ambience_GardenWind_Loop", "Amb_Ruzgar", AudioBus.Ambient, true, 0f),
        ("VO_Generated_Ambience_PoolWater_Loop", "Amb_Su", AudioBus.Ambient, true, 1f),
    };

    // Placeholders the Villa set lacks, rendered from SFX Lab presets (recipe kept in the .meta).
    // takes > 1 writes _01.._NN variations into one cue; spatial 0 = the player's own sounds.
    private static readonly (string preset, string name, float volume, int takes, float spatial)[] Generated =
    {
        ("Nişancı/Patlama", "Patlama", 0.9f, 1, 1f),
        ("Nişancı/Roket fırlatma", "Roket_Ates", 0.8f, 1, 1f),
        ("Nişancı/Dipçik", "Dipcik", 0.7f, 1, 1f),
        ("Nişancı/Bomba sekmesi", "Bomba_Sekme", 0.6f, 1, 1f),
        ("Yüzey/Adım metal", "Adim_Metal", 0.45f, 3, 0f),
        ("Yüzey/Adım ahşap", "Adim_Ahsap", 0.45f, 3, 0f),
        ("Yüzey/Adım çim", "Adim_Cim", 0.45f, 3, 0f),
        ("Yüzey/Adım su", "Adim_Su", 0.45f, 3, 0f),
        ("Yüzey/İsabet beton", "Isabet_Beton", 0.6f, 2, 1f),
        ("Yüzey/İsabet metal", "Isabet_Metal", 0.55f, 2, 1f),
        ("Yüzey/İsabet ahşap", "Isabet_Ahsap", 0.6f, 2, 1f),
        ("Yüzey/İsabet toprak", "Isabet_Toprak", 0.6f, 2, 1f),
        ("Yüzey/İsabet su", "Isabet_Su", 0.6f, 2, 1f),
        ("Nişancı/Ete isabet", "Isabet_Et", 0.6f, 2, 1f),
        ("Nişancı/Tabanca", "Atis_Tabanca", 0.8f, 3, 0f),
        ("Nişancı/Magnum", "Atis_Magnum", 0.95f, 3, 0f),
        ("Nişancı/Pompalı", "Atis_Pompali", 0.9f, 3, 0f),
        ("Nişancı/Tüfek", "Atis_Taramali", 0.75f, 3, 0f),
        ("Nişancı/Keskin nişancı", "Atis_Sniper", 1f, 2, 0f),
        ("Nişancı/Pompa çekme", "Pompa", 0.7f, 1, 0f),
        ("Nişancı/Sürgü çekme", "Surgu", 0.7f, 1, 0f),
        ("Nişancı/Şarjör çıkar", "Sarjor_Cikar", 0.6f, 1, 0f),
        ("Nişancı/Şarjör tak", "Sarjor_Tak", 0.65f, 1, 0f),
        ("Nişancı/Fişek sürme", "Fisek_Sur", 0.6f, 2, 0f),
        ("Nişancı/Bıçak savurma", "Bicak_Savur", 0.6f, 3, 0f),
        ("Nişancı/Bıçak saplama", "Bicak_Saplama", 0.8f, 2, 0f),
        ("Nişancı/Kafa vuruşu", "Isabet_Kafa", 0.75f, 2, 0f),
        ("Nişancı/Öldürme onayı", "Oldurme", 0.7f, 1, 0f),
        ("Nişancı/Parçalanma", "Parcalanma", 0.85f, 2, 1f),
        ("Oyuncu/Kalp atışı", "Kalp_Atisi", 0.8f, 1, 0f),
        ("Düşman/Mermi vızıltısı", "Vizilti", 0.75f, 3, 1f),
        ("Düşman/Telsiz cızırtısı", "Telsiz", 0.4f, 3, 1f),
        ("Dünya/Fener düğmesi", "Fener_Dugme", 0.5f, 1, 0f),
        ("Dünya/Elektrik cızırtısı", "Elektrik", 0.5f, 2, 1f),
        ("Dünya/Siren döngüsü", "Siren", 0.45f, 1, 1f),
    };

    public const string SurfacePath = "Assets/_JamKit/Resources/JamKitSurfaces.asset";
    public const string MusicSetPath = "Assets/_JamKit/Audio/MSET_Yer_Nisanci.asset";

    [MenuItem("Tools/Hadebameyi/Kurulum/Ses temelini kur")]
    public static void Apply()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ?? CreateMixer();
        EnsureConfig(mixer);
        CreatePlaceholderCues();
        CreateSurfaceAudio();
        CreateMusicSet();
        AssetDatabase.SaveAssets();
    }

    public static SoundCue Cue(string name) => AssetDatabase.LoadAssetAtPath<SoundCue>($"{CueFolder}/Cue_{name}.asset");

    private static AudioMixer CreateMixer()
    {
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Audio");
        Assembly editor = typeof(Editor).Assembly;
        Type controllerType = editor.GetType("UnityEditor.Audio.AudioMixerController", true);
        Type groupType = editor.GetType("UnityEditor.Audio.AudioMixerGroupController", true);
        Type pathType = editor.GetType("UnityEditor.Audio.AudioGroupParameterPath", true);
        Type exposedType = editor.GetType("UnityEditor.Audio.ExposedAudioParameter", true);
        const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        object controller = controllerType.GetMethod("CreateMixerControllerAtPath", any).Invoke(null, new object[] { MixerPath });
        object master = controllerType.GetProperty("masterGroup", any).GetValue(controller);
        MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup", any);
        MethodInfo addChild = controllerType.GetMethod("AddChildToParent", any);
        MethodInfo volumeGuid = groupType.GetMethod("GetGUIDForVolume", any);
        MethodInfo expose = controllerType.GetMethod("AddExposedParameter", any);
        ConstructorInfo pathCtor = pathType.GetConstructors(any).First(c => c.GetParameters().Length == 2);

        var exposedNames = new System.Collections.Generic.List<(GUID guid, string name)>();
        void Expose(object group, string name)
        {
            var guid = (GUID)volumeGuid.Invoke(group, null);
            expose.Invoke(controller, new[] { pathCtor.Invoke(new[] { group, (object)guid }) });
            exposedNames.Add((guid, name));
        }

        Expose(master, AudioConfig.VolumeParameter(null));
        foreach (AudioBus bus in new[] { AudioBus.Music, AudioBus.Sfx, AudioBus.Ambient, AudioBus.Ui })
        {
            string groupName = bus == AudioBus.Sfx ? "SFX" : bus == AudioBus.Ui ? "UI" : bus.ToString();
            object group = createGroup.Invoke(controller, new object[] { groupName, false });
            addChild.Invoke(controller, new[] { group, master });
            Expose(group, AudioConfig.VolumeParameter(bus));
        }

        PropertyInfo exposedProperty = controllerType.GetProperty("exposedParameters", any);
        var parameters = (Array)exposedProperty.GetValue(controller);
        FieldInfo guidField = exposedType.GetField("guid", any);
        FieldInfo nameField = exposedType.GetField("name", any);
        for (int i = 0; i < parameters.Length; i++)
        {
            object p = parameters.GetValue(i);
            var guid = (GUID)guidField.GetValue(p);
            foreach ((GUID g, string n) in exposedNames)
                if (g == guid) nameField.SetValue(p, n);
            parameters.SetValue(p, i);
        }
        exposedProperty.SetValue(controller, parameters);
        EditorUtility.SetDirty((UnityEngine.Object)controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(MixerPath);
        return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
    }

    private static void EnsureConfig(AudioMixer mixer)
    {
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
        var config = AssetDatabase.LoadAssetAtPath<AudioConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<AudioConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }
        config.mixer = mixer;
        config.music = Group(mixer, "Music");
        config.sfx = Group(mixer, "SFX");
        config.ambient = Group(mixer, "Ambient");
        config.ui = Group(mixer, "UI");
        EditorUtility.SetDirty(config);
    }

    private static AudioMixerGroup Group(AudioMixer mixer, string name) =>
        mixer == null ? null : mixer.FindMatchingGroups("Master/" + name).FirstOrDefault();

    private static void CreatePlaceholderCues()
    {
        JamKitEditorUtil.EnsureFolder(PlaceholderFolder);
        JamKitEditorUtil.EnsureFolder(CueFolder);
        foreach ((string source, string name, AudioBus bus, bool loop, float spatial) in Placeholders)
        {
            string wav = $"{PlaceholderFolder}/SFX_Yer_{name}.wav";
            if (!File.Exists(wav)) AssetDatabase.CopyAsset(VillaAudio + source + ".wav", wav);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
            string cuePath = $"{CueFolder}/Cue_{name}.asset";
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath);
            if (cue != null) continue;
            cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.clips = clip != null ? new[] { clip } : new AudioClip[0];
            cue.bus = bus;
            cue.loop = loop;
            cue.spatialBlend = spatial;
            cue.volume = loop ? 0.35f : 0.8f;
            if (name.StartsWith("Adim")) cue.volume = 0.45f;
            AssetDatabase.CreateAsset(cue, cuePath);
        }
        foreach ((string preset, string name, float volume, int takes, float spatial) in Generated)
        {
            var clips = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < takes; i++)
            {
                AudioClip clip = Placeholder(preset, takes > 1 ? $"SFX_Yer_{name}_{i + 1:00}" : $"SFX_Yer_{name}", i);
                if (clip != null) clips.Add(clip);
            }
            string cuePath = $"{CueFolder}/Cue_{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath) != null) continue;
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.clips = clips.ToArray();
            cue.volume = volume;
            cue.spatialBlend = spatial;
            cue.pitchVariance = takes > 1 ? 0.08f : 0.06f;
            cue.loop = SfxPresets.Get(preset)?.loop ?? false;
            if (cue.loop) cue.pitchVariance = 0f;
            AssetDatabase.CreateAsset(cue, cuePath);
        }
    }

    /// <summary>Renders an SFX Lab preset (take 0 as is, later takes mutated) into the placeholder folder once.</summary>
    private static AudioClip Placeholder(string preset, string file, int take)
    {
        string wav = $"{PlaceholderFolder}/{file}.wav";
        string root = Directory.GetParent(Application.dataPath).FullName;
        if (!File.Exists(Path.Combine(root, wav)))
        {
            SfxPatch patch = SfxPresets.Get(preset);
            if (patch == null)
            {
                Debug.LogError($"Ses temeli: '{preset}' ön ayarı yok.");
                return null;
            }
            if (take > 0) patch = SfxPresets.Mutate(patch, patch.seed + take * 7919, 0.06f);
            float[] samples = SfxSynth.Render(patch);
            File.WriteAllBytes(Path.Combine(root, wav), SfxSynth.ToWav(samples));
            AssetDatabase.ImportAsset(wav, ImportAssetOptions.ForceSynchronousImport);
            SfxLabWindow.ConfigureImporter(wav, patch, samples.Length);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
    }

    private static void CreateSurfaceAudio()
    {
        var surfaces = AssetDatabase.LoadAssetAtPath<SurfaceAudio>(SurfacePath);
        if (surfaces != null) return;
        surfaces = ScriptableObject.CreateInstance<SurfaceAudio>();
        SurfaceAudio.Entry Entry(SurfaceType type, string step, string impact, string land = null)
        {
            string words = "";
            foreach ((SurfaceType t, string w) in SurfaceAudio.DefaultKeywords) if (t == type) words = w;
            return new SurfaceAudio.Entry { type = type, footstep = Cue(step), impact = Cue(impact), land = land != null ? Cue(land) : null, keywords = words };
        }
        surfaces.entries = new[]
        {
            Entry(SurfaceType.Concrete, "Adim", "Isabet_Beton", "Adim_Yumusak"),
            Entry(SurfaceType.Metal, "Adim_Metal", "Isabet_Metal"),
            Entry(SurfaceType.Wood, "Adim_Ahsap", "Isabet_Ahsap"),
            Entry(SurfaceType.Grass, "Adim_Cim", "Isabet_Toprak"),
            Entry(SurfaceType.Water, "Adim_Su", "Isabet_Su"),
            Entry(SurfaceType.Soft, "Adim_Yumusak", "Isabet_Toprak"),
        };
        surfaces.characterImpact = Cue("Isabet_Et");
        AssetDatabase.CreateAsset(surfaces, SurfacePath);
        SurfaceAudio.ClearCache();
    }

    private static void CreateMusicSet()
    {
        if (AssetDatabase.LoadAssetAtPath<MusicSet>(MusicSetPath) != null) return;
        var set = ScriptableObject.CreateInstance<MusicSet>();
        set.layers = new[]
        {
            new MusicSet.Layer { name = "Zemin", clip = Placeholder("Müzik katmanı/Zemin (100 BPM, Am–F)", "MUS_Yer_Zemin", 0), volume = 0.7f, minLevel = 0 },
            new MusicSet.Layer { name = "Gerilim", clip = Placeholder("Müzik katmanı/Gerilim (100 BPM, Am–F)", "MUS_Yer_Gerilim", 0), volume = 0.55f, minLevel = 1 },
            new MusicSet.Layer { name = "Catisma", clip = Placeholder("Müzik katmanı/Çatışma (100 BPM, Am–F)", "MUS_Yer_Catisma", 0), volume = 0.6f, minLevel = 2 },
        };
        set.victoryStinger = Cue("Kazanma");
        set.defeatStinger = Cue("Kaybetme");
        AssetDatabase.CreateAsset(set, MusicSetPath);
    }
}
