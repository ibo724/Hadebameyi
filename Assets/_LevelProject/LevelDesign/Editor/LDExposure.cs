using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public readonly struct LDExposureSample
{
    public readonly Vector3 Position;
    public readonly bool Visible;

    public LDExposureSample(Vector3 position, bool visible)
    {
        Position = position;
        Visible = visible;
    }
}

/// <summary>Which walkable spots a viewpoint can see: red where you stand exposed, green where you can hide.</summary>
public static class LDExposure
{
    public const float Cell = 1f;
    /// <summary>Checked at chest height of someone standing on the spot.</summary>
    public const float Body = 1.2f;

    public static List<LDExposureSample> Last = new List<LDExposureSample>();
    public static string LastViewpointName = "";

    /// <summary>Samples the NavMesh every metre over the floors and tests line of sight from the eye. Empty without a NavMesh.</summary>
    public static List<LDExposureSample> Compute(IReadOnlyList<LDPiece> pieces, Vector3 eye, GameObject ignore)
    {
        var samples = new List<LDExposureSample>();
        if (NavMesh.CalculateTriangulation().vertices.Length == 0) return samples;

        bool any = false;
        Bounds area = default;
        foreach (LDPiece p in pieces)
        {
            if (p.Role != LDRoleType.Zemin) continue;
            if (any) area.Encapsulate(p.Bounds); else area = p.Bounds;
            any = true;
        }
        if (!any) return samples;

        Physics.SyncTransforms();
        for (float x = area.min.x + Cell / 2f; x < area.max.x; x += Cell)
        for (float z = area.min.z + Cell / 2f; z < area.max.z; z += Cell)
        {
            var probe = new Vector3(x, area.max.y, z);
            if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, Cell * 0.5f, NavMesh.AllAreas)) continue;
            bool visible = !LDSceneScanner.IsBlocked(eye, hit.position + Vector3.up * Body, ignore, null);
            samples.Add(new LDExposureSample(hit.position, visible));
        }
        return samples;
    }

    public static float VisibleShare(List<LDExposureSample> samples)
    {
        if (samples.Count == 0) return 0f;
        int visible = 0;
        foreach (LDExposureSample s in samples) if (s.Visible) visible++;
        return visible / (float)samples.Count;
    }
}
