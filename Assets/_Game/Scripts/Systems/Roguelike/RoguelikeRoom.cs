using System;
using UnityEngine;

/// <summary>
/// One room of a roguelike level: a set of fights (kit Encounters) whose size grows with the run level.
/// The level director starts the room, opens its gates, and waits for <see cref="Cleared"/>.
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
        [Min(0), Tooltip("1. bölümde kaç düşman.")] public int countAtLevel1 = 2;
        [Min(0f), Tooltip("Her bölümde eklenen düşman (0.5 = iki bölümde bir).")] public float extraPerLevel = 0.5f;
        [Tooltip("Zor tür (boşsa yok). Bu bölümden sonra her bölüm bir düşman daha bu türe döner; grubun sonuncusu asıl türde kalır.")] public EnemyBrain elite;
        [Min(1)] public int eliteFromLevel = 3;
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

    public static int Count(Group g, int level)
    {
        int points = g.encounter != null ? g.encounter.spawnPoints.Length : 0;
        int wanted = g.countAtLevel1 + Mathf.FloorToInt(g.extraPerLevel * (level - 1));
        return Mathf.Clamp(wanted, 0, Mathf.Max(points, 1));
    }

    public static int EliteCount(Group g, int level, int count)
    {
        if (g.elite == null || level < g.eliteFromLevel) return 0;
        // The last one of the group keeps its type: a squad never loses its commander or its riflemen entirely.
        return Mathf.Clamp(level - g.eliteFromLevel + 1, 0, count - 1);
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
