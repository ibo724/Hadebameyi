using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Pure C# Markdown table parser/writer for Documents/Jam/Hata_Listesi.md, 100% compatible with
/// BugReporter (F8). Also parses scene/coordinate strings so QA can teleport SceneView to any bug.
/// </summary>
public static class JamBugBoard
{
    public const string RelativePath = "Documents/Jam/Hata_Listesi.md";

    public static readonly string[] Severities = { "Yüksek", "Orta", "Düşük" };
    public static readonly string[] Statuses = { "Açık", "İnceleniyor", "Çözüldü" };

    private static readonly Regex PlaceCoordRegex = new Regex(
        @"^(?<scene>[^(]*)\(\s*(?<x>-?\d+(?:[.,]\d+)?)\s*[;,]\s*(?<y>-?\d+(?:[.,]\d+)?)\s*[;,]\s*(?<z>-?\d+(?:[.,]\d+)?)\s*\)",
        RegexOptions.Compiled);

    private static readonly Regex ScreenshotRegex = new Regex(
        @"\[ekran görüntüsü\]\((?<path>[^)]+)\)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public sealed class BugRow
    {
        public int Number;
        public string Date = "";
        public string Reporter = "";
        public string Place = "";
        public string Description = "";
        public string Repro = "";
        public string Severity = "Orta";
        public string Owner = "";
        public string Status = "Açık";

        public bool IsEmptyPlaceholder => string.IsNullOrWhiteSpace(Date) && string.IsNullOrWhiteSpace(Description);

        public string ExtractScreenshotRelativePath()
        {
            if (string.IsNullOrEmpty(Description)) return null;
            Match m = ScreenshotRegex.Match(Description);
            return m.Success ? m.Groups["path"].Value.Trim() : null;
        }
    }

    public static string FullPath => Path.Combine(JamStudioStyle.ProjectRoot, RelativePath);

    public static List<BugRow> Parse(string markdown)
    {
        var list = new List<BugRow>();
        if (string.IsNullOrEmpty(markdown)) return list;
        foreach (string raw in markdown.Split('\n'))
        {
            string line = raw.Trim();
            if (!line.StartsWith("|") || line.StartsWith("|---") || line.StartsWith("| #")) continue;
            string[] c = line.Split('|');
            if (c.Length < 10) continue;
            if (!int.TryParse(c[1].Trim(), out int num)) continue;
            list.Add(new BugRow
            {
                Number = num,
                Date = c[2].Trim(),
                Reporter = c[3].Trim(),
                Place = c[4].Trim(),
                Description = c[5].Trim(),
                Repro = c[6].Trim(),
                Severity = string.IsNullOrWhiteSpace(c[7]) ? "Orta" : c[7].Trim(),
                Owner = c[8].Trim(),
                Status = string.IsNullOrWhiteSpace(c[9]) ? "Açık" : c[9].Trim(),
            });
        }
        return list;
    }

    public static string Serialize(IEnumerable<BugRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Hata listesi");
        sb.AppendLine();
        sb.AppendLine("Oyun testinde bulunan her hata bir satır. Düzelten kişi \"Durum\"u günceller.");
        sb.AppendLine();
        sb.AppendLine("| # | Tarih | Bulan | Sahne / yer | Ne oldu | Nasıl tekrar edilir | Önem (Yüksek / Orta / Düşük) | Sorumlu | Durum |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
        foreach (BugRow r in rows)
        {
            sb.Append("| ").Append(r.Number)
              .Append(" | ").Append(Clean(r.Date))
              .Append(" | ").Append(Clean(r.Reporter))
              .Append(" | ").Append(Clean(r.Place))
              .Append(" | ").Append(Clean(r.Description))
              .Append(" | ").Append(Clean(r.Repro))
              .Append(" | ").Append(Clean(r.Severity))
              .Append(" | ").Append(Clean(r.Owner))
              .Append(" | ").Append(Clean(r.Status))
              .AppendLine(" |");
        }
        return sb.ToString();
    }

    public static List<BugRow> LoadFromDisk()
    {
        string path = FullPath;
        if (!File.Exists(path)) return new List<BugRow>();
        return Parse(File.ReadAllText(path, Encoding.UTF8));
    }

    public static void SaveToDisk(IEnumerable<BugRow> rows)
    {
        string path = FullPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, Serialize(rows), new UTF8Encoding(false));
    }

    /// <summary>Parses a BugReporter place field like "Level01 (12.5; 0; -4)" into scene name and position.</summary>
    public static bool TryParsePlace(string place, out string sceneName, out Vector3 position)
    {
        sceneName = "";
        position = Vector3.zero;
        if (string.IsNullOrWhiteSpace(place)) return false;
        Match m = PlaceCoordRegex.Match(place.Trim());
        if (!m.Success) return false;
        sceneName = m.Groups["scene"].Value.Trim();
        if (TryFloat(m.Groups["x"].Value, out float x)
            && TryFloat(m.Groups["y"].Value, out float y)
            && TryFloat(m.Groups["z"].Value, out float z))
        {
            position = new Vector3(x, y, z);
            return true;
        }
        return false;
    }

    private static bool TryFloat(string s, out float value) =>
        float.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static string Clean(string s) =>
        string.IsNullOrEmpty(s) ? "" : s.Replace("|", "/").Replace("\n", " ").Replace("\r", "").Trim();
}
