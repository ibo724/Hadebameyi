using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Live Playtest Bench & Quick Scene Switcher for QA, rookies and gameplay devs (Studio 12):
/// - Tab 1: Live Play Mode telemetry (GameLoop, Player, Health, Weapons, Flashlight, Music, AI states & AttackTokens) + 1-click test actions
/// - Tab 2: Quick Scene Switcher (_Game/Scenes, Sandbox, Vitrin) + 1-click Teleport/Focus to Spawns, Checkpoints & Encounters
/// </summary>
public sealed class JamPlaytestBenchWindow : EditorWindow
{
    private enum Tab { CanliTest, SahnelerNoktalar }
    private static readonly string[] TabNames = { "Canlı Oyun Testi (Play)", "Sahne Değiştirici & Noktalar" };

    private Tab tab;
    private Vector2 scroll;
    private readonly List<SceneEntry> scenes = new List<SceneEntry>();

    private sealed class SceneEntry
    {
        public string Group;
        public string Name;
        public string Path;
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Hızlı Oyun Testi Masası (QA)", priority = 22)]
    public static void Open()
    {
        var win = GetWindow<JamPlaytestBenchWindow>("Oyun Testi Masası");
        win.minSize = new Vector2(560f, 520f);
    }

    private void OnEnable()
    {
        RefreshScenes();
    }

