using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays SoundCues through a pool of AudioSources routed to the kit mixer. Also owns music
/// (crossfade, ducking) and bus volumes. Pausing the run pauses world sounds; UI keeps playing.
/// </summary>
public sealed class AudioService : MonoBehaviour
{
    private static AudioService instance;
    private AudioConfig config;
    private readonly List<AudioSource> pool = new List<AudioSource>();
    private readonly Dictionary<AudioSource, Transform> following = new Dictionary<AudioSource, Transform>();
    private AudioSource musicA, musicB;
    private float musicVolume = 1f, duckAmount, duckUntil;
    private bool usingA = true;
    private float fadeTime, fadeElapsed = 1f, fadeTarget = 1f;
    private System.Random random = new System.Random(12345);

    private static AudioService Instance
    {
        get
        {
            if (instance == null && Application.isPlaying)
            {
                var go = new GameObject("[AudioService]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<AudioService>();
            }
            return instance;
        }
    }

    public static AudioConfig Config => Instance != null ? Instance.config : null;

    private void Awake()
    {
        config = Resources.Load<AudioConfig>(AudioConfig.ResourcePath);
        if (config == null) Debug.LogWarning("AudioService: Resources/JamKitAudioConfig bulunamadı; sesler mixer'sız çalar.");
        musicA = CreateSource("Muzik_A", AudioBus.Music);
        musicB = CreateSource("Muzik_B", AudioBus.Music);
        GameLoop.StateChanged += OnStateChanged;
    }

    private void Start() => GameSettings.Apply();

    private void OnDestroy()
    {
        GameLoop.StateChanged -= OnStateChanged;
        if (instance == this) instance = null;
    }

    /// <summary>Plays a cue at a world position (or attached to 'follow'). Returns the source, or null.</summary>
    public static AudioSource Play(SoundCue cue, Vector3 position, Transform follow = null)
    {
        AudioService s = Instance;
        return s != null ? s.PlayInternal(cue, position, follow) : null;
    }

    /// <summary>
    /// A footstep (or other frequent sound) of someone else at a position: always 3D, scaled in volume,
    /// and outside the cue's cooldown so many walkers do not swallow each other's (or the player's) steps.
    /// </summary>
    public static AudioSource PlayStep(SoundCue cue, Vector3 position, float volumeScale = 1f)
    {
        AudioService s = Instance;
        if (s == null || cue == null) return null;
        float last = cue.lastPlayTime;
        AudioSource source = s.PlayInternal(cue, position, null, false, true);
        cue.lastPlayTime = last;
        if (source != null)
        {
            source.spatialBlend = 1f;
            source.volume *= volumeScale;
        }
        return source;
    }

    /// <summary>Plays a cue without position (UI, stingers, the player's own sounds).</summary>
    public static AudioSource Play2D(SoundCue cue)
    {
        AudioService s = Instance;
        return s != null ? s.PlayInternal(cue, Vector3.zero, null, true) : null;
    }

    public static void Stop(AudioSource source)
    {
        if (source != null) source.Stop();
    }

    /// <summary>Crossfades to a new music cue (null fades out).</summary>
    public static void PlayMusic(SoundCue cue, float fadeSeconds = 1.5f)
    {
        AudioService s = Instance;
        if (s != null) s.CrossfadeTo(cue, fadeSeconds);
    }

    /// <summary>Lowers music by 'amount' (0..1) for a while (explosions, dialogue).</summary>
    public static void DuckMusic(float amount, float seconds)
    {
        AudioService s = Instance;
        if (s == null) return;
        s.duckAmount = Mathf.Clamp01(amount);
        s.duckUntil = Time.unscaledTime + seconds;
    }

    /// <summary>Current music multiplier from DuckMusic (1 = not ducked). MusicDirector applies it too.</summary>
    public static float MusicDuck => instance != null && Time.unscaledTime < instance.duckUntil ? 1f - instance.duckAmount : 1f;

    /// <summary>Sets a bus (or master when null) volume, 0..1 linear.</summary>
    public static void SetVolume(AudioBus? bus, float linear)
    {
        AudioConfig c = Config;
        if (c != null && c.mixer != null) c.mixer.SetFloat(AudioConfig.VolumeParameter(bus), LinearToDecibel(linear));
    }

    public static float LinearToDecibel(float linear) => linear <= 0.0001f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(linear));

