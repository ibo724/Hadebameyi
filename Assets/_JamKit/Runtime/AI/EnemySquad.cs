using System.Collections.Generic;
using UnityEngine;

public enum SquadRole
{
    [InspectorName("Yok")] None,
    [InspectorName("Siperde savaş")] Hold,
    [InspectorName("Baskı ateşi")] Suppress,
    [InspectorName("Kuşatma")] Flank,
    [InspectorName("Bombacı")] Grenadier,
    [InspectorName("Hücum")] Rush,
    [InspectorName("Gözcü")] Overwatch,
}

/// <summary>One fighting enemy as the squad coordinator weighs it.</summary>
public struct SquadMember
{
    public EnemyAttack Attack;
    public bool CanFlank, CanSuppress, PrefersSuppress, GrenadeReady, Sniper, Advancer, SeesPlayer;
    public float Distance;
    /// <summary>0 = waits the squad's full patience before a grenade, 1 = throws as soon as the player stops.</summary>
    public float GrenadeEagerness;
}

/// <summary>
/// The squad: every enemy in a fight shares what it knows about the player (where it was last seen,
/// whether it hides, how long it has stayed in one spot) and once a second the coordinator hands out
/// roles: one keeps the player's head down (suppress), one or two take a wide angle (flank), a
/// grenadier flushes a player who camps, melee types rush, snipers watch from afar. Shouts are
/// spaced out so the squad sounds like a team, not a choir.
/// </summary>
public static class EnemySquad
{
    /// <summary>Seconds the player may stay in one spot (by what the squad knows) before a grenade comes.</summary>
    public static float GrenadePinSeconds = 3f;
    public const float PinRadius = 2.5f;
    public const float ReassignSeconds = 1f;

    public static Vector3 LastKnown { get; private set; }
    /// <summary>How the player was moving when last seen (m/s): hunters follow it instead of the bare spot.</summary>
    public static Vector3 LastKnownVelocity { get; private set; }
    public static float LastSeenTime { get; private set; } = float.NegativeInfinity;
    /// <summary>How long the player has stayed near LastKnown while the squad fights.</summary>
    public static float PinnedSeconds { get; private set; }
    public static bool PlayerHidden => PlayerCover.Current != null && PlayerCover.Current.Hidden;
    public static bool PlayerReloading => PlayerWeapons.Current != null && PlayerWeapons.Current.Reloading;
    public static bool PlayerWounded
    {
        get
        {
            Health h = PlayerMotor.Current != null ? PlayerMotor.Current.GetComponent<Health>() : null;
            return h != null && h.Alive && h.Current < h.maximum * 0.3f;
        }
    }
    /// <summary>The moment to push: the player reloads or is badly hurt.</summary>
    public static bool PlayerVulnerable => PlayerReloading || PlayerWounded;
    public static int Fighting => members.Count;

    private static readonly Dictionary<EnemyBrain, SquadRole> roles = new Dictionary<EnemyBrain, SquadRole>();
    private static readonly List<EnemyBrain> members = new List<EnemyBrain>();
    /// <summary>Which side the first flanker of this fight takes (re-rolled when a fight starts), so a lone flanker is not predictable.</summary>
    private static int flankSeed;
    private static readonly List<SquadMember> features = new List<SquadMember>();
    private static SquadRole[] assigned = new SquadRole[16];
    private static Vector3 pinAnchor;
    private static int lastFrame = -1, appliedDifficulty = -1;
    private static bool wasReloading, wasWounded;
    private static float nextAssign, nextBark, grenadeLockUntil;

    /// <summary>An enemy saw the player here.</summary>
    public static void Report(Vector3 position)
    {
        LastKnown = position;
        LastSeenTime = Time.time;
        LastKnownVelocity = TargetTracker.VelocityAt(Time.time);
    }

