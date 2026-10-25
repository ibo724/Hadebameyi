using UnityEngine;

/// <summary>A role-tagged piece as the rules see it: plain data, so rules run without a scene.</summary>
public readonly struct LDPiece
{
    public readonly string Name;
    public readonly LDRoleType Role;
    public readonly Bounds Bounds;
    public readonly Object Source;
    /// <summary>For stairs: horizontal length along the rising direction; 0 when unknown (the box's longer side is used).</summary>
    public readonly float StairRun;

    public LDPiece(string name, LDRoleType role, Bounds bounds, Object source = null, float stairRun = 0f)
    {
        Name = name;
        Role = role;
        Bounds = bounds;
        Source = source;
        StairRun = stairRun;
    }
}
