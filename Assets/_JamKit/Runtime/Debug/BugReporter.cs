using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// F8 in-game bug report: takes a screenshot, asks for one line ("Ne oldu?") and appends a row to
/// Documents/Jam/Hata_Listesi.md (in builds: a Hata_Listesi.md next to the save data) with the
/// scene, position, version and the last console errors.
/// </summary>
public sealed class BugReporter : MonoBehaviour
{
    private static BugReporter instance;
    private readonly Queue<string> recentErrors = new Queue<string>();
    private bool open;
    private string description = "";
    private Texture2D pendingImage;
    private EventSystem pausedEventSystem;
    private Vector3 pendingPosition;
    private string pendingScene;
    private GUIStyle style;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("[BugReporter]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BugReporter>();
    }

    private void OnEnable() => Application.logMessageReceived += OnLog;
    private void OnDisable() => Application.logMessageReceived -= OnLog;

    private void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        recentErrors.Enqueue(message.Split('\n')[0]);
        while (recentErrors.Count > 3) recentErrors.Dequeue();
    }

    public static string ReportFolder => Application.isEditor
        ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Documents", "Jam")
        : Application.persistentDataPath;

    private void Update()
    {
        if (open || capturing || Keyboard.current == null || !Keyboard.current.f8Key.wasPressedThisFrame) return;
        StartCoroutine(CaptureThenOpen());
    }

    private bool capturing;

    /// <summary>Grabs the frame before the dialog is drawn, so the screenshot shows the game, not the form.</summary>
    private IEnumerator CaptureThenOpen()
    {
        capturing = true;
        yield return new WaitForEndOfFrame();
        pendingImage = ScreenCapture.CaptureScreenshotAsTexture();
        capturing = false;
        pendingScene = SceneManager.GetActiveScene().name;
        pendingPosition = PlayerMotor.Current != null ? PlayerMotor.Current.transform.position : Vector3.zero;
        description = "";
        open = true;
        GameLoop.PauseHandledElsewhere = true;
        GameInput.PushLock(this);
        GameInput.SetCursorLocked(false);
        // Menus behind the form must not react to Enter/Esc while the player types.
        pausedEventSystem = EventSystem.current;
        if (pausedEventSystem != null) pausedEventSystem.enabled = false;
    }

    private void OnGUI()
    {
        if (!open) return;
        if (style == null) style = new GUIStyle(GUI.skin.textField) { fontSize = 18 };
        var area = new Rect(Screen.width * 0.5f - 320, Screen.height * 0.5f - 70, 640, 140);
        GUI.Box(area, "HATA BİLDİR (F8) — ne oldu? Enter: kaydet, Esc: vazgeç");
        GUI.SetNextControlName("bug");
        description = GUI.TextField(new Rect(area.x + 16, area.y + 40, area.width - 32, 36), description, 300, style);
        GUI.FocusControl("bug");
        Event e = Event.current;
        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
        {
            Save();
            e.Use();
        }
        else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
        {
            Close();
            e.Use();
        }
        if (GUI.Button(new Rect(area.x + area.width - 136, area.y + 92, 120, 32), "Kaydet")) Save();
    }

    private void Save()
    {
        string screenshot = null;
        if (pendingImage != null)
        {
            string folder = Path.Combine(ReportFolder, "Hatalar");
            Directory.CreateDirectory(folder);
            string file = $"hata_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            File.WriteAllBytes(Path.Combine(folder, file), pendingImage.EncodeToPNG());
            screenshot = "Hatalar/" + file;
        }
        if (string.IsNullOrWhiteSpace(description)) description = "(açıklama yazılmadı)";
        string path = Path.Combine(ReportFolder, "Hata_Listesi.md");
        string row = BuildRow(NextNumber(path), DateTime.Now, Environment.UserName,
            $"{pendingScene} ({Num(pendingPosition.x)}; {Num(pendingPosition.y)}; {Num(pendingPosition.z)})",
            description, string.Join(" / ", recentErrors), screenshot, Application.version);
        if (!File.Exists(path)) File.WriteAllText(path, Header, new UTF8Encoding(false));
        string existing = File.ReadAllText(path);
        File.AppendAllText(path, (existing.EndsWith("\n") ? "" : "\n") + row + "\n", new UTF8Encoding(false));
        HudController.Toast("Hata kaydedildi: Hata_Listesi.md", 2.5f);
        Close();
    }

    private void Close()
    {
        open = false;
        if (pendingImage != null) Destroy(pendingImage);
        pendingImage = null;
        if (pausedEventSystem != null) pausedEventSystem.enabled = true;
        pausedEventSystem = null;
        GameLoop.PauseHandledElsewhere = false;
        GameInput.PopLock(this);
        if (GameLoop.Current != null && GameLoop.Current.IsRunning) GameInput.SetCursorLocked(true);
    }

    public const string Header = "# Hata listesi\n\n| # | Tarih | Bulan | Sahne / yer | Ne oldu | Nasıl tekrar edilir | Önem (Yüksek / Orta / Düşük) | Sorumlu | Durum |\n|---|---|---|---|---|---|---|---|---|\n";

    /// <summary>One markdown table row matching Documents/Jam/Hata_Listesi.md's columns.</summary>
    public static string BuildRow(int number, DateTime when, string reporter, string place, string what, string errors,
        string screenshot, string version)
    {
        string details = Clean(what);
        if (!string.IsNullOrEmpty(errors)) details += $" <br>Konsol: `{Clean(errors)}`";
        if (!string.IsNullOrEmpty(screenshot)) details += $" <br>[ekran görüntüsü]({screenshot})";
        details += $" <br>Sürüm {Clean(version)}";
        return $"| {number} | {when:yyyy-MM-dd HH:mm} | {Clean(reporter)} | {Clean(place)} | {details} | | Orta | | Açık |";
    }

    /// <summary>Next row number: one more than the largest number in the first column.</summary>
    public static int NextNumber(string path)
    {
        if (!File.Exists(path)) return 1;
        int max = 0;
        foreach (string line in File.ReadAllLines(path))
        {
            string[] cells = line.Split('|');
            if (cells.Length > 2 && int.TryParse(cells[1].Trim(), out int n) && n > max) max = n;
        }
        return max + 1;
    }

    private static string Num(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

    private static string Clean(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("|", "/").Replace("\n", " ").Replace("\r", "").Trim();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
