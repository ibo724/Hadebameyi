using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Comprehensive active-scene validator (A4): checks spawn, loop, cameras/listeners, UI/InputSystem,
/// missing scripts, Default-Material, EditorOnly gameplay objects, NavMesh/Cover, Build Settings,
/// signal/event wiring and optional LevelDesign rules. Exports Markdown reports and offers safe auto-fixes.
/// </summary>
public static class JamSceneValidator
{
    public enum Severity { Error, Warning, Info }

    public sealed class Finding
    {
        public Severity Level;
        public string Category;
        public string Message;
        public UnityEngine.Object Target;
        public string FixLabel;
        public Action FixAction;
    }

    public sealed class Report
    {
        public string SceneName;
        public string ScenePath;
        public readonly List<Finding> Findings = new List<Finding>();

        public int ErrorCount => Findings.Count(f => f.Level == Severity.Error);
        public int WarningCount => Findings.Count(f => f.Level == Severity.Warning);
        public int InfoCount => Findings.Count(f => f.Level == Severity.Info);

        public string ToMarkdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Sahne Doğrulama Raporu: {SceneName}");
            sb.AppendLine();
            sb.AppendLine($"- **Dosya:** `{ScenePath}`");
            sb.AppendLine($"- **Tarih:** {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"- **Özet:** {ErrorCount} hata, {WarningCount} uyarı, {InfoCount} bilgi");
            sb.AppendLine();
            if (Findings.Count == 0)
            {
                sb.AppendLine("Sorun bulunmadı.");
            }
            else
            {
                sb.AppendLine("| Seviye | Kategori | Açıklama |");
                sb.AppendLine("|---|---|---|");
                foreach (Finding f in Findings)
                {
                    string lvl = f.Level == Severity.Error ? "HATA" : f.Level == Severity.Warning ? "UYARI" : "BİLGİ";
                    sb.AppendLine($"| {lvl} | {f.Category} | {f.Message.Replace("|", "/")} |");
                }
            }
            return sb.ToString();
        }
    }

    public static Report ValidateActiveScene(bool includeLdRules = true, bool includeCombatLdRules = true)
    {
        Scene scene = SceneManager.GetActiveScene();
        var report = new Report
        {
            SceneName = string.IsNullOrEmpty(scene.name) ? "(Kaydedilmemiş Sahne)" : scene.name,
            ScenePath = scene.path ?? "",
        };

        void Add(Severity level, string category, string message, UnityEngine.Object target = null, string fixLabel = null, Action fix = null)
        {
            report.Findings.Add(new Finding
            {
                Level = level,
                Category = category,
                Message = message,
                Target = target,
                FixLabel = fixLabel,
                FixAction = fix,
            });
        }

        // 1. GameLoop
        GameLoop[] loops = UnityEngine.Object.FindObjectsByType<GameLoop>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (loops.Length == 0)
        {
            Add(Severity.Error, "Akış", "Sahnede Oyun Döngüsü (GameLoop) yok; duraklatma, kazanma/kaybetme ve giriş kilidi çalışmaz.",
                null, "GameLoop Ekle", () =>
                {
                    var go = new GameObject("Akis");
                    go.AddComponent<GameLoop>();
                    Undo.RegisterCreatedObjectUndo(go, "GameLoop ekle");
                    Selection.activeGameObject = go;
                });
        }
        else if (loops.Length > 1)
        {
            Add(Severity.Warning, "Akış", $"Sahnede {loops.Length} adet GameLoop var; yalnız bir tane olmalı.", loops[1].gameObject);
        }

        // 2. PlayerSpawn & ScaleRef
        PlayerSpawn[] spawns = UnityEngine.Object.FindObjectsByType<PlayerSpawn>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        GameObject scaleRef = GameObject.Find("ScaleRef");
        if (spawns.Length == 0 && scaleRef == null)
        {
            Add(Severity.Error, "Oyuncu", "Sahnede Oyuncu Doğma Noktası (PlayerSpawn) yok; Play'de oyuncu doğmaz.",
                null, "OyuncuGirisi Ekle", () =>
                {
                    var go = new GameObject("OyuncuGirisi");
                    var sp = go.AddComponent<PlayerSpawn>();
                    sp.playerPrefab = JamKitPlayerAssets.Prefab;
                    Undo.RegisterCreatedObjectUndo(go, "PlayerSpawn ekle");
                    Selection.activeGameObject = go;
                });
        }
        else if (spawns.Length > 1)
        {
            Add(Severity.Warning, "Oyuncu", $"Sahnede {spawns.Length} adet PlayerSpawn var; hangisinin aktif olacağı belirsiz olabilir.", spawns[1].gameObject);
        }
        foreach (PlayerSpawn sp in spawns)
        {
            if (sp.playerPrefab == null)
            {
                PlayerSpawn captured = sp;
                Add(Severity.Warning, "Oyuncu", $"'{sp.name}' PlayerSpawn prefab'ı boş (varsayılan fabrika kullanılır).", sp.gameObject,
                    "Player_FPS Ata", () =>
                    {
                        Undo.RecordObject(captured, "Player prefab ata");
                        captured.playerPrefab = JamKitPlayerAssets.Prefab;
                        EditorUtility.SetDirty(captured);
                    });
            }
        }

        // 3. AudioListener & Camera
        AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (listeners.Length > 1)
            Add(Severity.Error, "Ses", $"Sahnede {listeners.Length} etkin AudioListener var (konsolda sürekli uyarı çıkarır).", listeners[1].gameObject);

        // 4. EventSystem & InputSystemUIInputModule
        EventSystem[] eventSystems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (eventSystems.Length == 0)
        {
            Add(Severity.Warning, "Arayüz", "Sahnede EventSystem yok; menüler fare/klavye tıklamalarını alamaz.",
                null, "EventSystem Ekle", () =>
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(JamKitInputSetup.EventSystemPath);
                    GameObject go;
                    if (prefab != null) go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    else
                    {
                        go = new GameObject("EventSystem");
                        go.AddComponent<EventSystem>();
                        go.AddComponent<InputSystemUIInputModule>();
                    }
                    Undo.RegisterCreatedObjectUndo(go, "EventSystem ekle");
                    Selection.activeGameObject = go;
                });
        }
        else
        {
            foreach (EventSystem es in eventSystems)
            {
                if (es.GetComponent<InputSystemUIInputModule>() == null)
                    Add(Severity.Error, "Arayüz", $"'{es.name}' InputSystemUIInputModule içermiyor; UI tıklamaları çalışmaz.", es.gameObject);
            }
        }