    private void OnInspectorUpdate()
    {
        if (Application.isPlaying) Repaint();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Hızlı Oyun Testi ve Sahne Geçiş Masası",
            "Play modunda canlı oyuncu/yapay zekâ/müzik izleme, tek tık test aksiyonları, hızlı sahne geçişi ve kontrol noktasına ışınlanma.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.SahnelerNoktalar) RefreshScenes();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (tab == Tab.CanliTest) DrawLivePlaytestTab();
        else DrawScenesAndPointsTab();
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: LIVE PLAYTEST
    private void DrawLivePlaytestTab()
    {
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Oyun şu an Play modunda değil. Test telemetrisini ve tek tık hile/kontrol düğmelerini görmek için Play'e bas.", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("▶ Play'i Başlat", GUILayout.Height(30f)))
                EditorApplication.EnterPlaymode();
            if (GUILayout.Button("Buradan Oyna (Scene Kamerası)", GUILayout.Height(30f)))
                LevelQuickTools.PlayHere();
            EditorGUILayout.EndHorizontal();
            return;
        }

        // GameLoop & Time
        GameLoop loop = GameLoop.Current;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Oyun Döngüsü", JamStudioStyle.SubHeader, GUILayout.Width(130f));
        if (loop != null)
        {
            Color stateCol = loop.State == RunState.Running ? JamStudioStyle.OkColor
                : loop.State == RunState.Won ? JamStudioStyle.InfoColor
                : loop.State == RunState.Lost ? JamStudioStyle.ErrorColor : JamStudioStyle.WarnColor;
            JamStudioStyle.DrawBadge(loop.State.ToString(), stateCol, 90f);
            EditorGUILayout.LabelField($"Süre: {loop.RunTime:0.0}s   ·   TimeScale: {Time.timeScale:0.00}", EditorStyles.miniBoldLabel);
        }
        else
        {
            JamStudioStyle.DrawBadge("GameLoop YOK", JamStudioStyle.WarnColor);
        }
        EditorGUILayout.EndHorizontal();

        if (loop != null)
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Kazan (Win)")) loop.Win("Test: Kazanıldı");
            if (GUILayout.Button("Kaybet (Lose)")) loop.Lose("Test: Kaybedildi");
            if (GUILayout.Button("Duraklat/Devam")) loop.TogglePause();
            if (GUILayout.Button("Yeniden Başlat")) loop.Restart();
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Player, Health, Weapons & Flashlight
        PlayerMotor player = PlayerMotor.Current;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Oyuncu Durumu", JamStudioStyle.SubHeader);
        if (player == null)
        {
            EditorGUILayout.LabelField("Sahnede etkin PlayerMotor yok.", EditorStyles.miniLabel);
        }
        else
        {
            Vector3 p = player.transform.position;
            EditorGUILayout.LabelField($"Konum: ({p.x:0.1}; {p.y:0.1}; {p.z:0.1})   ·   Hız: {player.HorizontalSpeed:0.1} m/sn");
            EditorGUILayout.BeginHorizontal();
            JamStudioStyle.DrawBadge(player.Grounded ? "YERDE" : "HAVADA", player.Grounded ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor, 68f);
            if (player.IsSprinting) JamStudioStyle.DrawBadge("KOŞU", JamStudioStyle.InfoColor, 54f);
            if (player.IsCrouching) JamStudioStyle.DrawBadge("ÇÖMELİK", JamStudioStyle.InfoColor, 72f);
            EditorGUILayout.EndHorizontal();

            Health hp = player.GetComponent<Health>();
            if (hp != null)
            {
                JamStudioStyle.DrawProgressBar($"Can: {hp.Current:0} / {hp.maximum:0}{(hp.Invincible ? "  (ÖLÜMSÜZ)" : "")}", hp.Normalized,
                    hp.Normalized > 0.35f ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Canı Doldur")) hp.Restore();
                bool inv = GUILayout.Toggle(hp.Invincible, "Ölümsüzlük", "Button");
                if (inv != hp.Invincible) hp.Invincible = inv;
                EditorGUILayout.EndHorizontal();
            }

            PlayerWeapons weapons = PlayerWeapons.Current;
            if (weapons != null)
            {
                string gunLine = weapons.Active != null && weapons.Active.data != null
                    ? $"{weapons.Active.data.displayName}: {weapons.Active.magazine} / {weapons.Active.reserve}   ·   El bombası: {weapons.grenades}/{weapons.maxGrenades}"
                    : $"Silah yok   ·   El bombası: {weapons.grenades}/{weapons.maxGrenades}";
                EditorGUILayout.LabelField(gunLine, EditorStyles.miniBoldLabel);
                if (GUILayout.Button("Cephane + Bomba Doldur"))
                {
                    foreach (PlayerWeapons.Slot s in weapons.Slots)
                        if (s.data != null) weapons.AddAmmo(s.data, s.data.maxReserve);
                    weapons.AddGrenades(weapons.maxGrenades);
                }
            }

            Flashlight torch = Flashlight.Current;
            if (torch != null)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Fener: {(torch.owned ? (torch.On ? "AÇIK" : "Kapalı") : "Alınmamış")} · Pil %{torch.Charge * 100f:0}", EditorStyles.miniLabel);
                if (GUILayout.Button("Fener + Pil Ver", GUILayout.Width(110f))) { torch.Give(); torch.AddCharge(1f); }
                if (GUILayout.Button("Titret (1,5s)", GUILayout.Width(86f))) torch.Flicker(1.5f);
                EditorGUILayout.EndHorizontal();
            }
        }
        EditorGUILayout.EndVertical();

        // Music Director
        MusicDirector music = MusicDirector.Current;
        if (music != null)
        {
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Müzik: {(music.PlayingSet != null ? music.PlayingSet.name : "(Yok)")} · Düzey {music.Level}", EditorStyles.boldLabel);
            if (GUILayout.Button("Sakin (0)", GUILayout.Width(68f))) music.Hold(0, 6f);
            if (GUILayout.Button("Gerilim (1)", GUILayout.Width(76f))) music.Hold(1, 6f);
            if (GUILayout.Button("Çatışma (2)", GUILayout.Width(82f))) music.Hold(2, 6f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        // Objective Sequence
        ObjectiveSequence seq = FindFirstObjectByType<ObjectiveSequence>();
        if (seq != null)
        {
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            string curText = seq.Current != null ? seq.Current.text : "(Tamamlandı)";
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Görev ({seq.CurrentIndex + 1}/{seq.steps.Length}): {curText}", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(seq.Current == null))
            {
                if (GUILayout.Button("Adımı Tamamla", GUILayout.Width(115f))) seq.CompleteCurrent();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        // Enemies & AttackTokens
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        int aliveCount = EnemyBrain.All.Count(e => e != null && e.State != EnemyState.Dead);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Düşmanlar: {aliveCount} canlı / {EnemyBrain.All.Count} toplam   ·   AttackTokens: {AttackTokens.Active}/{AttackTokens.Max}", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(aliveCount == 0))
        {
            if (GUILayout.Button("Hepsini Öldür", GUILayout.Width(100f)))
            {
                foreach (EnemyBrain e in EnemyBrain.All.ToArray())
                    if (e != null && e.Health != null && e.Health.Alive) e.Health.Kill();
            }
        }
        EditorGUILayout.EndHorizontal();

        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == null) continue;
            EditorGUILayout.BeginHorizontal();
            Color col = e.State == EnemyState.Combat ? JamStudioStyle.ErrorColor
                : e.State == EnemyState.Dead ? Color.gray
                : e.State == EnemyState.Alert || e.State == EnemyState.Search ? JamStudioStyle.WarnColor : JamStudioStyle.OkColor;
            JamStudioStyle.DrawBadge(e.State.ToString(), col, 86f);
            float hpVal = e.Health != null ? e.Health.Current : 0f;
            string running = e.RunningAbility != null ? ": " + e.RunningAbility.Label : "";
            EditorGUILayout.LabelField($"{e.name}  ({hpVal:0} HP){(e.State == EnemyState.Combat ? $" · {EnemyTactics.Label(e.Role)} · {EnemyTactics.Label(e.Tactic)}{running}" : "")}", EditorStyles.miniLabel);
            if (GUILayout.Button("Seç", GUILayout.Width(42f))) Selection.activeGameObject = e.gameObject;
            EditorGUILayout.EndHorizontal();
            string abilities = AbilitySummary(e);
            if (abilities.Length > 0) EditorGUILayout.LabelField("        " + abilities, EditorStyles.miniLabel);
        }
        EditorGUILayout.EndVertical();
    }

    /// <summary>One line on an enemy's abilities (ready, running, or seconds to wait) and any boost on it (a commander nearby).</summary>
    private static string AbilitySummary(EnemyBrain e)
    {
        if (e.State == EnemyState.Dead) return "";
        var parts = new List<string>();
        if (e.Abilities != null)
            foreach (EnemyAbility a in e.Abilities)
            {
                if (a == null || a.Passive) continue;
                float wait = a.ReadyAt - Time.time;
                parts.Add(a.Running ? $"{a.Label}: çalışıyor" : wait > 0f ? $"{a.Label}: {wait:0.0} sn" : $"{a.Label}: hazır");
            }
        if (e.AimedAtSeconds > 0f) parts.Add($"nişan altında {e.AimedAtSeconds:0.0} sn");
        EnemyBrain.Boost b = e.CurrentBoost;
        if (!Mathf.Approximately(b.reaction, 1f) || !Mathf.Approximately(b.spread, 1f))
            parts.Add($"destek: tepki ×{b.reaction:0.00}, sapma ×{b.spread:0.00}");
        if (e.GrenadesLeft > 0) parts.Add($"bomba {e.GrenadesLeft}");
        return string.Join("  ·  ", parts);
    }

    // ------------------------------------------------------------------ TAB 2: SCENE SWITCHER & WAYPOINTS
    private void RefreshScenes()
    {
        scenes.Clear();
        AddFolderScenes("Oyun Sahneleri (_Game/Scenes)", "Assets/_Game/Scenes", false);
        AddFolderScenes("Sandbox Sahneleri", "Assets/_Game/Scenes/Sandbox", true);
        if (File.Exists(Path.Combine(JamStudioStyle.ProjectRoot, VitrinBuilder.ScenePath)))
            scenes.Add(new SceneEntry { Group = "Vitrin", Name = "Vitrin", Path = VitrinBuilder.ScenePath });
    }

    private void AddFolderScenes(string group, string folder, bool allowSandbox)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            bool isSandbox = path.Contains("/Sandbox/");
            if (allowSandbox != isSandbox) continue;
            scenes.Add(new SceneEntry { Group = group, Name = Path.GetFileNameWithoutExtension(path), Path = path });
        }
    }

