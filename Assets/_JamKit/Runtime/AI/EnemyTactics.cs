using System.Collections.Generic;
using UnityEngine;

public enum Tactic
{
    [InspectorName("Sipere geç")] TakeCover,
    [InspectorName("Bakıp ateş et")] Engage,
    [InspectorName("Baskı ateşi")] Suppress,
    [InspectorName("Kör ateş")] BlindFire,
    [InspectorName("Kuşat")] Flank,
    [InspectorName("İlerle")] Advance,
    [InspectorName("Yer değiştir")] Relocate,
    [InspectorName("Geri çekil")] Retreat,
    [InspectorName("Şarjör değiştir")] Reload,
    [InspectorName("Bombadan kaç")] EvadeGrenade,
    [InspectorName("Bomba at")] ThrowGrenade,
    [InspectorName("Saldır")] Charge,
}

/// <summary>What one enemy knows about its situation when it picks its next tactic.</summary>
public struct TacticContext
{
    public SquadRole Role;
    public Tactic Current;
    public bool CanSee, UsesCover, HasCover, InCover, CoverExposed, Flanked;
    public bool MagazineEmpty, GrenadeThreat, GrenadeReady, WantsFlank, Retreated, Advancer, BlindFire;
    /// <summary>The player is reloading or badly hurt: the moment to push.</summary>
    public bool PlayerVulnerable;
    public float Health01, RetreatHealth, Suppression01, SecondsInCover, SecondsSinceSeen, Distance, PreferredRange;
    public int ShotsSinceMove, RelocateAfterShots;
}

/// <summary>Which way a cover search leans.</summary>
public enum CoverMode { Normal, Flank, Advance, Retreat }

/// <summary>A cover point as an enemy weighs it.</summary>
public struct CoverOption
{
    public Vector3 Position, Facing;
    public bool Exposed, Occupied, FacesPlayer;
}

/// <summary>
/// The enemy's individual decisions as utility scores, free of scene objects so they can be tested:
/// every tactic gets a score from the situation and the squad role; the highest wins, the current
/// one gets a small bonus so enemies do not flip-flop. Change a number here to change a habit.
/// </summary>
public static class EnemyTactics
{
    public const float Stickiness = 8f;
    public const float MaxCoverSeconds = 9f;
    public const float FlankAngle = 60f;
    /// <summary>After this many seconds without anyone seeing the player, cover gives way to hunting.</summary>
    public const float HuntAfter = 4f;

    public static float Score(Tactic tactic, in TacticContext c)
    {
        const float No = float.NegativeInfinity;
        switch (tactic)
        {
            case Tactic.Charge:
                return c.Role == SquadRole.Rush ? 100f : No;
            case Tactic.EvadeGrenade:
                return c.GrenadeThreat ? 95f : No;
            case Tactic.Retreat:
                return c.UsesCover && c.HasCover && !c.Retreated && c.RetreatHealth > 0f && c.Health01 <= c.RetreatHealth ? 85f : No;
            case Tactic.Reload:
                return c.MagazineEmpty ? (c.InCover || !c.UsesCover || !c.HasCover ? 80f : 55f) : No;
            case Tactic.TakeCover:
                if (!c.UsesCover || !c.HasCover || c.InCover) return No;
                if (c.SecondsSinceSeen > HuntAfter && c.Suppression01 < 0.3f && !c.MagazineEmpty) return No;
                // While the player reloads or bleeds, the open is less dangerous: cover matters less.
                float danger = c.PlayerVulnerable ? 0.3f : 1f;
                return 45f + (c.CanSee ? 15f * danger : 0f) + c.Suppression01 * 20f * danger + (c.MagazineEmpty ? 35f : 0f);
            case Tactic.ThrowGrenade:
                return c.Role == SquadRole.Grenadier && c.GrenadeReady ? 75f : No;
            case Tactic.Relocate:
            {
                if (!c.UsesCover || !c.InCover || !c.HasCover) return No;
                float s = No;
                if (c.Flanked) s = 70f;
                else if (c.CoverExposed) s = 62f;
                else if (c.RelocateAfterShots > 0 && c.ShotsSinceMove >= c.RelocateAfterShots) s = 68f;
                else if (c.SecondsInCover > MaxCoverSeconds) s = 40f;
                return s;
            }
            case Tactic.Flank:
                return c.Role == SquadRole.Flank && c.WantsFlank ? 58f + (c.PlayerVulnerable ? 10f : 0f) : No;
            case Tactic.Advance:
                if (!c.Advancer || c.Distance <= c.PreferredRange + 1f) return No;
                return 52f + (c.CanSee ? 0f : 12f) + (c.PlayerVulnerable ? 25f : 0f) - c.Suppression01 * 25f;
            case Tactic.Suppress:
                return c.Role == SquadRole.Suppress && !c.CanSee && c.SecondsSinceSeen < 5f ? 56f : No;
            case Tactic.BlindFire:
                return c.BlindFire && c.InCover && c.Suppression01 > 0.5f ? 48f + c.Suppression01 * 20f : No;
            case Tactic.Engage:
                return (c.CanSee ? 50f : 22f) + (c.InCover ? 8f : 0f);
        }
        return No;
    }

