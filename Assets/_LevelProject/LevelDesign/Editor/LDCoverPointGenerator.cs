using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>A cover point as the rules see it. Facing points at the cover; Protected is set by the scene scan.</summary>
public readonly struct LDCoverPointData
{
    public readonly Vector3 Position, Facing;
    public readonly LDCoverHeight Height;
    public readonly Object Source;
    /// <summary>Hidden from the player entrance; null when not checked.</summary>
    public readonly bool? Protected;

    public LDCoverPointData(Vector3 position, Vector3 facing, LDCoverHeight height, Object source = null, bool? isProtected = null)
    {
        Position = position;
        Facing = facing;
        Height = height;
        Source = source;
        Protected = isProtected;
    }

    public LDCoverPointData WithProtection(bool value) => new LDCoverPointData(Position, Facing, Height, Source, value);
}

/// <summary>Places cover points along cover pieces so the AI knows where it can hide and from which side.</summary>
public static class LDCoverPointGenerator
{
    public const string RootName = "LD_SiperNoktalari";
    public const float Spacing = 1.5f;
    public const float Offset = 0.6f;
    public const float NavSnap = 0.6f;

    /// <summary>Points on the long sides of low and high cover, and on all four sides of blocks.</summary>
    public static List<LDCoverPointData> PointsFor(LDPiece piece)
    {
        var points = new List<LDCoverPointData>();
        if (!LDRules.IsCover(piece.Role)) return points;
        Bounds b = piece.Bounds;
        LDCoverHeight height = piece.Role == LDRoleType.AlcakSiper ? LDCoverHeight.Alcak : LDCoverHeight.Yuksek;
        bool alongX = b.size.x >= b.size.z;

        if (piece.Role == LDRoleType.Blok || alongX)
        {
            AddSide(points, b, Vector3.forward, height);
            AddSide(points, b, Vector3.back, height);
        }
        if (piece.Role == LDRoleType.Blok || !alongX)
        {
            AddSide(points, b, Vector3.right, height);
            AddSide(points, b, Vector3.left, height);
        }
        return points;
    }

    private static void AddSide(List<LDCoverPointData> points, Bounds b, Vector3 normal, LDCoverHeight height)
    {
        bool zSide = normal.z != 0f;
        float length = zSide ? b.size.x : b.size.z;
        float depth = zSide ? b.extents.z : b.extents.x;
        Vector3 along = zSide ? Vector3.right : Vector3.forward;
        int count = Mathf.Max(1, Mathf.FloorToInt(length / Spacing + 0.001f));
        for (int i = 0; i < count; i++)
        {
            float t = -length / 2f + length * (i + 0.5f) / count;
            Vector3 p = new Vector3(b.center.x, b.min.y, b.center.z) + along * t + normal * (depth + Offset);
            points.Add(new LDCoverPointData(p, -normal, height));
        }
    }

    /// <summary>Replaces the scene's cover points with fresh ones for every cover piece, snapped to the NavMesh when baked.</summary>
    public static GameObject Generate(IEnumerable<LDPiece> pieces)
    {
        Clear();
        var root = new GameObject(RootName);
        bool baked = NavMesh.CalculateTriangulation().vertices.Length > 0;
        int index = 0;
        foreach (LDPiece piece in pieces)
        foreach (LDCoverPointData data in PointsFor(piece))
        {
            Vector3 position = data.Position;
            if (baked && NavMesh.SamplePosition(position, out NavMeshHit hit, NavSnap, NavMesh.AllAreas)) position = hit.position;
            var go = new GameObject($"SN_{piece.Name}_{++index}");
            go.transform.SetParent(root.transform, false);
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(data.Facing, Vector3.up));
            go.AddComponent<LDCoverPoint>().height = data.Height;
        }
        Undo.RegisterCreatedObjectUndo(root, "LD siper noktası üret");
        return root;
    }

    public static void Clear()
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == RootName) Undo.DestroyObjectImmediate(root);
    }
}
