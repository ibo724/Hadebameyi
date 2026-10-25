using System.Collections.Generic;
using UnityEngine;

/// <summary>An enemy's NavMesh path to the player entrance, and the direction it finally comes from.</summary>
public readonly struct LDRoute
{
    public readonly string Name;
    public readonly Vector3[] Corners;
    /// <summary>Flat direction of travel over the last few metres; the player sees the enemy come from the opposite side.</summary>
    public readonly Vector3 Approach;
    public readonly float Length;
    public readonly Object Source;

    public LDRoute(string name, Vector3[] corners, Vector3 approach, Object source)
    {
        Name = name;
        Corners = corners;
        Approach = approach;
        Length = LDRoutes.Length(corners);
        Source = source;
    }
}

/// <summary>Route geometry for the flank rule. Pure; the scanner supplies NavMesh paths.</summary>
public static class LDRoutes
{
    public const float ApproachRadius = 8f;
    public const float MinFlankAngle = 45f;

    /// <summary>Direction of travel where the path enters the circle of ApproachRadius around the target (flattened).</summary>
    public static Vector3 ApproachDirection(Vector3[] corners, Vector3 target)
    {
        Vector3 t = Flat(target);
        for (int i = corners.Length - 1; i >= 1; i--)
        {
            Vector3 a = Flat(corners[i - 1]), b = Flat(corners[i]);
            if (Vector3.Distance(a, t) < ApproachRadius) continue;
            // a is outside, b inside: bisect for the crossing point.
            float lo = 0f, hi = 1f;
            for (int k = 0; k < 20; k++)
            {
                float mid = (lo + hi) / 2f;
                if (Vector3.Distance(Vector3.Lerp(a, b, mid), t) >= ApproachRadius) lo = mid; else hi = mid;
            }
            return Direction(Vector3.Lerp(a, b, lo), t);
        }
        return corners.Length > 0 ? Direction(Flat(corners[0]), t) : Vector3.zero;
    }

    /// <summary>The widest angle in degrees between any two approach directions; 0 for fewer than two.</summary>
    public static float MaxSpread(IReadOnlyList<Vector3> directions)
    {
        float max = 0f;
        for (int i = 0; i < directions.Count; i++)
        for (int j = i + 1; j < directions.Count; j++)
            max = Mathf.Max(max, Vector3.Angle(Flat(directions[i]), Flat(directions[j])));
        return max;
    }

    public static float Length(Vector3[] corners)
    {
        float total = 0f;
        for (int i = 1; i < corners.Length; i++) total += Vector3.Distance(corners[i - 1], corners[i]);
        return total;
    }

    private static readonly string[] Compass = { "kuzey", "kuzeydoğu", "doğu", "güneydoğu", "güney", "güneybatı", "batı", "kuzeybatı" };

    /// <summary>The compass side an enemy comes from, given its direction of travel (+Z is north).</summary>
    public static string CompassFrom(Vector3 approach)
    {
        Vector3 from = -Flat(approach);
        float angle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
        int index = ((Mathf.RoundToInt(angle / 45f) % 8) + 8) % 8;
        return Compass[index];
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private static Vector3 Direction(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        return d.sqrMagnitude < 0.0001f ? Vector3.zero : d.normalized;
    }
}
