using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Footstep, landing and bullet-impact sounds per surface (Resources/JamKitSurfaces). The surface of a
/// collider comes from a Surface component, else from words in its physics or render material name.
/// </summary>
[CreateAssetMenu(fileName = "JamKitSurfaces", menuName = "Hadebameyi/Yüzey Sesleri")]
public sealed class SurfaceAudio : ScriptableObject
{
    public const string ResourcePath = "JamKitSurfaces";

    [Serializable]
    public sealed class Entry
    {
        public SurfaceType type;
        public SoundCue footstep;
        [Tooltip("Boşsa adım sesi çalar.")] public SoundCue land;
        [Tooltip("Mermi isabeti.")] public SoundCue impact;
        [Tooltip("Malzeme adında bu kelimeler geçerse bu yüzey sayılır (virgülle).")] public string keywords = "";
    }

    public Entry[] entries = new Entry[0];
    [Tooltip("Bir karaktere (oyuncu, düşman) isabet.")] public SoundCue characterImpact;

    /// <summary>Used when an entry has no keywords (and when the asset is missing).</summary>
    public static readonly (SurfaceType type, string words)[] DefaultKeywords =
    {
        (SurfaceType.Metal, "metal,demir,celik,çelik,steel,iron,izgara,grate,sac"),
        (SurfaceType.Wood, "ahsap,ahşap,tahta,wood,plank,parke,kasa,crate"),
        (SurfaceType.Grass, "cim,çim,toprak,grass,dirt,mud,camur,çamur,bahce,bahçe,garden,terrain"),
        (SurfaceType.Water, "su,water,havuz,pool,puddle,birikinti"),
        (SurfaceType.Soft, "hali,halı,kum,sand,carpet,kumas,kumaş,cloth,yumusak,yumuşak"),
        (SurfaceType.Concrete, "beton,tas,taş,concrete,stone,zemin,duvar,floor,wall"),
    };

    private static SurfaceAudio active;
    private static bool loaded;
    private static readonly Dictionary<int, SurfaceType> cache = new Dictionary<int, SurfaceType>();

    public static SurfaceAudio Active
    {
        get
        {
            if (!loaded)
            {
                active = Resources.Load<SurfaceAudio>(ResourcePath);
                loaded = true;
            }
            return active;
        }
    }

    public Entry Get(SurfaceType type)
    {
        foreach (Entry e in entries)
            if (e != null && e.type == type) return e;
        return null;
    }

    public static SoundCue Footstep(Collider ground) => Active != null ? Active.Get(Detect(ground))?.footstep : null;

    public static SoundCue Land(Collider ground)
    {
        Entry e = Active != null ? Active.Get(Detect(ground)) : null;
        return e == null ? null : e.land != null ? e.land : e.footstep;
    }

    public static SoundCue Impact(Collider hit) => Active != null ? Active.Get(Detect(hit))?.impact : null;
    public static SoundCue CharacterImpact => Active != null ? Active.characterImpact : null;

    /// <summary>What a collider is made of (cached per collider).</summary>
    public static SurfaceType Detect(Collider c)
    {
        if (c == null) return SurfaceType.Concrete;
        int id = c.GetInstanceID();
        if (cache.TryGetValue(id, out SurfaceType known)) return known;
        SurfaceType type = Resolve(c);
        cache[id] = type;
        return type;
    }

    private static SurfaceType Resolve(Collider c)
    {
        var tag = c.GetComponentInParent<Surface>();
        if (tag != null) return tag.type;
        if (c.sharedMaterial != null && Match(c.sharedMaterial.name, out SurfaceType byPhysics)) return byPhysics;
        Renderer r = c.GetComponent<Renderer>();
        if (r == null) r = c.GetComponentInParent<Renderer>();
        if (r != null && r.sharedMaterial != null && Match(r.sharedMaterial.name, out SurfaceType byLook)) return byLook;
        if (c is TerrainCollider) return SurfaceType.Grass;
        return SurfaceType.Concrete;
    }

    /// <summary>
    /// Matches whole words of a material name ("M_LVL_Metal" → metal). Short keywords must match a
    /// whole word so "su" does not hit "Kasa_Surface"; keywords of 4+ letters may sit inside a word.
    /// </summary>
    public static bool Match(string materialName, out SurfaceType type)
    {
        type = SurfaceType.Concrete;
        if (string.IsNullOrEmpty(materialName)) return false;
        string[] tokens = Tokens(materialName);
        SurfaceAudio a = Active;
        foreach ((SurfaceType t, string defaults) in DefaultKeywords)
        {
            Entry e = a != null ? a.Get(t) : null;
            string words = e != null && !string.IsNullOrWhiteSpace(e.keywords) ? e.keywords : defaults;
            foreach (string raw in words.Split(','))
            {
                string word = raw.Trim().ToLowerInvariant();
                if (word.Length == 0) continue;
                foreach (string token in tokens)
                {
                    if (token == word || (word.Length >= 4 && token.Contains(word)))
                    {
                        type = t;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private static string[] Tokens(string name)
    {
        var list = new List<string>();
        var current = new System.Text.StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char ch = name[i];
            bool split = !char.IsLetter(ch) || (char.IsUpper(ch) && i > 0 && char.IsLower(name[i - 1]));
            if (split && current.Length > 0)
            {
                list.Add(current.ToString());
                current.Clear();
            }
            if (char.IsLetter(ch)) current.Append(char.ToLowerInvariant(ch));
        }
        if (current.Length > 0) list.Add(current.ToString());
        return list.ToArray();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active = null;
        loaded = false;
        cache.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => cache.Clear();

    /// <summary>For tests and editor tools: forget cached surfaces and the loaded asset.</summary>
    public static void ClearCache()
    {
        cache.Clear();
        loaded = false;
        active = null;
    }
}
