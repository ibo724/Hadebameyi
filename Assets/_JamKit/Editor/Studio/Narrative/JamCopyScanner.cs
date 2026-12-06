using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scans every player-facing text string in the active scene (objectives, prompts, doors, switches,
/// carryables, counters, world labels and TMP text) and provides thematic Turkish enemy bark packs.
/// </summary>
public static class JamCopyScanner
{
    public sealed class BarkPreset
    {
        public string Name;
        public string Spotted, Lost, Flank, Cover, Hurt, Search;
    }

    public static readonly BarkPreset[] BarkPresets =
    {
        new BarkPreset
        {
            Name = "Askeri Taktik (F.E.A.R.)",
            Spotted = "Temas! Hedef göründü!",
            Lost = "Görüş kayboldu!",
            Flank = "Yandan dolanıyorum, bastır!",
            Cover = "Siper alıyorum!",
            Hurt = "Vuruldum!",
            Search = "Bölgeyi tarayın!",
        },
        new BarkPreset
        {
            Name = "Korku / Tarikat",
            Spotted = "Burada... nefes alıyor!",
            Lost = "Saklanamazsın...",
            Flank = "Arkasından dolaş!",
            Cover = "Karanlığa çekil!",
            Hurt = "Ah! Kan!",
            Search = "Her köşeye bakın...",
        },
        new BarkPreset
        {
            Name = "Robot / Yapay Zekâ",
            Spotted = "HEDEF KİLİTLENDİ",
            Lost = "İZ KAYBEDİLDİ",
            Flank = "KUŞATMA ROTASI HESAPLANDI",
            Cover = "SAVUNMA POZİSYONU",
            Hurt = "GÖVDE HASARI",
            Search = "TARAMA MODU",
        },
        new BarkPreset
        {
            Name = "Absürt / Jam Komedi",
            Spotted = "Aaa buradaymış!",
            Lost = "Az önce buradaydı ya?!",
            Flank = "Sürpriz yapmaya gidiyorum!",
            Cover = "Bana sıkma, saklandım!",
            Hurt = "Ayy o acıttı!",
            Search = "Çık dışarı, saklambaç bitti!",
        },
    };

    public sealed class CopyEntry
    {
        public string SourceType;
        public string ObjectName;
        public string FieldLabel;
        public UnityEngine.Object Target;
        public Func<string> Getter;
        public Action<string> Setter;
    }

    public static void ApplyBarkPreset(EnemyData data, BarkPreset preset)
    {
        if (data == null || preset == null) return;
        Undo.RecordObject(data, "Haykırış ön ayarı uygula");
        data.barkSpotted = preset.Spotted;
        data.barkLost = preset.Lost;
        data.barkFlank = preset.Flank;
        data.barkCover = preset.Cover;
        data.barkHurt = preset.Hurt;
        data.barkSearch = preset.Search;
        EditorUtility.SetDirty(data);
    }

    public static List<CopyEntry> ScanActiveScene()
    {
        var list = new List<CopyEntry>();

        foreach (ObjectiveSequence seq in UnityEngine.Object.FindObjectsByType<ObjectiveSequence>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            ObjectiveSequence capturedSeq = seq;
            list.Add(new CopyEntry
            {
                SourceType = "Görev",
                ObjectName = seq.name,
                FieldLabel = "Kazanma Mesajı",
                Target = seq,
                Getter = () => capturedSeq.winReason,
                Setter = v => capturedSeq.winReason = v,
            });
            if (seq.steps == null) continue;
            for (int i = 0; i < seq.steps.Length; i++)
            {
                int idx = i;
                list.Add(new CopyEntry
                {
                    SourceType = "Görev",
                    ObjectName = seq.name,
                    FieldLabel = $"Adım {idx + 1}",
                    Target = seq,
                    Getter = () => capturedSeq.steps[idx].text,
                    Setter = v => capturedSeq.steps[idx].text = v,
                });
            }
        }

        foreach (Interactable it in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Interactable cap = it;
            list.Add(new CopyEntry { SourceType = "Etkileşim", ObjectName = it.name, FieldLabel = "İstem", Target = it, Getter = () => cap.prompt, Setter = v => cap.prompt = v });
            if (it.locked || !string.IsNullOrEmpty(it.lockedPrompt))
                list.Add(new CopyEntry { SourceType = "Etkileşim", ObjectName = it.name, FieldLabel = "Kilitli İstem", Target = it, Getter = () => cap.lockedPrompt, Setter = v => cap.lockedPrompt = v });
        }

        foreach (Door door in UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Door cap = door;
            if (door.startLocked || door.requiredItem != null || !string.IsNullOrEmpty(door.lockedMessage))
                list.Add(new CopyEntry { SourceType = "Kapı", ObjectName = door.name, FieldLabel = "Kilit Mesajı", Target = door, Getter = () => cap.lockedMessage, Setter = v => cap.lockedMessage = v });
        }

        foreach (Switch sw in UnityEngine.Object.FindObjectsByType<Switch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Switch cap = sw;
            list.Add(new CopyEntry { SourceType = "Şalter", ObjectName = sw.name, FieldLabel = "Açma İstemi", Target = sw, Getter = () => cap.onPrompt, Setter = v => cap.onPrompt = v });
            if (!sw.oneWay)
                list.Add(new CopyEntry { SourceType = "Şalter", ObjectName = sw.name, FieldLabel = "Kapatma İstemi", Target = sw, Getter = () => cap.offPrompt, Setter = v => cap.offPrompt = v });
        }

        foreach (Carryable c in UnityEngine.Object.FindObjectsByType<Carryable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Carryable cap = c;
            list.Add(new CopyEntry { SourceType = "Taşınabilir", ObjectName = c.name, FieldLabel = "Al İstemi", Target = c, Getter = () => cap.prompt, Setter = v => cap.prompt = v });
        }

        foreach (Counter ct in UnityEngine.Object.FindObjectsByType<Counter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Counter cap = ct;
            list.Add(new CopyEntry { SourceType = "Sayaç", ObjectName = ct.name, FieldLabel = "Bildirim (Toast)", Target = ct, Getter = () => cap.toast, Setter = v => cap.toast = v });
        }

        foreach (TextMesh tm in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            TextMesh cap = tm;
            list.Add(new CopyEntry { SourceType = "Dünya Yazısı", ObjectName = tm.name, FieldLabel = "Metin", Target = tm, Getter = () => cap.text, Setter = v => cap.text = v });
        }

        foreach (TMP_Text tmp in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (string.IsNullOrWhiteSpace(tmp.text)) continue;
            TMP_Text cap = tmp;
            list.Add(new CopyEntry { SourceType = "UI (TMP)", ObjectName = tmp.name, FieldLabel = "Metin", Target = tmp, Getter = () => cap.text, Setter = v => cap.text = v });
        }

        return list;
    }

    public static string BuildMarkdownExport(string sceneName, IEnumerable<CopyEntry> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Sahne Metin Listesi: {sceneName}");
        sb.AppendLine();
        sb.AppendLine("| Tür | Nesne | Alan | Metin |");
        sb.AppendLine("|---|---|---|---|");
        foreach (CopyEntry e in entries)
        {
            string val = (e.Getter?.Invoke() ?? "").Replace("|", "/").Replace("\n", " <br>").Replace("\r", "");
            sb.AppendLine($"| {e.SourceType} | {e.ObjectName} | {e.FieldLabel} | {val} |");
        }
        return sb.ToString();
    }

    public static string ExportActiveSceneCopy(IEnumerable<CopyEntry> entries)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (string.IsNullOrEmpty(sceneName)) sceneName = "Sahne";
        string folder = Path.Combine(JamStudioStyle.ProjectRoot, "Logs");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"Metinler_{JamStudioStyle.SanitizeAscii(sceneName, "Sahne")}.md");
        File.WriteAllText(path, BuildMarkdownExport(sceneName, entries), new UTF8Encoding(false));
        return path;
    }
}