    /// <summary>
    /// Which side a flanker takes (+1 left, -1 right of the line from the squad to the player): the
    /// flankers alternate, so two of them close a pincer from both sides. 0 for everyone else.
    /// </summary>
    public static int FlankSideOf(EnemyBrain brain)
    {
        if (RoleOf(brain) != SquadRole.Flank) return 0;
        int index = 0;
        foreach (EnemyBrain e in members)
        {
            if (e == brain) break;
            if (RoleOf(e) == SquadRole.Flank) index++;
        }
        return (index + flankSeed) % 2 == 0 ? 1 : -1;
    }

    public static SquadRole RoleOf(EnemyBrain brain) => brain != null && roles.TryGetValue(brain, out SquadRole r) ? r : SquadRole.None;

    /// <summary>Spaces out ordinary shouts across the whole squad. Important ones (grenade) skip the queue.</summary>
    public static bool TryBark(bool important)
    {
        if (!important && Time.time < nextBark) return false;
        nextBark = Time.time + 0.9f;
        return true;
    }

    /// <summary>Only one grenade in the air per squad at a time.</summary>
    public static bool GrenadeAllowed => Time.time >= grenadeLockUntil;
    /// <summary>A grenade (or a volley lasting <paramref name="volleySeconds"/> more) is in the air: the others wait.</summary>
    public static void GrenadeThrown(float volleySeconds = 0f) => grenadeLockUntil = Time.time + 3.5f + volleySeconds;

    /// <summary>Runs once per frame (whichever enemy calls first).</summary>
    public static void Tick()
    {
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        TargetTracker.Tick();
        // How many may shoot at once follows the difficulty (only when it changes, so a level can still set its own).
        if (appliedDifficulty != GameSettings.Difficulty)
        {
            appliedDifficulty = GameSettings.Difficulty;
            AttackTokens.Max = DifficultyProfile.Current.maxAttackers;
        }
        float dt = Time.deltaTime;

        members.Clear();
        foreach (EnemyBrain e in EnemyBrain.All)
            if (e != null && e.State == EnemyState.Combat) members.Add(e);

        if (members.Count == 0)
        {
            PinnedSeconds = 0f;
            roles.Clear();
            flankSeed = Random.Range(0, 2);
            return;
        }
        if (Flat(LastKnown - pinAnchor).sqrMagnitude > PinRadius * PinRadius)
        {
            pinAnchor = LastKnown;
            PinnedSeconds = 0f;
        }
        else PinnedSeconds += dt;

        CallOuts();
        // The player reloading or bleeding is the moment to push: one more gun may open up on them.
        AttackTokens.Bonus = PlayerVulnerable ? 1 : 0;

        if (Time.time < nextAssign) return;
        nextAssign = Time.time + ReassignSeconds;
        features.Clear();
        foreach (EnemyBrain e in members) features.Add(e.SquadFeatures());
        if (assigned.Length < members.Count) assigned = new SquadRole[members.Count * 2];
        Assign(features, PinnedSeconds, PlayerHidden, GrenadeAllowed, assigned);
        for (int i = 0; i < members.Count; i++)
        {
            SquadRole before = RoleOf(members[i]);
            roles[members[i]] = assigned[i];
            if (before != assigned[i]) members[i].OnRoleChanged(before, assigned[i]);
        }
    }

    /// <summary>
    /// Hands out roles. Melee types rush and snipers keep watch; a grenadier is picked when the player
    /// has camped in one spot long enough; among the gunmen one suppresses (heavy weapons first, else
    /// the one that sees the player, else the nearest), up to a third flank (advancers first, then the
    /// nearest), the rest hold their cover.
    /// </summary>
    public static void Assign(IReadOnlyList<SquadMember> squad, float pinnedSeconds, bool playerHidden, bool grenadeAllowed, SquadRole[] result)
    {
        int n = squad.Count;
        for (int i = 0; i < n; i++)
        {
            SquadMember m = squad[i];
            result[i] = m.Attack != EnemyAttack.Hitscan ? SquadRole.Rush : m.Sniper ? SquadRole.Overwatch : SquadRole.None;
        }

        if (grenadeAllowed)
        {
            float patience = playerHidden ? GrenadePinSeconds * 0.6f : GrenadePinSeconds;
            int pick = -1;
            float bestFit = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (result[i] != SquadRole.None || !squad[i].GrenadeReady || squad[i].Distance < 5f || squad[i].Distance > 24f) continue;
                if (pinnedSeconds < patience * (1f - Mathf.Clamp01(squad[i].GrenadeEagerness))) continue;
                float fit = Mathf.Abs(squad[i].Distance - 12f);
                if (fit < bestFit) { bestFit = fit; pick = i; }
            }
            if (pick >= 0) result[pick] = SquadRole.Grenadier;
        }

