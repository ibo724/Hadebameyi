using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>A Markdown report card of a level: what it contains, how it plays for the AI, and every finding.</summary>
public static class LDReport
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string SceneName(LDScanResult scan) => string.IsNullOrEmpty(scan.ScenePath) ? "Adsiz" : Path.GetFileNameWithoutExtension(scan.ScenePath);

    public static string FileName(LDScanResult scan, DateTime when) => $"Karne_{SceneName(scan)}_{when.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)}.md";

    public static string Build(LDScanResult scan, DateTime when)
    {
        var md = new StringBuilder();
        md.AppendLine($"# Level karnesi: {SceneName(scan)}");
        md.AppendLine();
        md.AppendLine($"Tarih: {when.ToString("dd.MM.yyyy HH:mm", Turkish)}");
        md.AppendLine();

        int errors = scan.Findings.Count(f => f.Severity == LDSeverity.Hata);
        int warnings = scan.Findings.Count(f => f.Severity == LDSeverity.Uyari);
        md.AppendLine("## Özet");
        md.AppendLine();
        md.AppendLine("| Önem | Adet |");
        md.AppendLine("|---|---|");
        md.AppendLine($"| Hata | {errors} |");
        md.AppendLine($"| Uyarı | {warnings} |");
        md.AppendLine($"| Bilgi | {scan.Findings.Count(f => f.Severity == LDSeverity.Bilgi)} |");
        md.AppendLine();
        md.AppendLine(errors > 0 ? "Önce hataları düzelt: level ya oynanmıyor ya da yapay zekâ onu kullanamıyor."
            : warnings > 0 ? "Oynanabilir; uyarılar tasarım kararlarıdır, her birini bilerek kabul et ya da düzelt."
            : "Kurallardan temiz geçiyor. Şimdi oynayarak ve test düşmanlarıyla hissi kontrol et.");
        md.AppendLine();

        md.AppendLine("## Yapı");
        md.AppendLine();
        md.AppendLine("| Rol | Adet |");
        md.AppendLine("|---|---|");
        foreach (LDRoleType role in (LDRoleType[])Enum.GetValues(typeof(LDRoleType)))
            if (scan.Count(role) > 0) md.AppendLine($"| {LDRules.RoleLabel(role)} | {scan.Count(role)} |");
        md.AppendLine();

        md.AppendLine("## Siper");
        md.AppendLine();
        int chained = scan.Links.Count(l => l.Distance >= LDRules.ChainMin - LDRules.Epsilon && l.Distance <= LDRules.ChainMax + LDRules.Epsilon);
        md.AppendLine($"- Siper zinciri: {scan.Links.Count} siperin {chained} tanesinin en yakın komşusu 3–6 m arasında.");
        md.AppendLine(scan.CoverPoints.Count == 0
            ? "- Siper noktası yok (Ders 2)."
            : $"- {scan.CoverPoints.Count} siper noktası" + (scan.ProtectedShare < 0 ? "." : $"; oyuncuya karşı olanların %{Mathf.RoundToInt(scan.ProtectedShare * 100)}'i gerçekten saklı."));
        md.AppendLine();

        md.AppendLine("## Düşman rotaları");
        md.AppendLine();
        if (scan.Routes.Count == 0) md.AppendLine("- Rota yok (NavMesh bake edilmemiş ya da düşman girişi yok).");
        foreach (LDRoute route in scan.Routes)
            md.AppendLine($"- {route.Name}: {LDRules.M(route.Length)} m, {LDRoutes.CompassFrom(route.Approach)} yönünden geliyor.");
        if (scan.Routes.Count >= 2)
            md.AppendLine($"- Rotalar arası en büyük açı: {Mathf.RoundToInt(LDRoutes.MaxSpread(scan.Routes.Select(r => r.Approach).ToList()))}°.");
        md.AppendLine();

        md.AppendLine("## Tempo");
        md.AppendLine();
        md.AppendLine(scan.ZoneOrder.Count == 0
            ? "- Kritik yol yok (Ders 4: başlangıç ve çıkış bölgesi gerekli)."
            : $"- {string.Join(" → ", scan.ZoneOrder.Select(LDPacing.ZoneLabel))} ({LDRules.M(LDRoutes.Length(scan.CriticalPath))} m).");
        md.AppendLine();

        md.AppendLine("## Okunabilirlik");
        md.AppendLine();
        md.AppendLine($"- {scan.Lights.Count} yerel ışık, {scan.Count(LDRoleType.YerIsareti)} yer işareti.");
        md.AppendLine();

        md.AppendLine("## Bulgular");
        md.AppendLine();
        foreach (LDSeverity severity in new[] { LDSeverity.Hata, LDSeverity.Uyari, LDSeverity.Bilgi })
        {
            var group = scan.Findings.Where(f => f.Severity == severity).OrderBy(f => f.Rule).ToList();
            if (group.Count == 0) continue;
            md.AppendLine($"### {(severity == LDSeverity.Hata ? "Hatalar" : severity == LDSeverity.Uyari ? "Uyarılar" : "Bilgiler")}");
            md.AppendLine();
            foreach (LDFinding f in group) md.AppendLine($"- Kural {f.Rule}: {f.Message}");
            md.AppendLine();
        }
        return md.ToString();
    }

    /// <summary>Writes the report under the project's Documents/Karneler folder and returns its path.</summary>
    public static string Save(LDScanResult scan)
    {
        DateTime now = DateTime.Now;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Documents", "Karneler"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, FileName(scan, now));
        File.WriteAllText(path, Build(scan, now), new UTF8Encoding(false));
        return path;
    }
}