    private AudioSource PlayInternal(SoundCue cue, Vector3 position, Transform follow, bool force2D = false, bool ignoreCooldown = false)
    {
        if (cue == null || !cue.HasClips) return null;
        // The cooldown stops one-shots from stacking; loops (sirens, hums) may start together.
        if (!ignoreCooldown && !cue.loop && Time.unscaledTime - cue.lastPlayTime < cue.cooldown) return null;
        AudioSource source = Take(cue.priority);
        if (source == null) return null;
        cue.lastPlayTime = Time.unscaledTime;
        source.clip = cue.PickClip(n => random.Next(n));
        source.outputAudioMixerGroup = config != null ? config.GroupFor(cue.bus) : null;
        source.volume = cue.RandomVolume((float)random.NextDouble());
        source.pitch = cue.RandomPitch((float)random.NextDouble());
        source.loop = cue.loop;
        source.priority = cue.priority;
        source.spatialBlend = force2D ? 0f : cue.spatialBlend;
        source.minDistance = cue.minDistance;
        source.maxDistance = cue.maxDistance;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.dopplerLevel = 0f;
        source.ignoreListenerPause = cue.bus == AudioBus.Ui;
        source.transform.position = follow != null ? follow.position : position;
        if (follow != null) following[source] = follow;
        else following.Remove(source);
        source.Play();
        return source;
    }

    private AudioSource Take(int priority)
    {
        foreach (AudioSource s in pool)
            if (!s.isPlaying && !(AudioListener.pause && s.time > 0f)) return s;
        int voices = config != null ? config.voices : 32;
        if (pool.Count < voices)
        {
            AudioSource created = CreateSource("Ses_" + pool.Count, AudioBus.Sfx);
            pool.Add(created);
            return created;
        }
        AudioSource worst = null;
        foreach (AudioSource s in pool)
            if (!s.loop && (worst == null || s.priority > worst.priority)) worst = s;
        return worst != null && worst.priority >= priority ? worst : null;
    }

    private AudioSource CreateSource(string name, AudioBus bus)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = config != null ? config.GroupFor(bus) : null;
        if (bus == AudioBus.Music)
        {
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.ignoreListenerPause = true;
        }
        return source;
    }

    private void CrossfadeTo(SoundCue cue, float seconds)
    {
        AudioSource next = usingA ? musicB : musicA;
        usingA = !usingA;
        if (cue != null && cue.HasClips)
        {
            next.clip = cue.PickClip(n => random.Next(n));
            next.volume = 0f;
            next.Play();
            musicVolume = cue.volume;
        }
        else
        {
            next.Stop();
        }
        fadeTime = Mathf.Max(0.01f, seconds);
        fadeElapsed = 0f;
        fadeTarget = cue != null ? 1f : 0f;
    }

    private void Update()
    {
        foreach (KeyValuePair<AudioSource, Transform> pair in following)
            if (pair.Value != null && pair.Key.isPlaying) pair.Key.transform.position = pair.Value.position;

        fadeElapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(fadeElapsed / Mathf.Max(0.01f, fadeTime));
        float duck = Time.unscaledTime < duckUntil ? 1f - duckAmount : 1f;
        AudioSource current = usingA ? musicA : musicB;
        AudioSource previous = usingA ? musicB : musicA;
        current.volume = Mathf.Lerp(0f, musicVolume * fadeTarget, t) * duck;
        previous.volume = Mathf.Lerp(previous.volume, 0f, t);
        if (t >= 1f && previous.isPlaying) previous.Stop();
    }

    private void OnStateChanged(RunState previous, RunState next)
    {
        AudioListener.pause = next == RunState.Paused;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        AudioListener.pause = false;
    }
}
