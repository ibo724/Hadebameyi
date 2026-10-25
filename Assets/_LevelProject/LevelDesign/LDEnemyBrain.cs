using System.Collections.Generic;
using UnityEngine;

/// <summary>A cover point as the test enemy weighs it. Visible means the player can see someone hiding there.</summary>
public readonly struct LDCoverCandidate
{
    public readonly Vector3 Position, Facing;
    public readonly bool Visible, Occupied;

    public LDCoverCandidate(Vector3 position, Vector3 facing, bool visible, bool occupied)
    {
        Position = position;
        Facing = facing;
        Visible = visible;
        Occupied = occupied;
    }
}

/// <summary>
/// The test enemy's decisions, kept free of Unity objects so they can be tested.
/// F.E.A.R.-style in spirit: hide behind cover that faces the player, keep a fighting distance,
/// and let a second enemy take a different angle around the player.
/// </summary>
public static class LDEnemyBrain
{
    public const float IdealRange = 10f;
    public const float MinRange = 3f;
    public const float FlankAngle = 60f;
    public const float FlankBonus = 8f;
    public const float TravelWeight = 0.3f;
    public const float MaxCoverTime = 6f;

    /// <summary>Index of the best cover, or -1. With an ally position, points at least FlankAngle around the player from the ally are preferred.</summary>
    public static int ChooseCover(IReadOnlyList<LDCoverCandidate> candidates, Vector3 self, Vector3 player, Vector3? ally)
    {
        int best = -1;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < candidates.Count; i++)
        {
            LDCoverCandidate c = candidates[i];
            if (c.Occupied || c.Visible || !LDCoverPoint.FacesThreat(c.Position, c.Facing, player)) continue;
            float range = Flat(c.Position - player).magnitude;
            if (range < MinRange) continue;
            float score = -Mathf.Abs(range - IdealRange) - TravelWeight * Flat(c.Position - self).magnitude;
            if (ally.HasValue && AngleAround(player, ally.Value, c.Position) >= FlankAngle) score += FlankBonus;
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Angle in degrees between two positions as seen from the centre, ignoring height.</summary>
    public static float AngleAround(Vector3 center, Vector3 a, Vector3 b) => Vector3.Angle(Flat(a - center), Flat(b - center));

    /// <summary>Leave cover when the player can see it, or after staying too long in one place.</summary>
    public static bool ShouldRelocate(bool coverVisible, float secondsInCover) => coverVisible || secondsInCover > MaxCoverTime;

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
