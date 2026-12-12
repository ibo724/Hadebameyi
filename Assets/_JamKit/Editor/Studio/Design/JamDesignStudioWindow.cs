using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Gameplay Design, Combat Balancing & Puzzle Wiring workbench:
/// - Tab 1: Weapon Workshop & live Body/Headshot TTK Matrix vs every EnemyData
/// - Tab 2: Enemy Balance table, zero-code New Enemy Type Wizard & active scene Encounter threat analyzer
/// - Tab 3: PlayerData movement feel presets & jump/fall/library compatibility calculator
/// - Tab 4: Active scene GameSignal/UnityEvent Wiring Inspector & 1-click Pre-Wired Puzzle Snippet Spawner
/// </summary>
public sealed class JamDesignStudioWindow : EditorWindow
{
    private enum Tab { Silahlar, DusmanDalga, OyuncuHissi, SinyalSablon }
    private static readonly string[] TabNames = { "Silah & TTK", "Düşman & Dalgalar", "Oyuncu Hissi", "Sinyal & Şablonlar" };

    private Tab tab;
    private Vector2 scroll;

    // Tab 1: Weapons
    private readonly List<WeaponData> weapons = new List<WeaponData>();
    private readonly List<EnemyData> enemies = new List<EnemyData>();
    private string newWeaponName = "HafifTufek";
    private int newWeaponTemplate;
    private static readonly string[] WeaponTemplates = { "Hafif Tabanca", "Taarruz Tüfeği", "Pompalı", "Keskin Nişancı", "Roketatar", "Hızlı Makineli (SMG)" };
    private bool showHeadshotTtk;
    private float ttkDistance = 10f;
    // Prefab of each enemy type, so armour and shields count in the TTK line.
    private readonly Dictionary<EnemyData, EnemyBrain> enemyPrefabs = new Dictionary<EnemyData, EnemyBrain>();

    // Tab 2: Enemy wizard
    private string newEnemyName = "MuhafizAgir";
    private JamSnippetSpawner.EnemySilhouette newEnemySilhouette = JamSnippetSpawner.EnemySilhouette.Soldier;
    private float newEnemyHp = 140f;
    private float newEnemySpeed = 3.8f;
    private float newEnemyDamage = 10f;
    private string newEnemyBodyRole = "Karakter";
    private string newEnemyAccentRole = "Tehlike";

    // Tab 3: Player feel
    private PlayerData activePlayerData;

    // Tab 4: Wiring
    private JamWiringAnalyzer.Report wiringReport;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Oynanış ve Denge Stüdyosu", priority = 13)]
    public static void Open()
    {
        var win = GetWindow<JamDesignStudioWindow>("Oynanış & Denge");
        win.minSize = new Vector2(680f, 560f);
    }

