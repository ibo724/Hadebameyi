using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Visual consistency & anti-"AI slop" auditor (A13) plus reader/writer for
/// Documents/Jam/AI_Varlik_Kaydi.md and Documents/Jam/Sanat_Kilavuzu.md.
/// </summary>
public static class JamSlopAuditor
{
    public const string AiLogRelativePath = "Documents/Jam/AI_Varlik_Kaydi.md";
    public const string ArtBibleRelativePath = "Documents/Jam/Sanat_Kilavuzu.md";

    public const string AiLogHeader =
        "# AI Varlık Kaydı\n\n" +
        "Jam boyunca AI ile üretilen her görsel, ses, model veya metin burada kayıt altına alınır; paletten/işleyiciden geçip onaylanmadan sahneye girmez.\n\n" +
        "| # | Tarih | Dosya | Araç | İstem / Not | Lisans | İnceleyen | Durum |\n" +
        "|---|---|---|---|---|---|---|---|\n";

    public sealed class Finding
    {
        public MessageType Severity;
        public string Category;
        public string Message;
        public UnityEngine.Object Target;
    }

    public sealed class AiAssetRow
    {
        public int Number;
        public string Date;
        public string AssetPath;
        public string Tool;
        public string PromptNote;
        public string License;
        public string Reviewer;
        public string Status;
    }

    public static string AiLogFullPath => Path.Combine(JamStudioStyle.ProjectRoot, AiLogRelativePath);
    public static string ArtBibleFullPath => Path.Combine(JamStudioStyle.ProjectRoot, ArtBibleRelativePath);

    /// <summary>Scans the open scene and Assets/_Game/Art for common visual slop issues.</summary>
    public static List<Finding> ScanActiveSceneAndArt()
    {
        var list = new List<Finding>();

        // 1. Default skybox check
        Material sky = RenderSettings.skybox;
        if (sky == null || sky.name.IndexOf("Default-Skybox", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            list.Add(new Finding
            {
                Severity = MessageType.Warning,
                Category = "Gökyüzü",
                Message = "Sahne varsayılan Unity gökyüzünü kullanıyor (veya gökyüzü boş). Atmosfer ön ayarı uygula.",
            });
        }

        // 2. Scene renderers: Default-Material or non-Jam URP Lit
        int defaultMatCount = 0;
        int unstyledLitCount = 0;
        int whiteParticles = 0;
        Renderer firstDefault = null;
        Renderer firstLit = null;
        ParticleSystem firstWhitePs = null;

        foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r == null) continue;
            if (r is ParticleSystemRenderer psr)
            {
                Material pm = psr.sharedMaterial;
                if (pm == null || pm.name.StartsWith("Default-Particle"))
                {
                    whiteParticles++;
                    if (firstWhitePs == null) firstWhitePs = r.GetComponent<ParticleSystem>();
                }
                continue;
            }
            if (r.GetComponent<TextMesh>() != null || r.GetComponent<WorldText>() != null) continue;

            foreach (Material m in r.sharedMaterials)
            {
                if (m == null || m.name.StartsWith("Default-Material") || m.name == "Lit")
                {
                    defaultMatCount++;
                    if (firstDefault == null) firstDefault = r;
                    break;
                }
                if (m.shader != null && m.shader.name.Contains("Universal Render Pipeline/Lit"))
                {
                    unstyledLitCount++;
                    if (firstLit == null) firstLit = r;
                    break;
                }
            }
        }

        if (defaultMatCount > 0)
        {
            list.Add(new Finding
            {
                Severity = MessageType.Error,
                Category = "Default-Material",
                Message = $"Sahnede {defaultMatCount} nesne Default-Material veya ham Lit kullanıyor. 'Palet & Tema' sekmesinden tema uygula.",
                Target = firstDefault != null ? firstDefault.gameObject : null,
            });
        }
        if (unstyledLitCount > 0)
        {
            list.Add(new Finding
            {
                Severity = MessageType.Warning,
                Category = "Shader Uyumu",
                Message = $"Sahnede {unstyledLitCount} nesne Jam/Matte yerine standart URP/Lit shader kullanıyor (görsel bütünlüğü bozabilir).",
                Target = firstLit != null ? firstLit.gameObject : null,
            });
        }
        if (whiteParticles > 0)
        {
            list.Add(new Finding
            {
                Severity = MessageType.Warning,
                Category = "Parçacık",
                Message = $"Sahnede {whiteParticles} parçacık sistemi varsayılan beyaz parçacık malzemesi kullanıyor. Kitin Vfx.Play sistemini kullan.",
                Target = firstWhitePs != null ? firstWhitePs.gameObject : null,
            });
        }

