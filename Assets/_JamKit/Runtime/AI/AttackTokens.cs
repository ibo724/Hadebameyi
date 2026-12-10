using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Limits how many enemies shoot at the same time (the F.E.A.R. rule that keeps fights fair).
/// An enemy asks before each attack; the lease expires on its own.
/// </summary>
public static class AttackTokens
{
    /// <summary>Simultaneous attackers allowed (2 by default).</summary>
    public static int Max = 2;
    /// <summary>Extra shooters allowed for now (the squad raises it while the player reloads or bleeds).</summary>
    public static int Bonus;
    private static readonly Dictionary<object, float> leases = new Dictionary<object, float>();
    private static readonly List<object> expired = new List<object>();

    public static bool Request(object owner, float seconds)
    {
        Prune();
        if (leases.ContainsKey(owner) || leases.Count < Max + Bonus)
        {
            leases[owner] = Time.time + seconds;
            return true;
        }
        return false;
    }

    public static void Release(object owner) => leases.Remove(owner);
    public static int Active { get { Prune(); return leases.Count; } }

    private static void Prune()
    {
        expired.Clear();
        foreach (KeyValuePair<object, float> pair in leases)
            if (pair.Value < Time.time || pair.Key is Object o && o == null) expired.Add(pair.Key);
        foreach (object key in expired) leases.Remove(key);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        leases.Clear();
        Max = 2;
        Bonus = 0;
    }
}
