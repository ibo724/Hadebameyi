using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Layered (vertical) music: every layer of a MusicSet loops in sync and fades in or out with the
/// intensity level. Level = the highest of: base level, music zones and LD zones the player is in,
/// nearby enemies (searching/alert = 1, alert/combat = 2, held a few seconds after they calm down)
/// and HoldLevel calls. Switches sets with a crossfade; plays victory/defeat stingers.
/// </summary>
[AddComponentMenu("Hadebameyi/Ses/Müzik Yönetmeni")]
public sealed class MusicDirector : MonoBehaviour
{
    public MusicSet set;
    [Range(0, 3), Tooltip("Hiçbir şey olmazken düzey.")] public int baseLevel;
    [Min(0f), Tooltip("Bu mesafedeki düşmanlar sayılır (0 = her yerdeki).")] public float combatRange = 45f;
    [Min(0f), Tooltip("Düşmanlar sakinleşince müziğin inmesi için bekleme (sn).")] public float combatHold = 6f;
    [Tooltip("LD aracının bölgeleri: Gerilim ve Çatışma bölgesinde düzey en az 1.")] public bool useLevelDesignZones = true;
    [Range(0f, 1f), Tooltip("Oyun duraklatılınca müzik bu orana iner.")] public float pausedVolume = 0.4f;

    public static MusicDirector Current { get; private set; }
    public int Level { get; private set; }
    public MusicSet PlayingSet => playing != null ? playing.set : null;

    private sealed class Deck
    {
        public MusicSet set;
        public GameObject root;
        public AudioSource[] sources;
        public float[] volumes;
        public float fade, fadeTarget = 1f;
    }

    private Deck playing;
    private readonly List<Deck> leaving = new List<Deck>();
    private LDZone[] ldZones = new LDZone[0];
    private float tensionUntil = float.NegativeInfinity, combatUntil = float.NegativeInfinity;
    private int heldLevel;
    private float heldUntil = float.NegativeInfinity;
    private bool ended, paused;

    private void OnEnable()
    {
        Current = this;
        GameLoop.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        GameLoop.StateChanged -= OnStateChanged;
    }

    private void Start()
    {
        AudioService.PlayMusic(null, 1f); // simple music would play on top of the layers
        ldZones = FindObjectsByType<LDZone>(FindObjectsSortMode.None);
    }

    /// <summary>Keeps the music at least at 'level' for 'seconds' (scripted scares, alarms).</summary>
    public void Hold(int level, float seconds)
    {
        float now = Time.unscaledTime;
        // A weaker or shorter hold never cuts a stronger one short.
        if (now < heldUntil && heldLevel > level) return;
        if (now < heldUntil && heldLevel == level) heldUntil = Mathf.Max(heldUntil, now + seconds);
        else heldUntil = now + seconds;
        heldLevel = level;
    }

    /// <summary>UnityEvent-friendly Hold that lasts as long as the combat hold.</summary>
    public void HoldLevel(int level) => Hold(level, combatHold);

    public void PlayStinger(SoundCue cue)
    {
        if (cue == null) return;
        AudioService.Play2D(cue);
        AudioService.DuckMusic(0.5f, 1.5f);
    }

    /// <summary>Default set to play (zones with their own set still win while the player is inside).</summary>
    public static void SetMusic(MusicSet next)
    {
        if (Current != null) Current.set = next;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        int target = ComputeLevel(now);
        if (target >= 2 && Level < 2 && playing != null && playing.set.combatStinger != null) PlayStinger(playing.set.combatStinger);
        Level = target;

        MusicSet wanted = set;
        for (int i = MusicZone.Occupied.Count - 1; i >= 0; i--)
            if (MusicZone.Occupied[i] != null && MusicZone.Occupied[i].set != null) { wanted = MusicZone.Occupied[i].set; break; }
        if (!ended && wanted != PlayingSet) Switch(wanted);

        float dt = Time.unscaledDeltaTime;
        float gain = AudioService.MusicDuck * (paused ? pausedVolume : 1f);
        if (playing != null) Tick(playing, dt, gain);
        for (int i = leaving.Count - 1; i >= 0; i--)
        {
            Deck d = leaving[i];
            d.fadeTarget = 0f;
            Tick(d, dt, gain);
            if (d.fade <= 0f)
            {
                Destroy(d.root);
                leaving.RemoveAt(i);
            }
        }
    }