    /// <summary>The best tactic for this situation.</summary>
    public static Tactic Choose(in TacticContext c)
    {
        Tactic best = Tactic.Engage;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i <= (int)Tactic.Charge; i++)
        {
            var t = (Tactic)i;
            float s = Score(t, c);
            if (float.IsNegativeInfinity(s)) continue;
            if (t == c.Current) s += Stickiness;
            if (s > bestScore)
            {
                bestScore = s;
                best = t;
            }
        }
        return best;
    }

    /// <summary>
    /// Index of the best cover for the mode, or -1. Normal keeps the ideal range; Flank wants at least
    /// FlankAngle around the player from the ally drawing fire; Advance only takes points clearly closer
    /// to the player, Retreat only clearly farther. Points next to another squad member score lower.
    /// </summary>
    public static int ChooseCover(IReadOnlyList<CoverOption> options, Vector3 self, Vector3 player, float idealRange, float minRange,
        CoverMode mode, Vector3? anchorAlly, IReadOnlyList<Vector3> squad)
    {
        int best = -1;
        float bestScore = float.NegativeInfinity;
        float current = Flat(self - player).magnitude;
        for (int i = 0; i < options.Count; i++)
        {
            CoverOption o = options[i];
            if (o.Occupied || o.Exposed || !o.FacesPlayer) continue;
            float range = Flat(o.Position - player).magnitude;
            if (range < minRange) continue;
            float travel = Flat(o.Position - self).magnitude;
            if (travel < 0.8f && mode != CoverMode.Normal) continue; // a new spot, not the same one
            float score;
            switch (mode)
            {
                case CoverMode.Advance:
                    if (range > current - 2f) continue;
                    score = -Mathf.Abs(range - idealRange) - 0.15f * travel;
                    break;
                case CoverMode.Retreat:
                    if (range < current + 2f) continue;
                    score = range * 0.5f - 0.3f * travel;
                    break;
                case CoverMode.Flank:
                    score = -Mathf.Abs(range - idealRange * 0.85f) - 0.2f * travel;
                    if (anchorAlly.HasValue && Vector3.Angle(Flat(anchorAlly.Value - player), Flat(o.Position - player)) >= FlankAngle) score += 12f;
                    break;
                default:
                    score = -Mathf.Abs(range - idealRange) - 0.3f * travel;
                    break;
            }
            if (squad != null)
                foreach (Vector3 mate in squad)
                    if (Flat(mate - o.Position).sqrMagnitude < 2.5f * 2.5f) score -= 4f; // spread out
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Turkish name for HUDs and debug windows.</summary>
    public static string Label(Tactic t)
    {
        switch (t)
        {
            case Tactic.TakeCover: return "Sipere geçiyor";
            case Tactic.Engage: return "Bakıp ateş ediyor";
            case Tactic.Suppress: return "Baskı ateşi";
            case Tactic.BlindFire: return "Kör ateş";
            case Tactic.Flank: return "Kuşatıyor";
            case Tactic.Advance: return "İlerliyor";
            case Tactic.Relocate: return "Yer değiştiriyor";
            case Tactic.Retreat: return "Geri çekiliyor";
            case Tactic.Reload: return "Şarjör değiştiriyor";
            case Tactic.EvadeGrenade: return "Bombadan kaçıyor";
            case Tactic.ThrowGrenade: return "Bomba atıyor";
            default: return "Saldırıyor";
        }
    }

    public static string Label(SquadRole r)
    {
        switch (r)
        {
            case SquadRole.Hold: return "Siperde";
            case SquadRole.Suppress: return "Baskıcı";
            case SquadRole.Flank: return "Kuşatıcı";
            case SquadRole.Grenadier: return "Bombacı";
            case SquadRole.Rush: return "Hücumcu";
            case SquadRole.Overwatch: return "Gözcü";
            default: return "—";
        }
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
