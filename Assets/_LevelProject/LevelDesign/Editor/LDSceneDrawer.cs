using UnityEditor;
using UnityEngine;

/// <summary>Draws roles, the 1 m cover line, cover chain distances, narrow gaps and sightlines from the last scan.</summary>
[InitializeOnLoad]
public static class LDSceneDrawer
{
    private static readonly Color Good = new Color(0.3f, 0.85f, 0.4f);
    private static readonly Color Warn = new Color(0.95f, 0.8f, 0.2f);
    private static readonly Color Bad = new Color(0.95f, 0.25f, 0.2f);
    private static readonly Color Route = new Color(1f, 0.55f, 0.2f);
    // Reused for every exposure square: the map can hold a thousand of them per repaint.
    private static readonly Vector3[] Quad = new Vector3[4];

    static LDSceneDrawer()
    {
        SceneView.duringSceneGui += Draw;
        LDScanService.Changed += SceneView.RepaintAll;
    }

    private static bool? enabled;

    public static bool Enabled
    {
        get => enabled ?? (enabled = EditorPrefs.GetBool(LDProgress.Key("overlay"), true)).Value;
        set
        {
            enabled = value;
            EditorPrefs.SetBool(LDProgress.Key("overlay"), value);
            SceneView.RepaintAll();
        }
    }

    public static Color RoleColor(LDRoleType r)
    {
        switch (r)
        {
            case LDRoleType.Zemin: return new Color(0.5f, 0.5f, 0.5f);
            case LDRoleType.Duvar: return new Color(0.35f, 0.35f, 0.35f);
            case LDRoleType.AlcakSiper: return new Color(0.95f, 0.75f, 0.2f);
            case LDRoleType.YuksekSiper: return new Color(0.95f, 0.5f, 0.15f);
            case LDRoleType.Blok: return new Color(0.45f, 0.55f, 0.7f);
            case LDRoleType.Kapi: return new Color(0.2f, 0.8f, 0.9f);
            case LDRoleType.OyuncuGirisi: return new Color(0.2f, 0.8f, 0.4f);
            case LDRoleType.Merdiven: return new Color(0.7f, 0.5f, 0.9f);
            case LDRoleType.YerIsareti: return new Color(1f, 0.35f, 0.6f);
            default: return new Color(0.9f, 0.25f, 0.2f);
        }
    }