        int gunmen = 0;
        for (int i = 0; i < n; i++) if (result[i] == SquadRole.None) gunmen++;
        if (gunmen >= 2 || (gunmen == 1 && playerHidden && n >= 2))
        {
            int pick = -1;
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                if (result[i] != SquadRole.None || !squad[i].CanSuppress) continue;
                float s = (squad[i].PrefersSuppress ? 100f : 0f) + (squad[i].SeesPlayer ? 20f : 0f) - squad[i].Distance - (squad[i].Advancer ? 30f : 0f);
                if (s > best) { best = s; pick = i; }
            }
            if (pick >= 0) result[pick] = SquadRole.Suppress;
        }

        int flankers = Mathf.Max(1, n / 3);
        for (int f = 0; f < flankers && gunmen >= 2; f++)
        {
            int pick = -1;
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                if (result[i] != SquadRole.None || !squad[i].CanFlank) continue;
                float s = (squad[i].Advancer ? 50f : 0f) - squad[i].Distance;
                if (s > best) { best = s; pick = i; }
            }
            if (pick < 0) break;
            result[pick] = SquadRole.Flank;
        }

        for (int i = 0; i < n; i++) if (result[i] == SquadRole.None) result[i] = SquadRole.Hold;
    }

    /// <summary>Someone who can see the player calls out a weakness the moment it starts; the squad pushes.</summary>
    private static void CallOuts()
    {
        bool reloading = PlayerReloading, wounded = PlayerWounded;
        string call = null;
        if (reloading && !wasReloading) call = "reload";
        else if (wounded && !wasWounded) call = "wounded";
        wasReloading = reloading;
        wasWounded = wounded;
        if (call == null) return;
        EnemyBrain caller = null;
        float best = float.MaxValue;
        foreach (EnemyBrain e in members)
        {
            if (!e.SeesPlayer) continue;
            float d = Flat(e.transform.position - LastKnown).sqrMagnitude;
            if (d < best) { best = d; caller = e; }
        }
        if (caller == null) return;
        caller.CallOut(call == "reload" ? caller.data.barkPlayerReloading : caller.data.barkPlayerWounded);
        foreach (EnemyBrain e in members) e.Rethink();
    }

    /// <summary>
    /// A squad member died: nearby allies react (shout, flinch, rethink). A silent kill (a knife) tells
    /// nobody: only an ally who sees the player afterwards finds out.
    /// </summary>
    public static void MemberDied(EnemyBrain dead, bool silent = false)
    {
        roles.Remove(dead);
        nextAssign = 0f;
        if (silent) return;
        bool shouted = false;
        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == dead || e.State == EnemyState.Dead) continue;
            if (Vector3.Distance(e.transform.position, dead.transform.position) > 16f) continue;
            e.OnAllyDown(dead.transform.position, !shouted);
            shouted = true;
        }
    }

    public static void Forget(EnemyBrain brain) => roles.Remove(brain);

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        roles.Clear();
        members.Clear();
        LastKnown = Vector3.zero;
        LastKnownVelocity = Vector3.zero;
        LastSeenTime = float.NegativeInfinity;
        PinnedSeconds = 0f;
        pinAnchor = Vector3.zero;
        lastFrame = -1;
        appliedDifficulty = -1;
        wasReloading = wasWounded = false;
        nextAssign = nextBark = grenadeLockUntil = 0f;
        GrenadePinSeconds = 3f;
    }
}