        // 3. Oversized textures & naming in Assets/_Game/Art
        if (AssetDatabase.IsValidFolder("Assets/_Game/Art"))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;
                string stem = Path.GetFileNameWithoutExtension(path);
                if (!JamStudioStyle.IsValidAsciiName(stem) || !stem.StartsWith("T_"))
                {
                    list.Add(new Finding
                    {
                        Severity = MessageType.Warning,
                        Category = "Adlandırma",
                        Message = $"Doku adı 'T_' öneki veya ASCII kuralına uymuyor: {Path.GetFileName(path)}",
                        Target = tex,
                    });
                }
                if (tex.width > 2048 || tex.height > 2048)
                {
                    list.Add(new Finding
                    {
                        Severity = MessageType.Warning,
                        Category = "Doku Boyutu",
                        Message = $"Çok büyük doku ({tex.width}×{tex.height}): {Path.GetFileName(path)}. Doku İşleyici ile 256–1024 arasına küçült.",
                        Target = tex,
                    });
                }
            }
        }

        // 4. Palette check
        if (Palette.Active == null)
        {
            list.Add(new Finding
            {
                Severity = MessageType.Error,
                Category = "Palet",
                Message = "Etkin proje paleti atanmamış! Sanat Stüdyosu → Palet & Tema sekmesinden bir paleti etkin yap.",
            });
        }

        return list;
    }

    /// <summary>Formats one Markdown table row for Documents/Jam/AI_Varlik_Kaydi.md.</summary>
    public static string FormatAiLogRow(AiAssetRow row)
    {
        return $"| {row.Number} | {Clean(row.Date)} | `{Clean(row.AssetPath)}` | {Clean(row.Tool)} | {Clean(row.PromptNote)} | {Clean(row.License)} | {Clean(row.Reviewer)} | {Clean(row.Status)} |";
    }

    public static List<AiAssetRow> ParseAiLog(string markdown)
    {
        var rows = new List<AiAssetRow>();
        if (string.IsNullOrEmpty(markdown)) return rows;
        foreach (string rawLine in markdown.Split('\n'))
        {
            string line = rawLine.Trim();
            if (!line.StartsWith("|") || line.StartsWith("|---") || line.StartsWith("| #")) continue;
            string[] cells = line.Split('|');
            if (cells.Length < 9) continue;
            if (!int.TryParse(cells[1].Trim(), out int num)) continue;
            rows.Add(new AiAssetRow
            {
                Number = num,
                Date = cells[2].Trim(),
                AssetPath = cells[3].Trim().Trim('`'),
                Tool = cells[4].Trim(),
                PromptNote = cells[5].Trim(),
                License = cells[6].Trim(),
                Reviewer = cells[7].Trim(),
                Status = cells[8].Trim(),
            });
        }
        return rows;
    }

    public static List<AiAssetRow> LoadAiLog()
    {
        string path = AiLogFullPath;
        if (!File.Exists(path)) return new List<AiAssetRow>();
        return ParseAiLog(File.ReadAllText(path, Encoding.UTF8));
    }

    public static void AppendAiLog(string assetPath, string tool, string promptNote, string license, string reviewer, string status)
    {
        string path = AiLogFullPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        List<AiAssetRow> existing = LoadAiLog();
        int nextNum = 1;
        foreach (AiAssetRow r in existing) if (r.Number >= nextNum) nextNum = r.Number + 1;

        var row = new AiAssetRow
        {
            Number = nextNum,
            Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            AssetPath = assetPath,
            Tool = tool,
            PromptNote = promptNote,
            License = license,
            Reviewer = reviewer,
            Status = status,
        };

        if (!File.Exists(path))
            File.WriteAllText(path, AiLogHeader, new UTF8Encoding(false));
        string current = File.ReadAllText(path, Encoding.UTF8);
        File.AppendAllText(path, (current.EndsWith("\n") ? "" : "\n") + FormatAiLogRow(row) + "\n", new UTF8Encoding(false));
    }

    /// <summary>Generates Documents/Jam/Sanat_Kilavuzu.md from the chosen Palette.</summary>
    public static string BuildArtBibleMarkdown(Palette palette)
    {
        if (palette == null) return "";
        var sb = new StringBuilder();
        sb.AppendLine("# Sanat Kılavuzu");
        sb.AppendLine();
        sb.AppendLine($"**Etkin Palet:** `{palette.name}` · Güncelleme: {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine();
        sb.AppendLine("## 3 Satırlık Kural");
        sb.AppendLine($"1. **Stil:** {(string.IsNullOrWhiteSpace(palette.style) ? "(Stil cümlesi yaz)" : palette.style)}");
        sb.AppendLine($"2. **Işık hikâyesi:** {(string.IsNullOrWhiteSpace(palette.mood) ? "(Işık hikâyesi yaz)" : palette.mood)}");
        sb.AppendLine("3. **Kısıt:** Sahnede yalnızca bu paletteki roller (`Jam/Matte`), palete indirgenmiş dokular (`T_*`) ve proje atmosfer ön ayarı kullanılır.");
        sb.AppendLine();
        sb.AppendLine("## Renk Rol Tablosu");
        sb.AppendLine();
        sb.AppendLine("| Rol | Ana Renk | Gölge Rengi | Malzeme Adı |");
        sb.AppendLine("|---|---|---|---|");
        if (palette.entries != null)
        {
            foreach (Palette.Entry e in palette.entries)
            {
                string hex = "#" + ColorUtility.ToHtmlStringRGB(e.color);
                string shade = "#" + ColorUtility.ToHtmlStringRGB(Palette.ShadeOf(e));
                sb.AppendLine($"| {e.role} | `{hex}` | `{shade}` | `M_{PaletteTools.Safe(e.role)}` |");
            }
        }
        sb.AppendLine();
        sb.AppendLine("## Arayüz (UI) Renkleri");
        sb.AppendLine($"- Panel: `#{ColorUtility.ToHtmlStringRGBA(palette.uiPanel)}`");
        sb.AppendLine($"- Yazı: `#{ColorUtility.ToHtmlStringRGB(palette.uiText)}`");
        sb.AppendLine($"- Vurgu: `#{ColorUtility.ToHtmlStringRGB(palette.uiAccent)}`");
        sb.AppendLine($"- Tehlike: `#{ColorUtility.ToHtmlStringRGB(palette.uiDanger)}`");
        return sb.ToString();
    }

    public static string WriteArtBible(Palette palette)
    {
        string path = ArtBibleFullPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, BuildArtBibleMarkdown(palette), new UTF8Encoding(false));
        return path;
    }

    private static string Clean(string s) =>
        string.IsNullOrEmpty(s) ? "" : s.Replace("|", "/").Replace("\n", " ").Replace("\r", "").Trim();
}
