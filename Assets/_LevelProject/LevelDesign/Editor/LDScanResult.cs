using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public readonly struct LDLightData
{
    public readonly Vector3 Position;
    public readonly string Name;
    public readonly Object Source;

    public LDLightData(Vector3 position, string name, Object source = null)
    {
        Position = position;
        Name = name;
        Source = source;
    }
}

public readonly struct LDSightLine
{
    public readonly Vector3 From, To;
    public readonly bool Blocked;

    public LDSightLine(Vector3 from, Vector3 to, bool blocked)
    {
        From = from;
        To = to;
        Blocked = blocked;
    }
}

/// <summary>Everything one scan found; the lesson window and the scene drawer both read this.</summary>
public sealed class LDScanResult
{
    public string ScenePath = "";
    public List<LDPiece> Pieces = new List<LDPiece>();
    public List<LDFinding> Findings = new List<LDFinding>();
    public List<LDChainLink> Links = new List<LDChainLink>();
    public List<LDSightLine> SightLines = new List<LDSightLine>();
    public List<LDCoverPointData> CoverPoints = new List<LDCoverPointData>();
    public List<LDRoute> Routes = new List<LDRoute>();
    public List<LDZoneData> Zones = new List<LDZoneData>();
    /// <summary>Point and spot lights; directional light lights everything and is left out.</summary>
    public List<LDLightData> Lights = new List<LDLightData>();
    /// <summary>NavMesh path from the start zone to the exit zone; empty when either is missing or unreachable.</summary>
    public Vector3[] CriticalPath = new Vector3[0];
    /// <summary>Zones the critical path passes through, in order.</summary>
    public List<LDZoneType> ZoneOrder = new List<LDZoneType>();

    public bool HasZone(LDZoneType t) => Zones.Any(z => z.Type == t);

    public static readonly LDScanResult Empty = new LDScanResult();

    public static LDScanResult FromPieces(string scenePath, List<LDPiece> pieces, List<LDPiece> unassigned, List<LDCoverPointData> coverPoints = null)
    {
        var result = new LDScanResult
        {
            ScenePath = scenePath ?? "",
            Pieces = pieces,
            Findings = LDRules.Evaluate(pieces, unassigned),
            Links = LDRules.ChainLinks(pieces),
            CoverPoints = coverPoints ?? new List<LDCoverPointData>()
        };
        result.Findings.AddRange(LDRules.EvaluateCoverPoints(pieces, result.CoverPoints));
        return result;
    }

    /// <summary>Share of checked cover points hidden from the player entrance; -1 when none were checked.</summary>
    public float ProtectedShare
    {
        get
        {
            int checkedCount = CoverPoints.Count(p => p.Protected.HasValue);
            return checkedCount == 0 ? -1f : CoverPoints.Count(p => p.Protected == true) / (float)checkedCount;
        }
    }

    public int Count(LDRoleType r) => Pieces.Count(p => p.Role == r);
    public IEnumerable<LDPiece> OfRole(LDRoleType r) => Pieces.Where(p => p.Role == r);
    public IEnumerable<LDFinding> ForRules(int[] rules) => rules == null ? Enumerable.Empty<LDFinding>() : Findings.Where(f => rules.Contains(f.Rule));
    public bool HasError(params int[] rules) => ForRules(rules).Any(f => f.Severity == LDSeverity.Hata);
}