    private void DrawScenesAndPointsTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Hızlı Sahne Değiştirici", JamStudioStyle.SubHeader);
        if (GUILayout.Button("Yenile", GUILayout.Width(64f))) RefreshScenes();
        EditorGUILayout.EndHorizontal();

        string activePath = SceneManager.GetActiveScene().path;
        foreach (SceneEntry s in scenes)
        {
            bool isCurrent = string.Equals(s.Path, activePath, StringComparison.OrdinalIgnoreCase);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            JamStudioStyle.DrawBadge(s.Group == "Vitrin" ? "VİTRİN" : s.Group.StartsWith("Sandbox") ? "SANDBOX" : "LEVEL",
                isCurrent ? JamStudioStyle.OkColor : JamStudioStyle.InfoColor, 72f);
            EditorGUILayout.LabelField(s.Name + (isCurrent ? "  (Açık)" : ""), isCurrent ? EditorStyles.boldLabel : EditorStyles.label);

            using (new EditorGUI.DisabledScope(Application.isPlaying || isCurrent))
            {
                if (GUILayout.Button("Aç", GUILayout.Width(48f)))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(s.Path);
                }
                if (GUILayout.Button("Aç & Play", GUILayout.Width(76f)))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    {
                        EditorSceneManager.OpenScene(s.Path);
                        EditorApplication.EnterPlaymode();
                    }
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        // Waypoints in active scene
        JamStudioStyle.DrawSection("Aktif Sahnedeki Doğma, Kontrol Noktası ve Çatışmalar");
        DrawWaypointGroup("Oyuncu Doğma", FindObjectsByType<PlayerSpawn>(FindObjectsSortMode.None));
        DrawWaypointGroup("Kontrol Noktası", FindObjectsByType<CheckpointVolume>(FindObjectsSortMode.None));
        DrawWaypointGroup("Çatışma Dalgası", FindObjectsByType<Encounter>(FindObjectsSortMode.None));
    }

    private static void DrawWaypointGroup(string badge, Component[] list)
    {
        foreach (Component c in list)
        {
            if (c == null) continue;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            JamStudioStyle.DrawBadge(badge, JamStudioStyle.InfoColor, 110f);
            Vector3 p = c.transform.position;
            EditorGUILayout.LabelField($"{c.name}  ({p.x:0.#}; {p.y:0.#}; {p.z:0.#})");
            if (Application.isPlaying && PlayerMotor.Current != null)
            {
                if (GUILayout.Button("Işınlan", GUILayout.Width(64f)))
                    PlayerMotor.Current.Teleport(p + Vector3.up * 0.1f, c.transform.eulerAngles.y);
            }
            else
            {
                if (GUILayout.Button("Odaklan", GUILayout.Width(64f)))
                {
                    Selection.activeGameObject = c.gameObject;
                    JamStudioStyle.FocusScenePosition(p + Vector3.up, 7f);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }
}