    private void OnEnable()
    {
        RefreshDataAssets();
        RefreshWiring();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Oynanış, Denge ve Bağlantı Stüdyosu",
            "Silah DPS/TTK matrisi, kodsuz yeni düşman üretimi, oyuncu hareket matematiği, sinyal haritası ve tek tıkla hazır bulmacalar.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.Silahlar || tab == Tab.DusmanDalga || tab == Tab.OyuncuHissi) RefreshDataAssets();
            else if (tab == Tab.SinyalSablon) RefreshWiring();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.Silahlar: DrawWeaponsTab(); break;
            case Tab.DusmanDalga: DrawEnemiesTab(); break;
            case Tab.OyuncuHissi: DrawPlayerFeelTab(); break;
            case Tab.SinyalSablon: DrawWiringAndSnippetsTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    private void RefreshDataAssets()
    {
        weapons.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponData"))
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid));
            if (w != null) weapons.Add(w);
        }
        weapons.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

        enemies.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyData"))
        {
            var e = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
            if (e != null) enemies.Add(e);
        }
        enemies.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        enemyPrefabs.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_JamKit/Prefabs/Enemies", "Assets/_Game" }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null && go.TryGetComponent(out EnemyBrain brain) && brain.data != null && !enemyPrefabs.ContainsKey(brain.data))
                enemyPrefabs.Add(brain.data, brain);
        }

        if (activePlayerData == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:PlayerData");
            if (guids.Length > 0)
                activePlayerData = AssetDatabase.LoadAssetAtPath<PlayerData>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }

    // ------------------------------------------------------------------ TAB 1: WEAPONS & TTK
    private void DrawWeaponsTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Hızlı Yeni Silah Oluştur (Assets/_Game/Data/Weapons)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        newWeaponName = EditorGUILayout.TextField("Ad (WPN_)", newWeaponName);
        newWeaponTemplate = EditorGUILayout.Popup(newWeaponTemplate, WeaponTemplates, GUILayout.Width(175f));
        if (GUILayout.Button("Oluştur", GUILayout.Width(80f))) CreateWeaponFromTemplate();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Silah Karşılaştırma ve TTK Matrisi ({weapons.Count} silah)", JamStudioStyle.SubHeader);
        showHeadshotTtk = GUILayout.Toggle(showHeadshotTtk, "Kafa TTK Göster", "Button", GUILayout.Width(120f));
        ttkDistance = EditorGUILayout.Slider(ttkDistance, 1f, 80f, GUILayout.Width(150f));
        GUILayout.Label("m", GUILayout.Width(14f));
        if (GUILayout.Button("Atölye", GUILayout.Width(60f))) WeaponWorkshopWindow.Open();
        if (GUILayout.Button("Yenile", GUILayout.Width(60f))) RefreshDataAssets();
        EditorGUILayout.EndHorizontal();

        foreach (WeaponData w in weapons)
        {
            if (w == null) continue;
            JamCombatMath.WeaponMetrics m = JamCombatMath.EvaluateWeapon(w);
            // Shot damage with falloff and pellet share at the chosen distance, pump/bolt and shell-by-shell reload included.
            float shot = JamCombatMath.ShotDamage(w, ttkDistance, JamCombatMath.HitZone.Body);
            float cycle = JamCombatMath.ShotCycle(w);
            m.BurstDps = shot / cycle;
            m.SustainedDps = w.melee || w.infiniteAmmo ? m.BurstDps : shot * w.magazine / (w.magazine * cycle + JamCombatMath.ReloadTime(w));
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{w.displayName}  ({w.name})", EditorStyles.boldLabel, GUILayout.Width(210f));
            JamStudioStyle.DrawBadge($"Anlık {m.BurstDps:0} DPS", JamStudioStyle.InfoColor, 102f);
            JamStudioStyle.DrawBadge($"Sürekli {m.SustainedDps:0} DPS", JamStudioStyle.OkColor, 114f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Seç", GUILayout.Width(44f))) Selection.activeObject = w;
            EditorGUILayout.EndHorizontal();

            // Inline quick tuning
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            float dmg = EditorGUILayout.FloatField("Hasar", w.damage, GUILayout.Width(130f));
            float rof = EditorGUILayout.FloatField("Atış/sn", w.shotsPerSecond, GUILayout.Width(130f));
            int mag = EditorGUILayout.IntField("Şarjör", w.magazine, GUILayout.Width(120f));
            float rel = EditorGUILayout.FloatField("Doldur (s)", w.reloadSeconds, GUILayout.Width(135f));
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(w, "Silah denge ayarı");
                w.damage = Mathf.Max(0f, dmg);
                w.shotsPerSecond = Mathf.Max(0.5f, rof);
                w.magazine = Mathf.Max(1, mag);
                w.reloadSeconds = Mathf.Max(0.1f, rel);
                EditorUtility.SetDirty(w);
            }

            // TTK line per enemy
            if (enemies.Count > 0)
            {
                var zone = showHeadshotTtk ? JamCombatMath.HitZone.Head : JamCombatMath.HitZone.Body;
                string tag = (showHeadshotTtk ? "Kafa" : "Gövde") + $" TTK ({ttkDistance:0} m): ";
                string line = tag + string.Join("   |   ", enemies.Select(e =>
                {
                    JamCombatMath.TargetProfile target = enemyPrefabs.TryGetValue(e, out EnemyBrain prefab)
                        ? JamCombatMath.Target(prefab, zone)
                        : new JamCombatMath.TargetProfile { Health = e.maxHealth, PassThrough = 1f };
                    return $"{e.displayName} ({e.maxHealth:0} HP): {JamCombatMath.KillLabel(w, target, ttkDistance, zone)}";
                }));
                EditorGUILayout.LabelField(line, JamStudioStyle.MiniWrap);
            }
            EditorGUILayout.EndVertical();
        }
    }

    private void CreateWeaponFromTemplate()
    {
        string safe = JamStudioStyle.SanitizeAscii(newWeaponName, "YeniSilah");
        if (!safe.StartsWith("WPN_")) safe = "WPN_" + safe;
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Data/Weapons");
        string path = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Data/Weapons/{safe}.asset");
        var w = CreateInstance<WeaponData>();
        w.displayName = string.IsNullOrWhiteSpace(newWeaponName) ? safe : newWeaponName.Trim();
        w.fireSound = JamKitAudioSetup.Cue("Silah_Ates");
        w.emptySound = JamKitAudioSetup.Cue("Silah_Bos");
        w.reloadSound = JamKitAudioSetup.Cue("Silah_Doldur");
        w.readySound = JamKitAudioSetup.Cue("Silah_Hazir");
        w.equipSound = JamKitAudioSetup.Cue("Silah_Hazir");

        switch (newWeaponTemplate)
        {
            case 0: // Pistol
                w.mode = FireMode.Semi; w.shotsPerSecond = 6f; w.damage = 25f; w.magazine = 12; w.startReserve = 48; w.maxReserve = 96; w.reloadSeconds = 1.2f; w.hipSpread = 1.2f; w.aimSpread = 0.2f; w.modelSize = new Vector2(0.24f, 0.1f);
                break;
            case 1: // Rifle
                w.mode = FireMode.Auto; w.shotsPerSecond = 9f; w.damage = 18f; w.magazine = 30; w.startReserve = 90; w.maxReserve = 180; w.reloadSeconds = 1.9f; w.hipSpread = 2.6f; w.aimSpread = 0.45f; w.modelSize = new Vector2(0.45f, 0.25f);
                break;
            case 2: // Shotgun
                w.mode = FireMode.Semi; w.shotsPerSecond = 1.3f; w.damage = 11f; w.pellets = 8; w.magazine = 6; w.startReserve = 24; w.maxReserve = 48; w.reloadSeconds = 2.4f; w.hipSpread = 6f; w.aimSpread = 4f; w.recoilUp = 3.5f; w.modelSize = new Vector2(0.5f, 0.3f);
                break;
            case 3: // Sniper
                w.mode = FireMode.Semi; w.shotsPerSecond = 0.85f; w.damage = 95f; w.magazine = 5; w.startReserve = 15; w.maxReserve = 30; w.reloadSeconds = 2.3f; w.hipSpread = 4f; w.aimSpread = 0.05f; w.aimFov = -34f; w.recoilUp = 4.2f; w.modelSize = new Vector2(0.62f, 0.42f);
                break;
            case 4: // Rocket
                w.mode = FireMode.Semi; w.shotsPerSecond = 0.85f; w.damage = 110f; w.magazine = 1; w.startReserve = 5; w.maxReserve = 10; w.reloadSeconds = 1.8f; w.projectile = true; w.projectileSpeed = 26f; w.explosionRadius = 4.5f; w.fireSound = JamKitAudioSetup.Cue("Roket_Ates") ?? w.fireSound; w.explosionSound = JamKitAudioSetup.Cue("Patlama"); w.modelSize = new Vector2(0.7f, 0.4f);
                break;
            default: // SMG
                w.mode = FireMode.Auto; w.shotsPerSecond = 14f; w.damage = 12f; w.magazine = 35; w.startReserve = 140; w.maxReserve = 240; w.reloadSeconds = 1.5f; w.hipSpread = 3.2f; w.aimSpread = 0.9f; w.modelSize = new Vector2(0.32f, 0.14f);
                break;
        }
        AssetDatabase.CreateAsset(w, path);
        AssetDatabase.SaveAssets();
        Selection.activeObject = w;
        EditorGUIUtility.PingObject(w);
        RefreshDataAssets();
    }

    // ------------------------------------------------------------------ TAB 2: ENEMIES & ENCOUNTERS
    private void DrawEnemiesTab()
    {
        // Zero-code New Enemy Type Wizard
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Kodsuz Yeni Düşman Türü Sihirbazı (Veri + Prefab)", EditorStyles.boldLabel);
        newEnemyName = EditorGUILayout.TextField("Düşman Adı", newEnemyName);
        newEnemySilhouette = (JamSnippetSpawner.EnemySilhouette)EditorGUILayout.EnumPopup("Silüet / Davranış", newEnemySilhouette);
        EditorGUILayout.BeginHorizontal();
        newEnemyHp = EditorGUILayout.FloatField("Can (HP)", newEnemyHp);
        newEnemySpeed = EditorGUILayout.FloatField("Koşu Hızı", newEnemySpeed);
        newEnemyDamage = EditorGUILayout.FloatField("Hasar", newEnemyDamage);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        newEnemyBodyRole = EditorGUILayout.TextField("Gövde Palet Rolü", newEnemyBodyRole);
        newEnemyAccentRole = EditorGUILayout.TextField("Vurgu Palet Rolü", newEnemyAccentRole);
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("ENM_ Verisi + Enemy_ Prefab'ı Üret (_Game/Prefabs/Enemies)", GUILayout.Height(26f)))
        {
            GameObject prefab = JamSnippetSpawner.CreateEnemyType(newEnemyName, newEnemySilhouette, newEnemyHp, newEnemySpeed, newEnemyDamage, newEnemyBodyRole, newEnemyAccentRole);
            if (prefab != null) Debug.Log("Oynanış Stüdyosu: yeni düşman türü üretildi → " + AssetDatabase.GetAssetPath(prefab));
            RefreshDataAssets();
        }
        EditorGUILayout.EndVertical();

        JamStudioStyle.DrawSection($"Tüm Düşman Türleri ({enemies.Count})");
        foreach (EnemyData e in enemies)
        {
            if (e == null) continue;
            JamCombatMath.EnemyMetrics m = JamCombatMath.EvaluateEnemy(e);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField($"{e.displayName}  ({e.name})  ·  {e.attack}", EditorStyles.boldLabel);
            string flags = (e.useCover ? "Siper " : "") + (e.canFlank ? "Kuşatma " : "") + (e.stationary ? "Sabit " : $"Hız {e.runSpeed:0.#} ");
            EditorGUILayout.LabelField($"Can {e.maxHealth:0} · Etkin DPS {m.EffectiveDps:0.#} · 100 HP dayanma {m.PlayerSurvivalSeconds:0.0}s · {flags}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            Color threatCol = m.ThreatScore >= 120f ? JamStudioStyle.ErrorColor : m.ThreatScore >= 70f ? JamStudioStyle.WarnColor : JamStudioStyle.OkColor;
            JamStudioStyle.DrawBadge($"Tehdit {m.ThreatScore:0}", threatCol, 86f);
            if (GUILayout.Button("Seç", GUILayout.Width(44f))) Selection.activeObject = e;
            EditorGUILayout.EndHorizontal();
        }

        // Active scene Encounters
        JamStudioStyle.DrawSection("Aktif Sahnedeki Çatışma Dalgaları (Encounter)");
        Encounter[] encounters = FindObjectsByType<Encounter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (encounters.Length == 0)
        {
            EditorGUILayout.HelpBox("Aktif sahnede Encounter yok. 'Sinyal & Şablonlar' sekmesinden tek tıkla Dalgalı Çatışma Arenası kurabilirsin.", MessageType.Info);
            return;
        }
        foreach (Encounter enc in encounters)
        {
            JamCombatMath.EncounterMetrics em = JamCombatMath.EvaluateEncounter(enc);
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(enc.name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{em.WaveCount} dalga · {em.TotalEnemies} düşman · Toplam Can Havuzu: {em.TotalHp:0} HP · Başlatma: {enc.start}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
            JamStudioStyle.DrawBadge($"Tehdit {em.TotalThreat:0}", em.TotalThreat > 600f ? JamStudioStyle.ErrorColor : JamStudioStyle.InfoColor, 92f);
            if (GUILayout.Button("Seç", GUILayout.Width(44f))) Selection.activeGameObject = enc.gameObject;
            EditorGUILayout.EndHorizontal();
        }
    }

    // ------------------------------------------------------------------ TAB 3: PLAYER FEEL
    private void DrawPlayerFeelTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        activePlayerData = (PlayerData)EditorGUILayout.ObjectField("Oyuncu Ayar Dosyası (PlayerData)", activePlayerData, typeof(PlayerData), false);
        if (activePlayerData == null)
        {
            EditorGUILayout.HelpBox("Projede PlayerData bulunamadı.", MessageType.Warning);
            EditorGUILayout.EndVertical();
            return;
        }

        JamCombatMath.PlayerMetrics pm = JamCombatMath.EvaluatePlayer(activePlayerData);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Hesaplanan Oyun Mekaniği Ölçüleri", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Zıplama havada kalış: {pm.JumpAirTimeSeconds:0.00} sn   |   Çıkış hızı: {pm.JumpVelocity:0.1} m/sn");
        EditorGUILayout.LabelField($"Yürüyerek atlayabileceği boşluk: {pm.WalkJumpGapMeters:0.2} m   |   Koşarak boşluk: {pm.SprintJumpGapMeters:0.2} m");
        EditorGUILayout.LabelField($"Hasarsız güvenli düşme yüksekliği (<12 m/sn): {pm.SafeFallHeightMeters:0.2} m");
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge(pm.ClearsLibraryBlock1m ? "✓ 1m Bloğa Çıkar" : "✗ 1m Bloğa Çıkamaz",
            pm.ClearsLibraryBlock1m ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);
        JamStudioStyle.DrawBadge(pm.FitsLibraryTunnel110cm ? "✓ 1,1m Tünele Sığar" : "✗ 1,1m Tünele Sığmaz",
            pm.FitsLibraryTunnel110cm ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Presets
        JamStudioStyle.DrawSection("Tek Tıkla Hareket Hissi Ön Ayarları");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Taktiksel F.E.A.R. (Varsayılan)", GUILayout.Height(28f)))
            ApplyPlayerPreset(3.5f, 6.0f, 1.8f, 1.1f, -22f, 45f, 75f);
        if (GUILayout.Button("Hızlı Arena FPS (Quake/Doom)", GUILayout.Height(28f)))
            ApplyPlayerPreset(5.8f, 8.8f, 2.8f, 1.45f, -26f, 65f, 85f);
        if (GUILayout.Button("Ağır Gerilim / Korku", GUILayout.Height(28f)))
            ApplyPlayerPreset(2.6f, 4.6f, 1.4f, 1.05f, -20f, 32f, 70f);
        EditorGUILayout.EndHorizontal();

        // Direct sliders
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUI.BeginChangeCheck();
        float walk = EditorGUILayout.Slider("Yürüme Hızı (m/sn)", activePlayerData.walkSpeed, 1.5f, 10f);
        float sprint = EditorGUILayout.Slider("Koşma Hızı (m/sn)", activePlayerData.sprintSpeed, 2.5f, 14f);
        float crouch = EditorGUILayout.Slider("Çömelik Hız (m/sn)", activePlayerData.crouchSpeed, 0.8f, 5f);
        float jump = EditorGUILayout.Slider("Zıplama Yüksekliği (m)", activePlayerData.jumpHeight, 0.5f, 2.5f);
        float grav = EditorGUILayout.Slider("Yerçekimi (m/sn²)", activePlayerData.gravity, -40f, -8f);
        float fov = EditorGUILayout.Slider("Görüş Açısı (FOV)", activePlayerData.fieldOfView, 55f, 100f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(activePlayerData, "Oyuncu hissi ayarı");
            activePlayerData.walkSpeed = walk;
            activePlayerData.sprintSpeed = sprint;
            activePlayerData.crouchSpeed = crouch;
            activePlayerData.jumpHeight = jump;
            activePlayerData.gravity = grav;
            activePlayerData.fieldOfView = fov;
            EditorUtility.SetDirty(activePlayerData);
        }
        if (GUILayout.Button("Inspector'da Tüm Alanları Aç")) Selection.activeObject = activePlayerData;
        EditorGUILayout.EndVertical();
    }

    private void ApplyPlayerPreset(float walk, float sprint, float crouch, float jump, float grav, float accel, float fov)
    {
        Undo.RecordObject(activePlayerData, "Oyuncu ön ayarı");
        activePlayerData.walkSpeed = walk;
        activePlayerData.sprintSpeed = sprint;
        activePlayerData.crouchSpeed = crouch;
        activePlayerData.jumpHeight = jump;
        activePlayerData.gravity = grav;
        activePlayerData.groundAcceleration = accel;
        activePlayerData.fieldOfView = fov;
        EditorUtility.SetDirty(activePlayerData);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ TAB 4: WIRING & SNIPPETS
    private void RefreshWiring()
    {
        wiringReport = JamWiringAnalyzer.AnalyzeActiveScene();
    }

    private void DrawWiringAndSnippetsTab()
    {
        JamStudioStyle.DrawSection("Tek Tıkla Hazır Bulmaca & Mekanik Şablonları (Kodsuz, Ön Bağlantılı)");
        EditorGUILayout.LabelField("Her şablon Scene görünümünün baktığı noktada, etkin palet renkleriyle ve UnityEvent bağlantıları hazır kurulur.", JamStudioStyle.MiniWrap);

        EditorGUILayout.BeginHorizontal();
        DrawSnippetCard("Kilitli Kapı + Anahtar", "Kapı + Toplanabilir + ITM_Anahtar", () => JamSnippetSpawner.SpawnLockedDoorAndKey());
        DrawSnippetCard("Şalter → Kapı", "Şalter kaldırılınca kilitli kapı açılır", () => JamSnippetSpawner.SpawnSwitchToDoor());
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawSnippetCard("2 Pil Yuvası Bulmacası", "2× Pil + 2× Yuva → Sayaç(2) → Kapı", () => JamSnippetSpawner.SpawnBatterySocketPuzzle());
        DrawSnippetCard("Basınç Plakası + Kasa", "Taşınabilir ağır kasayı plakaya koy → Kapı", () => JamSnippetSpawner.SpawnPressurePlatePuzzle());
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawSnippetCard("Dalgalı Çatışma Arenası", "Tetik + 2 Dalga + 3 Doğma Noktası + Sinyal", () => JamSnippetSpawner.SpawnEncounterArena());
        DrawSnippetCard("Koridor Karartma (G1)", "Karanlık Bölge + 4 Lamba → Blackout()", () => JamSnippetSpawner.SpawnCorridorBlackout());
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("+ Görev Zinciri İskeleti Kur (Alana Ulaş → Terminal Kullan → Kazan)", GUILayout.Height(26f)))
            JamSnippetSpawner.SpawnObjectiveSkeleton();

        // Live wiring graph
        JamStudioStyle.DrawSection("Aktif Sahne Sinyal ve Olay Bağlantı Haritası");
        EditorGUILayout.BeginHorizontal();
        int sigCount = wiringReport != null ? wiringReport.Signals.Count : 0;
        int probCount = wiringReport != null ? wiringReport.Problems.Count : 0;
        EditorGUILayout.LabelField($"Sinyaller: {sigCount} · UnityEvent bağlantıları: {wiringReport?.PersistentEventCount ?? 0} · Sorunlar: {probCount}", EditorStyles.miniBoldLabel);
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(100f))) RefreshWiring();
        EditorGUILayout.EndHorizontal();

        if (wiringReport == null) return;

        if (wiringReport.Problems.Count == 0)
        {
            EditorGUILayout.HelpBox("Kırık UnityEvent, sahipsiz sinyal veya eksik kilit bağlantısı bulunmadı.", MessageType.Info);
        }
        else
        {
            foreach (JamWiringAnalyzer.WiringProblem p in wiringReport.Problems)
            {
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                Color c = p.Severity == MessageType.Error ? JamStudioStyle.ErrorColor : p.Severity == MessageType.Warning ? JamStudioStyle.WarnColor : JamStudioStyle.InfoColor;
                JamStudioStyle.DrawBadge(p.Category, c, 118f);
                EditorGUILayout.LabelField(p.Message, JamStudioStyle.Wrap);
                if (p.Target != null && GUILayout.Button("Seç", GUILayout.Width(44f)))
                {
                    Selection.activeObject = p.Target;
                    EditorGUIUtility.PingObject(p.Target);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        if (wiringReport.Signals.Count > 0)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField("Sinyal Akışı (Tetikleyen → Sinyal → Dinleyen)", EditorStyles.miniBoldLabel);
            foreach (JamWiringAnalyzer.SignalFlow flow in wiringReport.Signals)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(flow.Signal.name, EditorStyles.boldLabel);
                if (GUILayout.Button("Seç", GUILayout.Width(44f))) Selection.activeObject = flow.Signal;
                EditorGUILayout.EndHorizontal();
                string raisers = flow.Raisers.Count > 0 ? string.Join(", ", flow.Raisers.Select(r => r.name)) : "(YOK!)";
                string listeners = flow.Listeners.Count > 0 ? string.Join(", ", flow.Listeners.Select(l => l.name)) : "(YOK)";
                EditorGUILayout.LabelField($"Tetikleyen: {raisers}   →   Dinleyen: {listeners}", JamStudioStyle.MiniWrap);
                EditorGUILayout.EndVertical();
            }
        }
    }

    private static void DrawSnippetCard(string title, string desc, Action onClick)
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.LabelField(desc, JamStudioStyle.MiniWrap);
        if (GUILayout.Button("Sahneye Kur", GUILayout.Height(22f))) onClick?.Invoke();
        EditorGUILayout.EndVertical();
    }
}