        // 5. HUD & Menus
        if (UnityEngine.Object.FindFirstObjectByType<HudController>(FindObjectsInactive.Include) == null)
            Add(Severity.Info, "Arayüz", "Sahnede UI_HUD (HudController) yok. Gerçek level sahnesiyse eklemeyi unutma.");
        if (UnityEngine.Object.FindFirstObjectByType<MenuController>(FindObjectsInactive.Include) == null)
            Add(Severity.Info, "Arayüz", "Sahnede UI_Menus (MenuController) yok (duraklatma ve bitiş ekranı görünmez).");

        // 6. Missing scripts & EditorOnly gameplay components & Default-Material
        int missingScriptObjects = 0;
        GameObject firstMissing = null;
        int defaultMatCount = 0;
        GameObject firstDefaultMat = null;

        foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.scene != scene) continue;

            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missing > 0)
            {
                missingScriptObjects++;
                if (firstMissing == null) firstMissing = go;
            }

            if (go.CompareTag("EditorOnly") && HasGameplayComponent(go))
            {
                Add(Severity.Error, "EditorOnly Tuzağı",
                    $"'{go.name}' üzerinde oynanış bileşeni var ama etiketi 'EditorOnly'! Build'de bu nesne tamamen silinir!",
                    go, "Etiketi Temizle", () =>
                    {
                        Undo.RecordObject(go, "EditorOnly etiketini kaldır");
                        go.tag = "Untagged";
                    });
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && !(r is ParticleSystemRenderer) && go.GetComponent<TextMesh>() == null && go.GetComponent<WorldText>() == null)
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m.name.StartsWith("Default-Material"))
                    {
                        defaultMatCount++;
                        if (firstDefaultMat == null) firstDefaultMat = go;
                        break;
                    }
                }
            }
        }

        if (missingScriptObjects > 0)
            Add(Severity.Error, "Kayıp Script", $"Sahnede {missingScriptObjects} nesnede kayıp (Missing) script bileşeni var!", firstMissing);
        if (defaultMatCount > 0)
            Add(Severity.Warning, "Görünüm", $"Sahnede {defaultMatCount} nesne Default-Material kullanıyor (Sanat Stüdyosu → Palet Teması Uygula).", firstDefaultMat);

        // 7. NavMesh & Cover Points for enemies
        EnemyBrain[] enemies = UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Encounter[] encounters = UnityEngine.Object.FindObjectsByType<Encounter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool hasEnemies = enemies.Length > 0 || encounters.Length > 0;
        if (hasEnemies)
        {
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0)
            {
                Add(Severity.Error, "NavMesh", "Sahnede düşman/çatışma var ama NavMesh bake edilmemiş! Düşmanlar yürüyemez.",
                    null, "NavMesh Bake Et", () => LevelQuickTools.BakeNavMesh());
            }

            bool needsCover = enemies.Any(e => e.data != null && e.data.useCover);
            if (needsCover && UnityEngine.Object.FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None).Length == 0)
            {
                Add(Severity.Warning, "Siper", "Siper kullanan düşmanlar var ama sahnede hiç LDCoverPoint yok.",
                    null, "Siper Noktası Üret", () => LevelQuickTools.GenerateCoverPoints());
            }
        }

        // 8. Build Settings check for real _Game/Scenes levels
        if (!string.IsNullOrEmpty(scene.path) && scene.path.StartsWith("Assets/_Game/Scenes/") && !scene.path.Contains("/Sandbox/"))
        {
            bool inBuild = EditorBuildSettings.scenes.Any(s => s.path == scene.path && s.enabled);
            if (!inBuild)
            {
                string capturedPath = scene.path;
                Add(Severity.Warning, "Build", $"'{scene.name}' gerçek oyun sahnesi ama Build Settings'te etkin değil.",
                    null, "Build Settings'e Ekle", () => JamKitBuildScenes.Add(capturedPath));
            }
        }

        // 9. Wiring summary (broken UnityEvents / orphan signals / broken Objectives)
        JamWiringAnalyzer.Report wiring = JamWiringAnalyzer.AnalyzeActiveScene();
        foreach (JamWiringAnalyzer.WiringProblem wp in wiring.Problems)
        {
            Severity sev = wp.Severity == MessageType.Error ? Severity.Error : wp.Severity == MessageType.Warning ? Severity.Warning : Severity.Info;
            Add(sev, "Bağlantı · " + wp.Category, wp.Message, wp.Target);
        }

        // 10. Optional LevelDesign rules integration
        if (includeLdRules)
        {
            LDScanResult ldScan = LDSceneScanner.Scan();
            foreach (LDFinding f in ldScan.Findings)
            {
                if (!includeCombatLdRules && IsCombatLdFinding(f)) continue;
                Severity sev = f.Severity == LDSeverity.Hata ? Severity.Error : f.Severity == LDSeverity.Uyari ? Severity.Warning : Severity.Info;
                Add(sev, $"LD #{f.Rule}", f.Message, f.Target);
            }
        }

        return report;
    }

    public static bool HasGameplayComponent(GameObject go) =>
        go.GetComponent<TriggerVolume>() != null
        || go.GetComponent<Door>() != null
        || go.GetComponent<Pickup>() != null
        || go.GetComponent<EnemyBrain>() != null
        || go.GetComponent<Encounter>() != null
        || go.GetComponent<Interactable>() != null
        || go.GetComponent<Switch>() != null
        || go.GetComponent<Socket>() != null
        || go.GetComponent<Carryable>() != null
        || go.GetComponent<PressurePlate>() != null
        || go.GetComponent<ObjectiveSequence>() != null;

    private static bool IsCombatLdFinding(LDFinding f)
    {
        if (string.IsNullOrEmpty(f.Message)) return false;
        string m = f.Message.ToLowerInvariant();
        return m.Contains("siper") || m.Contains("düşman") || m.Contains("dusman") || m.Contains("kuşat") || m.Contains("çatışma");
    }

    public static string ExportReport(Report report)
    {
        string folder = Path.Combine(JamStudioStyle.ProjectRoot, "Logs");
        Directory.CreateDirectory(folder);
        string safe = JamStudioStyle.SanitizeAscii(report.SceneName, "Sahne");
        string path = Path.Combine(folder, $"Sahne_Raporu_{safe}.md");
        File.WriteAllText(path, report.ToMarkdown(), new UTF8Encoding(false));
        return path;
    }
}
