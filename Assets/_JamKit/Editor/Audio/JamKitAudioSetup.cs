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
    private static readonly (string preset, string name, float volume)[] Generated =
    {
        ("Nişancı/Patlama", "Patlama", 0.9f),
        ("Nişancı/Roket fırlatma", "Roket_Ates", 0.8f),
        ("Nişancı/Dipçik", "Dipcik", 0.7f),
        ("Nişancı/Bomba sekmesi", "Bomba_Sekme", 0.6f),
    };

    [MenuItem("Tools/Hadebameyi/Kurulum/Ses temelini kur")]
    public static void Apply()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ?? CreateMixer();
        EnsureConfig(mixer);
        CreatePlaceholderCues();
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
        string root = Directory.GetParent(Application.dataPath).FullName;
        foreach ((string preset, string name, float volume) in Generated)
        {
            string wav = $"{PlaceholderFolder}/SFX_Yer_{name}.wav";
            if (!File.Exists(Path.Combine(root, wav)))
            {
                SfxPatch patch = SfxPresets.Get(preset);
                float[] samples = SfxSynth.Render(patch);
                File.WriteAllBytes(Path.Combine(root, wav), SfxSynth.ToWav(samples));
                AssetDatabase.ImportAsset(wav, ImportAssetOptions.ForceSynchronousImport);
                SfxLabWindow.ConfigureImporter(wav, patch, samples.Length);
            }
            string cuePath = $"{CueFolder}/Cue_{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath) != null) continue;
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
            cue.clips = clip != null ? new[] { clip } : new AudioClip[0];
            cue.volume = volume;
            cue.spatialBlend = 1f;
            AssetDatabase.CreateAsset(cue, cuePath);
        }
    }
}
