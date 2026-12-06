using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// High-resolution screenshot & itch.io cover capture (A20), itch.io page description generator,
/// and _Game asset import settings & naming auditor (A18).
/// </summary>
public static class JamMediaCapture
{
    public const string CaptureFolderRelative = "Logs/Captures/Itch";

    /// <summary>Renders an off-screen PNG from the specified camera (works in Edit Mode & Play Mode).</summary>
    public static string CaptureCamera(Camera cam, int width, int height, string label)
    {
        if (cam == null) return null;
        string folder = Path.Combine(JamStudioStyle.ProjectRoot, CaptureFolderRelative);
        Directory.CreateDirectory(folder);
        string safe = JamStudioStyle.SanitizeAscii(label, "Ekran");
        string fullPath = Path.Combine(folder, $"{safe}_{width}x{height}_{DateTime.Now:yyyyMMdd_HHmmss}.png");

        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = cam.targetTexture;
        RenderTexture prevActive = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }
        finally
        {
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
        return fullPath;
    }

    /// <summary>Builds a ready-to-paste itch.io page text with controls, credits and kit/AI disclosure.</summary>
    public static string BuildItchDescription(string gameTitle, string pitch, string teamLine)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {gameTitle}");
        sb.AppendLine();
        sb.AppendLine(string.IsNullOrWhiteSpace(pitch) ? "(Tek cümlelik oyun tanıtımı buraya yazılır.)" : pitch.Trim());
        sb.AppendLine();
        sb.AppendLine("## Kontroller / Controls");
        sb.AppendLine("- **WASD / Arrows:** Yürü / Move");
        sb.AppendLine("- **Shift:** Koş / Sprint · **Space:** Zıpla / Jump · **C / Ctrl:** Çömel / Crouch");
        sb.AppendLine("- **E:** Etkileşim, al, bırak / Interact, pick up, drop");
        sb.AppendLine("- **Left / Right Click:** Ateş (Fırlat) / Nişan · **R:** Şarjör · **V:** Yakın dövüş · **Q:** El bombası · **F:** Fener");
        sb.AppendLine("- **1–4 / Mouse Wheel:** Silah seç / Switch weapon · **Esc:** Duraklat / Pause");
        sb.AppendLine();
        sb.AppendLine("## Ekip / Team");
        sb.AppendLine(string.IsNullOrWhiteSpace(teamLine) ? "Hadebameyi 6 Kişilik Jam Ekibi" : teamLine.Trim());
        sb.AppendLine();
        sb.AppendLine("## Hazır Kod ve Araç Beyanı / Pre-Made Kit & AI Disclosure");
        sb.AppendLine("- Oyun mekaniği altyapısı, jam öncesinde hazırlanan açık kaynaklı `Assets/_JamKit` kiti üzerine kurulmuştur.");
        List<JamSlopAuditor.AiAssetRow> aiRows = JamSlopAuditor.LoadAiLog();
        if (aiRows.Count > 0)
        {
            sb.AppendLine($"- AI destekli {aiRows.Count} varlık ekip tarafından palet ve ses hattından geçirilerek düzenlenmiştir (ayrıntı: `Documents/Jam/AI_Varlik_Kaydi.md`).");
        }
        return sb.ToString();
    }
}

/// <summary>Audits and standardizes import settings & naming conventions under Assets/_Game (A18).</summary>
public static class JamImportAuditor
{
    public sealed class Item
    {
        public string Path;
        public string Kind;
        public string Issue;
        public UnityEngine.Object Asset;
    }

    public static List<Item> ScanGameAssets()
    {
        var list = new List<Item>();
        if (!AssetDatabase.IsValidFolder("Assets/_Game")) return list;

        // Audio
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string nameIssue = JamAudioProcessor.CheckAudioFileName(path);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            bool isMusic = path.IndexOf("/Music/", StringComparison.OrdinalIgnoreCase) >= 0;
            if (nameIssue != null)
                list.Add(new Item { Path = path, Kind = "Ses Adı", Issue = nameIssue, Asset = AssetDatabase.LoadAssetAtPath<AudioClip>(path) });
            if (importer != null && isMusic && importer.defaultSampleSettings.loadType != AudioClipLoadType.Streaming)
                list.Add(new Item { Path = path, Kind = "Ses Import", Issue = "Müzik dosyası Streaming değil (RAM tüketir).", Asset = AssetDatabase.LoadAssetAtPath<AudioClip>(path) });
            if (importer != null && !isMusic && !importer.forceToMono)
                list.Add(new Item { Path = path, Kind = "Ses Import", Issue = "SFX dosyası Mono değil (3B ses için Force To Mono önerilir).", Asset = AssetDatabase.LoadAssetAtPath<AudioClip>(path) });
        }

        // Textures
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string stem = Path.GetFileNameWithoutExtension(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            bool isUi = path.IndexOf("/UI/", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!JamStudioStyle.IsValidAsciiName(stem) || (!isUi && !stem.StartsWith("T_")) || (isUi && !stem.StartsWith("UI_") && !stem.StartsWith("T_")))
                list.Add(new Item { Path = path, Kind = "Doku Adı", Issue = "ASCII + T_ (veya UI_) önek kuralına uymuyor.", Asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path) });
            if (importer != null && importer.maxTextureSize > 2048)
                list.Add(new Item { Path = path, Kind = "Doku Import", Issue = $"Max Size çok büyük ({importer.maxTextureSize}). Jam için 1024 önerilir.", Asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path) });
        }

        // Models
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string stem = Path.GetFileNameWithoutExtension(path);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!JamStudioStyle.IsValidAsciiName(stem))
                list.Add(new Item { Path = path, Kind = "Model Adı", Issue = "Türkçe karakter veya boşluk içeriyor.", Asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) });
            if (importer != null && (importer.importCameras || importer.importLights))
                list.Add(new Item { Path = path, Kind = "Model Import", Issue = "Model içinden kamera/ışık içe aktarılıyor (sahne ışığını bozabilir).", Asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) });
        }

        return list;
    }

    /// <summary>Applies recommended non-destructive import settings to all Audio/Texture/Model assets in _Game.</summary>
    public static int ApplyRecommendedGameImports()
    {
        if (!AssetDatabase.IsValidFolder("Assets/_Game")) return 0;
        int fixedCount = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;
            bool isMusic = path.IndexOf("/Music/", StringComparison.OrdinalIgnoreCase) >= 0;
            bool changed = false;
            if (!isMusic && !importer.forceToMono) { importer.forceToMono = true; changed = true; }
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (isMusic && s.loadType != AudioClipLoadType.Streaming)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                importer.defaultSampleSettings = s;
                changed = true;
            }
            if (changed) { importer.SaveAndReimport(); fixedCount++; }
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.maxTextureSize > 1024)
            {
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
                fixedCount++;
            }
        }

        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            if (importer.importCameras || importer.importLights)
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.SaveAndReimport();
                fixedCount++;
            }
        }

        return fixedCount;
    }
}
