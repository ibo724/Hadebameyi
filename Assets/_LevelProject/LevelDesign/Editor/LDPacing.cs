using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public readonly struct LDZoneData
{
    public readonly LDZoneType Type;
    public readonly Bounds Bounds;
    public readonly string Name;
    public readonly Object Source;

    public LDZoneData(LDZoneType type, Bounds bounds, string name, Object source = null)
    {
        Type = type;
        Bounds = bounds;
        Name = name;
        Source = source;
    }
}

/// <summary>Critical path and pacing: in which order the player meets tension, combat and rest. Pure; the scanner supplies the path.</summary>
public static class LDPacing
{
    public static string ZoneLabel(LDZoneType t)
    {
        switch (t)
        {
            case LDZoneType.Baslangic: return "Başlangıç";
            case LDZoneType.Gerilim: return "Gerilim";
            case LDZoneType.Catisma: return "Çatışma";
            case LDZoneType.Dinlenme: return "Dinlenme";
            default: return "Çıkış";
        }
    }

    /// <summary>Distance along the polyline to the point on it closest to p (flattened).</summary>
    public static float AlongPath(Vector3[] path, Vector3 p)
    {
        float best = float.MaxValue, along = 0f, walked = 0f;
        for (int i = 1; i < path.Length; i++)
        {
            Vector3 a = Flat(path[i - 1]), b = Flat(path[i]);
            Vector3 c = Closest(a, b, Flat(p));
            float d = Vector3.Distance(c, Flat(p));
            if (d < best)
            {
                best = d;
                along = walked + Vector3.Distance(a, c);
            }
            walked += Vector3.Distance(a, b);
        }
        return along;
    }

    public static float DistanceToPath(Vector3[] path, Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 1; i < path.Length; i++)
            best = Mathf.Min(best, Vector3.Distance(Closest(Flat(path[i - 1]), Flat(path[i]), Flat(p)), Flat(p)));
        return best;
    }

    /// <summary>Rule 16 without the path: a level with zones needs a start and an exit. Silent when there are no zones.</summary>
    public static List<LDFinding> EvaluateZones(IReadOnlyList<LDZoneData> zones)
    {
        var findings = new List<LDFinding>();
        if (zones.Count == 0) return findings;
        if (!zones.Any(z => z.Type == LDZoneType.Baslangic))
            findings.Add(new LDFinding(LDSeverity.Hata, 16, "Başlangıç bölgesi yok: kritik yol nereden başlıyor?", Vector3.zero));
        if (!zones.Any(z => z.Type == LDZoneType.Cikis))
            findings.Add(new LDFinding(LDSeverity.Hata, 16, "Çıkış bölgesi yok: kritik yol nerede bitiyor?", Vector3.zero));
        return findings;
    }

    /// <summary>Rule 17: zones in the order the critical path meets them.</summary>
    public static List<LDFinding> EvaluateOrder(List<LDZoneType> order)
    {
        var findings = new List<LDFinding>();
        var inner = order.Where(t => t != LDZoneType.Baslangic && t != LDZoneType.Cikis).ToList();
        if (inner.Count > 0 && inner[0] == LDZoneType.Catisma)
            findings.Add(new LDFinding(LDSeverity.Uyari, 17, "Oyuncu ısınmadan çatışmaya giriyor: ilk çatışmadan önce bir gerilim alanı (koridor, sesler, ipuçları) koy", Vector3.zero));
        for (int i = 1; i < inner.Count; i++)
            if (inner[i] == LDZoneType.Catisma && inner[i - 1] == LDZoneType.Catisma)
                findings.Add(new LDFinding(LDSeverity.Uyari, 17, "İki çatışma arka arkaya: araya nefes alınacak bir dinlenme ya da gerilim alanı koy", Vector3.zero));
        if (inner.Contains(LDZoneType.Catisma) && !inner.Contains(LDZoneType.Dinlenme))
            findings.Add(new LDFinding(LDSeverity.Uyari, 17, "Hiç dinlenme alanı yok: çatışmadan sonra oyuncunun nefes alacağı, ödül ve hikâye bulacağı bir yer ekle", Vector3.zero));
        if (order.Count > 0)
            findings.Add(new LDFinding(LDSeverity.Bilgi, 17, "Tempo: " + string.Join(" → ", order.Select(ZoneLabel)), Vector3.zero));
        return findings;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    private static Vector3 Closest(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
        return a + ab * t;
    }
}
