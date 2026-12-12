using System;
using UnityEngine;

/// <summary>
/// One room of a roguelike level: a set of fights (kit Encounters) sized by a per-level table
/// (1 Kolay, 2 Orta, 3 Zor, 4+ Çok zor). The level director starts the room, opens its gates, and waits
/// for <see cref="Cleared"/>.
/// </summary>
[AddComponentMenu("Hadebameyi/Roguelike/Oda")]
public sealed class RoguelikeRoom : MonoBehaviour
{
    [Serializable]
    public sealed class Group
    {
        [Tooltip("Çatışma (LVL_Catisma). Doğma noktaları sırayla kullanılır: önemli noktalar başa.")]
        public Encounter encounter;
        [Tooltip("Asıl düşman türü.")] public EnemyBrain enemy;
        [Tooltip("Bölüm başına düşman sayısı (1. bölüm, 2. bölüm...). Tablo bitince son değer sürer.")]
        public int[] counts = { 2 };
        [Tooltip("Zor tür (boşsa yok).")] public EnemyBrain elite;
        [Tooltip("Bölüm başına kaç düşmanın zor türe döndüğü. Grubun sonuncusu hep asıl türde kalır.")]
        public int[] elites = { 0 };
    }

    [Tooltip("HUD'da görünen ad.")] public string displayName = "Oda";
    public Group[] groups = new Group[0];
    [Tooltip("Oda başlayınca açılan engeller: kepenk (ANM_AP_KepenkKapi) yukarı kalkar, başka nesne kaybolur.")] public GameObject[] gates = new GameObject[0];

    public bool Started { get; private set; }

    public bool Cleared
    {
        get
        {
            if (!Started) return false;
            foreach (Group g in groups) if (g.encounter != null && !g.encounter.Cleared) return false;
            return true;
        }
    }

    public int Alive
    {
        get
        {
            int n = 0;
            foreach (Group g in groups) if (g.encounter != null) n += g.encounter.Alive;
            return n;
        }
    }

    /// <summary>Total enemies this room spawns at the given level.</summary>
    public int Total(int level)
    {
        int n = 0;
        foreach (Group g in groups) n += Count(g, level);
        return n;
    }

    /// <summary>The table's value for the level (1-based); past its end the last value holds.</summary>
    public static int Pick(int[] table, int level)
    {
        if (table == null || table.Length == 0) return 0;
        return table[Mathf.Clamp(level - 1, 0, table.Length - 1)];
    }

    public static int Count(Group g, int level)
    {
        int points = g.encounter != null ? g.encounter.spawnPoints.Length : 0;
        return Mathf.Clamp(Pick(g.counts, level), 0, points);
    }

    public static int EliteCount(Group g, int level, int count)
    {
        if (g.elite == null) return 0;
        // The last one of the group keeps its type: a squad never loses its commander or its riflemen entirely.
        return Mathf.Clamp(Pick(g.elites, level), 0, count - 1);
    }

    /// <summary>Sizes the fights for the level and spawns them; enemies hold their posts until they notice the player.</summary>
    public void Begin(int level)
    {
        if (Started) return;
        Started = true;
        foreach (Group g in groups)
        {
            if (g.encounter == null) continue;
            int count = Count(g, level);
            int elites = EliteCount(g, level, count);
            g.encounter.start = EncounterStart.Manual;
            g.encounter.avoidPlayerView = false;
            g.encounter.engageOnSpawn = false;
            g.encounter.spawnInterval = 0.05f;
            g.encounter.waves = new[]
            {
                new Encounter.Wave { prefab = g.enemy, count = Mathf.Max(1, count - elites), delay = 0f, waitForClear = false },
                new Encounter.Wave { prefab = g.elite, count = Mathf.Max(1, elites), delay = 0f, waitForClear = false },
            };
            if (count - elites <= 0) g.encounter.waves[0].prefab = null;
            if (elites <= 0) g.encounter.waves[1].prefab = null;
            g.encounter.StartEncounter();
        }
        foreach (GameObject gate in gates) OpenGate(gate);
    }

    /// <summary>A shutter (Animator with an "Acik" bool) rolls up; anything else just disappears.</summary>
    public static void OpenGate(GameObject gate)
    {
        if (gate == null) return;
        Animator animator = gate.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            // An unseen shutter's Animator may not have run yet; it must, to know its parameters and to roll up off-screen.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!animator.isInitialized) animator.Rebind();
        }
        if (animator == null || !HasBool(animator, "Acik"))
        {
            gate.SetActive(false);
            return;
        }
        animator.SetBool("Acik", true);
        foreach (Collider c in gate.GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    private static bool HasBool(Animator animator, string name)
    {
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == name && p.type == AnimatorControllerParameterType.Bool) return true;
        return false;
    }
}