    private int ComputeLevel(float now)
    {
        int seen = EnemyLevel();
        if (seen >= 1) tensionUntil = now + combatHold;
        if (seen >= 2) combatUntil = now + combatHold;
        int enemies = now < combatUntil ? 2 : now < tensionUntil ? 1 : 0;
        int zone = 0;
        foreach (MusicZone z in MusicZone.Occupied) if (z != null) zone = Mathf.Max(zone, z.level);
        if (useLevelDesignZones && PlayerMotor.Current != null)
        {
            Vector3 p = PlayerMotor.Current.transform.position + Vector3.up;
            foreach (LDZone z in ldZones)
                if (z != null && (z.type == LDZoneType.Gerilim || z.type == LDZoneType.Catisma) && z.Bounds.Contains(p)) zone = Mathf.Max(zone, 1);
        }
        int held = now < heldUntil ? heldLevel : 0;
        return Mathf.Max(Mathf.Max(baseLevel, enemies), Mathf.Max(zone, held));
    }

    private int EnemyLevel()
    {
        PlayerMotor player = PlayerMotor.Current;
        int level = 0;
        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == null) continue;
            if (combatRange > 0f && player != null && (e.transform.position - player.transform.position).sqrMagnitude > combatRange * combatRange) continue;
            level = Mathf.Max(level, LevelOf(e.State));
            if (level == 2) break;
        }
        return level;
    }

    /// <summary>How tense an enemy state makes the music.</summary>
    public static int LevelOf(EnemyState state)
    {
        switch (state)
        {
            case EnemyState.Alert:
            case EnemyState.Combat: return 2;
            case EnemyState.Investigate:
            case EnemyState.Search: return 1;
            default: return 0;
        }
    }

    private void Switch(MusicSet next)
    {
        if (playing != null) leaving.Add(playing);
        playing = next != null ? CreateDeck(next) : null;
    }

    private Deck CreateDeck(MusicSet s)
    {
        var deck = new Deck { set = s, root = new GameObject("Muzik_" + s.name), fade = 0f };
        deck.root.transform.SetParent(transform, false);
        deck.sources = new AudioSource[s.layers.Length];
        deck.volumes = new float[s.layers.Length];
        AudioConfig config = AudioService.Config;
        // Scheduled on the same DSP tick so the loops stay sample-aligned.
        double start = AudioSettings.dspTime + 0.1d;
        for (int i = 0; i < s.layers.Length; i++)
        {
            MusicSet.Layer layer = s.layers[i];
            if (layer == null || layer.clip == null) continue;
            var source = new GameObject(layer.name).AddComponent<AudioSource>();
            source.transform.SetParent(deck.root.transform, false);
            source.clip = layer.clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.ignoreListenerPause = true;
            source.volume = 0f;
            if (config != null) source.outputAudioMixerGroup = config.GroupFor(AudioBus.Music);
            source.PlayScheduled(start);
            deck.sources[i] = source;
            deck.volumes[i] = layer.ActiveAt(Level) ? layer.volume : 0f;
        }
        return deck;
    }

    private void Tick(Deck d, float dt, float gain)
    {
        float crossfade = Mathf.Max(0.05f, d.set.crossfade);
        d.fade = Mathf.MoveTowards(d.fade, d.fadeTarget, dt / crossfade);
        for (int i = 0; i < d.sources.Length; i++)
        {
            if (d.sources[i] == null) continue;
            MusicSet.Layer layer = d.set.layers[i];
            float target = !ended && layer.ActiveAt(Level) ? layer.volume : 0f;
            // After a win or loss the layers clear out quickly so the stinger stands alone.
            float seconds = target > d.volumes[i] ? d.set.fadeIn : ended ? 1.5f : d.set.fadeOut;
            float speed = layer.volume / seconds;
            d.volumes[i] = Mathf.MoveTowards(d.volumes[i], target, Mathf.Max(0.01f, speed) * dt);
            d.sources[i].volume = d.volumes[i] * d.fade * gain;
        }
    }

    private void OnStateChanged(RunState previous, RunState next)
    {
        paused = next == RunState.Paused;
        if (next == RunState.Won || next == RunState.Lost)
        {
            ended = true;
            if (playing != null) PlayStinger(next == RunState.Won ? playing.set.victoryStinger : playing.set.defeatStinger);
        }
        else if (next == RunState.Running || next == RunState.Ready)
        {
            ended = false;
        }
    }
}