    private static void Draw(SceneView view)
    {
        if (Event.current.type != EventType.Repaint || !Enabled) return;
        LDScanResult scan = LDScanService.Last;

        foreach (LDPiece piece in scan.Pieces)
        {
            Bounds b = piece.Bounds;
            Handles.color = RoleColor(piece.Role);
            if (b.size == Vector3.zero) Handles.DrawWireDisc(b.center, Vector3.up, 0.5f, 2f);
            else Handles.DrawWireCube(b.center, b.size);
            Handles.Label(new Vector3(b.center.x, b.max.y + 0.2f, b.center.z), LDRules.RoleLabel(piece.Role));

            if (piece.Role == LDRoleType.AlcakSiper)
            {
                float y = LDRules.FloorTopUnder(scan.Pieces, b) + 1f;
                Handles.color = Good;
                bool alongX = b.size.x >= b.size.z;
                Vector3 a = alongX ? new Vector3(b.min.x, y, b.center.z) : new Vector3(b.center.x, y, b.min.z);
                Vector3 c = alongX ? new Vector3(b.max.x, y, b.center.z) : new Vector3(b.center.x, y, b.max.z);
                Handles.DrawLine(a, c, 3f);
            }
        }

        foreach (LDChainLink link in scan.Links)
        {
            Vector3 from = FacingPoint(link.From.Bounds, link.To.Bounds), to = FacingPoint(link.To.Bounds, link.From.Bounds);
            bool ok = link.Distance >= LDRules.ChainMin - LDRules.Epsilon && link.Distance <= LDRules.ChainMax + LDRules.Epsilon;
            Handles.color = ok ? Good : Warn;
            Handles.DrawLine(from, to, 2f);
            Handles.Label((from + to) * 0.5f, LDRules.M(link.Distance) + " m");
        }

        Handles.color = Bad;
        foreach (LDFinding f in scan.Findings)
            if (f.Rule == 4) Handles.DrawWireDisc(f.Position, Vector3.up, 0.6f, 4f);

        // Cover points: green hidden from the player entrance, red exposed, grey meant for other directions.
        foreach (LDCoverPointData point in scan.CoverPoints)
        {
            Handles.color = point.Protected == true ? Good : point.Protected == false ? Bad : new Color(0.6f, 0.6f, 0.6f);
            Vector3 p = point.Position + Vector3.up * 0.05f;
            Handles.DrawWireDisc(p, Vector3.up, point.Height == LDCoverHeight.Alcak ? 0.2f : 0.3f, 2f);
            Handles.DrawLine(p, p + point.Facing * 0.45f, 2f);
        }

        // Exposure map: translucent squares on the floor, red where the viewpoint sees you.
        float half = LDExposure.Cell * 0.45f;
        foreach (LDExposureSample s in LDExposure.Last)
        {
            Vector3 c = s.Position + Vector3.up * 0.03f;
            Color fill = s.Visible ? new Color(Bad.r, Bad.g, Bad.b, 0.25f) : new Color(Good.r, Good.g, Good.b, 0.25f);
            Quad[0] = c + new Vector3(-half, 0, -half);
            Quad[1] = c + new Vector3(-half, 0, half);
            Quad[2] = c + new Vector3(half, 0, half);
            Quad[3] = c + new Vector3(half, 0, -half);
            Handles.DrawSolidRectangleWithOutline(Quad, fill, Color.clear);
        }

        // Pacing zones and the critical path through them.
        foreach (LDZoneData zone in scan.Zones)
        {
            Handles.color = LDZone.ColorOf(zone.Type);
            Handles.DrawWireCube(zone.Bounds.center, zone.Bounds.size);
            Handles.Label(new Vector3(zone.Bounds.center.x, zone.Bounds.max.y + 0.3f, zone.Bounds.center.z), "Bölge: " + LDPacing.ZoneLabel(zone.Type));
        }
        if (scan.CriticalPath.Length > 1)
        {
            Handles.color = new Color(0.35f, 0.65f, 1f);
            var lifted = new Vector3[scan.CriticalPath.Length];
            for (int i = 0; i < lifted.Length; i++) lifted[i] = scan.CriticalPath[i] + Vector3.up * 0.25f;
            Handles.DrawAAPolyLine(6f, lifted);
        }

        // Enemy routes, with an arrow where each one finally reaches the player.
        Handles.color = Route;
        foreach (LDRoute route in scan.Routes)
        {
            var lifted = new Vector3[route.Corners.Length];
            for (int i = 0; i < lifted.Length; i++) lifted[i] = route.Corners[i] + Vector3.up * 0.15f;
            Handles.DrawAAPolyLine(4f, lifted);
            if (lifted.Length == 0 || route.Approach == Vector3.zero) continue;
            Vector3 end = lifted[lifted.Length - 1];
            Vector3 tail = end - route.Approach * 2.5f;
            Handles.DrawAAPolyLine(6f, tail, end - route.Approach * 0.6f);
            Handles.ConeHandleCap(0, end - route.Approach * 0.6f, Quaternion.LookRotation(route.Approach), 0.5f, EventType.Repaint);
        }

        foreach (LDSightLine line in scan.SightLines)
        {
            Handles.color = line.Blocked ? Good : Warn;
            Handles.DrawDottedLine(line.From, line.To, 4f);
        }
    }

    /// <summary>The point on a's outline, just above its base, that faces b.</summary>
    private static Vector3 FacingPoint(Bounds a, Bounds b)
    {
        return new Vector3(Axis(a.min.x, a.max.x, b.min.x, b.max.x), a.min.y + 0.05f, Axis(a.min.z, a.max.z, b.min.z, b.max.z));
    }

    private static float Axis(float aMin, float aMax, float bMin, float bMax)
    {
        if (aMax < bMin) return aMax;
        if (bMax < aMin) return aMin;
        return (Mathf.Max(aMin, bMin) + Mathf.Min(aMax, bMax)) * 0.5f;
    }
}
