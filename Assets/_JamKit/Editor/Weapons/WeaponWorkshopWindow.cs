using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Silah ve Vuruş Atölyesi: tune weapons, enemy types and the hit-feel profile from one window, live in
/// Play. The weapon tab shows damage at any distance per body zone, the time to kill every enemy type
/// (armour and shields counted), the falloff curve and the recoil pattern of a full magazine, keeps
/// presets, goes back to the kit's defaults, hands the weapon to the player and walks to the range.
/// </summary>
public sealed class WeaponWorkshopWindow : EditorWindow
{
    private enum Tab { Weapons, Enemies, HitFeel, Difficulty }
    private static readonly string[] TabNames = { "Silahlar", "Düşman türleri", "Vuruş hissi", "Zorluk" };
    private static readonly string[] ZoneNames = { "Gövde", "Kafa", "Kol / bacak" };
    public const string PresetFolder = "Assets/_JamKit/Weapons/OnAyarlar";
    /// <summary>The firing line of the Vitrin's long range (VitrinRooms_Combat).</summary>
    public const string RangeMarker = "Poligon_AtisHatti";

    private Tab tab;
    private Vector2 listScroll, bodyScroll;
    private readonly List<WeaponData> weapons = new List<WeaponData>();
    private readonly List<EnemyBrain> enemies = new List<EnemyBrain>();
    private WeaponData weapon;
    private EnemyBrain enemy;
    private Editor weaponEditor, enemyEditor, feelEditor, difficultyEditor, tacticsEditor;
    private bool showTactics;
    private float distance = 10f;
    private bool aimed = true, recoilAimed, showAll = true;
    private string presetName = "Benim";
    private int presetIndex;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Silah ve Vuruş Atölyesi", priority = 12)]
    [MenuItem("Tools/Hadebameyi/Savaş/Silah ve Vuruş Atölyesi", priority = 30)]
    public static void Open()
    {
        var window = GetWindow<WeaponWorkshopWindow>("Silah Atölyesi");
        window.minSize = new Vector2(720f, 520f);
    }

    private void OnEnable() => Refresh();
    private void OnFocus() => Refresh();

    private void OnDisable()
    {
        DestroyImmediate(weaponEditor);
        DestroyImmediate(enemyEditor);
        DestroyImmediate(feelEditor);
        DestroyImmediate(difficultyEditor);
        DestroyImmediate(tacticsEditor);
    }

    // Live numbers while playing.
    private void OnInspectorUpdate()
    {
        if (Application.isPlaying) Repaint();
    }

    private void Refresh()
    {
        weapons.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponData"))
        {
            var w = AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid));
            if (w != null) weapons.Add(w);
        }
        // Kit weapons in their usual order first, then the team's own.
        weapons.Sort((a, b) => Order(a).CompareTo(Order(b)) != 0 ? Order(a).CompareTo(Order(b)) : string.CompareOrdinal(a.name, b.name));
        enemies.Clear();
        foreach ((string prefab, string title, string tip) in JamKitEnemyAssets.Types)
        {
            EnemyBrain e = JamKitEnemyAssets.Prefab(prefab);
            if (e != null) enemies.Add(e);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game" }))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go != null && go.TryGetComponent(out EnemyBrain e) && !enemies.Contains(e)) enemies.Add(e);
        }
        if (weapon == null && weapons.Count > 0) weapon = weapons[0];
        if (enemy == null && enemies.Count > 0) enemy = enemies[0];
    }

    private static int Order(WeaponData w)
    {
        int i = System.Array.IndexOf(JamKitWeaponAssets.All, w.name);
        return i >= 0 ? i : 100;
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner("Silah ve Vuruş Atölyesi",
            "Silahları, düşman türlerini ve vuruş hissini tek yerden ayarla. Play'de değiştirdiğin her şey anında etkiler ve Play bitince de kalır (veri dosyaları).");
        tab = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        EditorGUILayout.Space(4f);
        switch (tab)
        {
            case Tab.Weapons: DrawWeapons(); break;
            case Tab.Enemies: DrawEnemies(); break;
            case Tab.HitFeel: DrawHitFeel(); break;
            case Tab.Difficulty: DrawDifficulty(); break;
        }
    }

    // ---- Weapons ----

    private void DrawWeapons()
    {
        EditorGUILayout.BeginHorizontal();
        listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.Width(170f));
        foreach (WeaponData w in weapons)
        {
            Color before = GUI.backgroundColor;
            if (w == weapon) GUI.backgroundColor = JamStudioStyle.ActiveAccent;
            if (GUILayout.Button(w.displayName + (JamKitWeaponAssets.IsKitWeapon(w) ? "" : "  (ekip)"), GUILayout.Height(24f))) weapon = w;
            GUI.backgroundColor = before;
        }
        EditorGUILayout.EndScrollView();

        bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
        if (weapon != null) DrawWeapon(weapon);
        else EditorGUILayout.HelpBox("Silah yok: Tools → Hadebameyi → Kurulum → Başlangıç silahlarını kur.", MessageType.Info);
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawWeapon(WeaponData w)
    {
        EditorGUILayout.LabelField($"{w.displayName}   ({w.name})", JamStudioStyle.Header);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Dosyayı seç", GUILayout.Width(90f))) { Selection.activeObject = w; EditorGUIUtility.PingObject(w); }
        bool playing = Application.isPlaying && PlayerWeapons.Current != null;
        using (new EditorGUI.DisabledScope(!playing))
        {
            if (GUILayout.Button(new GUIContent("Eline ver", "Play'de oyuncuya bu silahı verir (doluysa elindekiyle değiştirir)."), GUILayout.Width(80f)))
                PlayerWeapons.Current.Swap(w);
            if (GUILayout.Button(new GUIContent("Poligona git", "Vitrin'in uzun atış poligonuna gider: 10, 25 ve 50 m'de mankenler."), GUILayout.Width(95f)))
                GoToRange();
        }
        using (new EditorGUI.DisabledScope(!JamKitWeaponAssets.IsKitWeapon(w)))
        {
            if (GUILayout.Button(new GUIContent("Varsayılana dön", "Kitin ayarladığı sayılara döner. Model ve sesler kalır."), GUILayout.Width(110f))
                && EditorUtility.DisplayDialog("Varsayılana dön", $"{w.displayName}: bütün sayılar kitin varsayılanına dönsün mü?", "Döndür", "Vazgeç"))
                JamKitWeaponAssets.ResetTuning(w);
        }
        EditorGUILayout.EndHorizontal();
        if (!Application.isPlaying) EditorGUILayout.LabelField("Eline ver ve poligon Play'de çalışır (Vitrin sahnesinde).", EditorStyles.miniLabel);

        DrawPresets(w);
        DrawDistance();

        // Summary
        float cycle = JamCombatMath.ShotCycle(w), reload = JamCombatMath.ReloadTime(w);
        float body = JamCombatMath.ShotDamage(w, distance, JamCombatMath.HitZone.Body, aimed);
        float sustained = w.melee || w.infiniteAmmo ? body / cycle : body * w.magazine / (w.magazine * cycle + reload);
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge($"Atış arası {cycle:0.00} sn", JamStudioStyle.InfoColor, 120f);
        if (!w.melee) JamStudioStyle.DrawBadge($"Boş şarjörden doldurma {reload:0.0} sn", JamStudioStyle.InfoColor, 190f);
        JamStudioStyle.DrawBadge($"Sürekli {sustained:0} hasar/sn", JamStudioStyle.OkColor, 140f);
        if (w.pellets > 1) JamStudioStyle.DrawBadge($"Saçmanın %{JamCombatMath.PelletHitShare(w, distance, aimed) * 100f:0}'ı hedefte", JamStudioStyle.WarnColor, 170f);
        EditorGUILayout.EndHorizontal();

        // Damage per zone
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField($"Bir atışın hasarı ({distance:0} m, {(aimed ? "nişanda" : "belden")})", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        for (int z = 0; z < 3; z++)
            EditorGUILayout.LabelField($"{ZoneNames[z]}: {JamCombatMath.ShotDamage(w, distance, (JamCombatMath.HitZone)z, aimed):0}", GUILayout.Width(150f));
        EditorGUILayout.EndHorizontal();

        // Time to kill every enemy type
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Öldürme süresi (sn · atış), önden", EditorStyles.boldLabel);
        DrawKillHeader("Düşman");
        foreach (EnemyBrain e in enemies) DrawKillRow(w, e, $"{(e.data != null ? e.data.displayName : e.name)} ({(e.data != null ? e.data.maxHealth : 0f):0})");

        // Graphs
        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.BeginVertical(GUILayout.Width(300f));
        EditorGUILayout.LabelField("Mesafeyle hasar", EditorStyles.boldLabel);
        DrawFalloff(GUILayoutUtility.GetRect(290f, 130f, GUILayout.Width(290f)), w);
        EditorGUILayout.EndVertical();
        if (!w.melee)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Tepme deseni (bir şarjör)", EditorStyles.boldLabel, GUILayout.Width(160f));
            recoilAimed = GUILayout.Toggle(recoilAimed, "nişanda", EditorStyles.miniButton, GUILayout.Width(55f));
            EditorGUILayout.EndHorizontal();
            DrawRecoil(GUILayoutUtility.GetRect(210f, 160f, GUILayout.Width(210f)), w);
            EditorGUILayout.EndVertical();
        }
        EditorGUILayout.EndHorizontal();

        // Every number
        EditorGUILayout.Space(6f);
        showAll = EditorGUILayout.Foldout(showAll, "Bütün ayarlar", true);
        if (showAll)
        {
            Editor.CreateCachedEditor(w, null, ref weaponEditor);
            weaponEditor.OnInspectorGUI();
        }
    }

    private void DrawDistance()
    {
        EditorGUILayout.BeginHorizontal();
        distance = EditorGUILayout.Slider("Mesafe (m)", distance, 1f, 80f);
        foreach (float d in new[] { 10f, 25f, 50f })
            if (GUILayout.Button(d + " m", EditorStyles.miniButton, GUILayout.Width(42f))) distance = d;
        aimed = GUILayout.Toggle(aimed, "nişanda", EditorStyles.miniButton, GUILayout.Width(60f));
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawKillHeader(string first)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(first, EditorStyles.miniBoldLabel, GUILayout.Width(130f));
        foreach (string z in ZoneNames) EditorGUILayout.LabelField(z, EditorStyles.miniBoldLabel, GUILayout.Width(110f));
        EditorGUILayout.EndHorizontal();
    }

    private void DrawKillRow(WeaponData w, EnemyBrain e, string label)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(130f));
        for (int z = 0; z < 3; z++)
        {
            var zone = (JamCombatMath.HitZone)z;
            JamCombatMath.TargetProfile target = JamCombatMath.Target(e, zone);
            string text = JamCombatMath.KillLabel(w, target, distance, zone, aimed);
            if (target.Armour > 0f && !w.projectile) text += " (zırh)";
            EditorGUILayout.LabelField(text, GUILayout.Width(110f));
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawFalloff(Rect r, WeaponData w)
    {
        EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.2f));
        if (Event.current.type != EventType.Repaint) return;
        float maxRange = Mathf.Clamp(w.melee ? w.meleeRange : w.range, 5f, 120f);
        var points = new Vector3[41];
        for (int i = 0; i <= 40; i++)
        {
            float d = maxRange * i / 40f;
            float v = w.melee ? 1f : w.FalloffAt(d);
            points[i] = new Vector3(r.x + r.width * i / 40f, r.yMax - 4f - (r.height - 8f) * v);
        }
        Handles.color = new Color(0.4f, 0.75f, 1f);
        Handles.DrawAAPolyLine(2.5f, points);
        float x = r.x + r.width * Mathf.Clamp01(distance / maxRange);
        Handles.color = new Color(1f, 0.8f, 0.3f, 0.9f);
        Handles.DrawLine(new Vector3(x, r.y), new Vector3(x, r.yMax));
        GUI.Label(new Rect(r.x + 4f, r.y + 2f, r.width, 16f), "%100", EditorStyles.miniLabel);
        GUI.Label(new Rect(r.xMax - 60f, r.yMax - 16f, 60f, 16f), $"{maxRange:0} m", EditorStyles.miniLabel);
        if (!w.melee) GUI.Label(new Rect(r.x + 4f, r.yMax - 16f, 200f, 16f), $"düşüş {w.falloffStart:0}–{w.falloffEnd:0} m, en az %{w.falloffMinimum * 100f:0}", EditorStyles.miniLabel);
    }

    /// <summary>Where the aim goes over a full magazine held down, without pulling back (noise off).</summary>
    private void DrawRecoil(Rect r, WeaponData w)
    {
        EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.2f));
        int shots = Mathf.Clamp(w.magazine, 1, 60);
        var path = new Vector2[shots + 1];
        Vector2 at = Vector2.zero;
        float maxUp = 0.5f, maxSide = 0.5f;
        for (int i = 0; i < shots; i++)
        {
            Vector2 kick = PlayerWeapons.RecoilKick(w, i, recoilAimed ? 1f : 0f, false, 0f);
            at += new Vector2(kick.y, kick.x);
            path[i + 1] = at;
            maxUp = Mathf.Max(maxUp, at.y);
            maxSide = Mathf.Max(maxSide, Mathf.Abs(at.x));
        }
        float scale = Mathf.Min((r.height - 24f) / maxUp, (r.width * 0.5f - 10f) / maxSide);
        if (Event.current.type == EventType.Repaint)
        {
            var points = new Vector3[path.Length];
            for (int i = 0; i < path.Length; i++)
                points[i] = new Vector3(r.center.x + path[i].x * scale, r.yMax - 8f - path[i].y * scale);
            Handles.color = new Color(1f, 0.55f, 0.3f);
            Handles.DrawAAPolyLine(2f, points);
            foreach (Vector3 p in points) EditorGUI.DrawRect(new Rect(p.x - 1.5f, p.y - 1.5f, 3f, 3f), Color.white);
        }
        GUI.Label(new Rect(r.x + 4f, r.y + 2f, r.width, 16f), $"{at.y:0.0}° yukarı, {at.x:+0.0;-0.0}° yana ({shots} atış)", EditorStyles.miniLabel);
    }

    private void DrawPresets(WeaponData w)
    {
        string[] files = Directory.Exists(PresetFolder) ? Directory.GetFiles(PresetFolder, w.name + "__*.json") : new string[0];
        var names = new string[files.Length];
        for (int i = 0; i < files.Length; i++) names[i] = Path.GetFileNameWithoutExtension(files[i]).Substring(w.name.Length + 2);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Ön ayar", GUILayout.Width(55f));
        presetName = EditorGUILayout.TextField(presetName, GUILayout.Width(110f));
        if (GUILayout.Button(new GUIContent("Kaydet", "Bu silahın bütün sayılarını bir ön ayar dosyasına yazar."), GUILayout.Width(60f))) SavePreset(w, presetName);
        if (names.Length > 0)
        {
            presetIndex = Mathf.Clamp(presetIndex, 0, names.Length - 1);
            presetIndex = EditorGUILayout.Popup(presetIndex, names, GUILayout.Width(120f));
            if (GUILayout.Button("Yükle", GUILayout.Width(50f))) LoadPreset(w, files[presetIndex]);
        }
        EditorGUILayout.EndHorizontal();
    }

    private static void SavePreset(WeaponData w, string name)
    {
        JamKitEditorUtil.EnsureFolder(PresetFolder);
        string safe = JamStudioStyle.SanitizeAscii(name, "OnAyar");
        string path = $"{PresetFolder}/{w.name}__{safe}.json";
        File.WriteAllText(path, EditorJsonUtility.ToJson(w, true));
        AssetDatabase.ImportAsset(path);
        Debug.Log($"Silah ön ayarı kaydedildi: {path}");
    }

    private static void LoadPreset(WeaponData w, string path)
    {
        Undo.RecordObject(w, "Silah ön ayarı");
        string keepName = w.name;
        EditorJsonUtility.FromJsonOverwrite(File.ReadAllText(path), w);
        w.name = keepName;
        EditorUtility.SetDirty(w);
    }

    private static void GoToRange()
    {
        GameObject line = GameObject.Find(RangeMarker);
        PlayerMotor player = PlayerMotor.Current;
        if (line == null || player == null)
        {
            EditorUtility.DisplayDialog("Poligon", "Uzun atış poligonu bu sahnede yok. Vitrin sahnesini aç (Tools → Hadebameyi → Vitrin) ve Play'e bas.", "Tamam");
            return;
        }
        player.Teleport(line.transform.position, line.transform.eulerAngles.y);
    }

    // ---- Enemies ----

    private void DrawEnemies()
    {
        DrawTactics();
        EditorGUILayout.BeginHorizontal();
        listScroll = EditorGUILayout.BeginScrollView(listScroll, GUILayout.Width(170f));
        foreach (EnemyBrain e in enemies)
        {
            Color before = GUI.backgroundColor;
            if (e == enemy) GUI.backgroundColor = JamStudioStyle.ActiveAccent;
            if (GUILayout.Button(e.data != null ? e.data.displayName : e.name, GUILayout.Height(24f))) enemy = e;
            GUI.backgroundColor = before;
        }
        EditorGUILayout.EndScrollView();

        bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
        if (enemy != null) DrawEnemy(enemy);
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawEnemy(EnemyBrain e)
    {
        EnemyData d = e.data;
        EditorGUILayout.LabelField(d != null ? $"{d.displayName}   ({d.name})" : e.name, JamStudioStyle.Header);
        foreach ((string prefab, string title, string tip) in JamKitEnemyAssets.Types)
            if (prefab == e.name) EditorGUILayout.LabelField(tip, JamStudioStyle.Wrap);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Prefab'ı seç", GUILayout.Width(90f))) { Selection.activeObject = e.gameObject; EditorGUIUtility.PingObject(e.gameObject); }
        using (new EditorGUI.DisabledScope(!Application.isPlaying || PlayerMotor.Current == null))
        {
            if (GUILayout.Button(new GUIContent("Önüme doğur", "Play'de 8 m önüne doğar ve saldırır."), GUILayout.Width(95f))) Spawn(e, false);
            if (GUILayout.Button(new GUIContent("Saldırmadan doğur", "Durur, vurulunca tepki verir: zırhı, kalkanı dene."), GUILayout.Width(125f))) Spawn(e, true);
        }
        EditorGUILayout.EndHorizontal();

        if (d != null)
        {
            JamCombatMath.EnemyMetrics m = JamCombatMath.EvaluateEnemy(d);
            EditorGUILayout.BeginHorizontal();
            JamStudioStyle.DrawBadge($"Seri hasarı {m.BurstDamage:0}", JamStudioStyle.WarnColor, 110f);
            JamStudioStyle.DrawBadge($"{m.EffectiveDps:0.0} hasar/sn", JamStudioStyle.WarnColor, 100f);
            JamStudioStyle.DrawBadge($"Oyuncu tek başına {m.PlayerSurvivalSeconds:0.0} sn dayanır", JamStudioStyle.InfoColor, 220f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Düşman aynı anda en çok 2 kişi ateş eder kuralına uyar (keskin nişancı ve dibindeki hücumcu hariç); gerçek tehdit bundan düşüktür.", EditorStyles.miniLabel);
        }

        EditorGUILayout.Space(4f);
        DrawDistance();
        EditorGUILayout.LabelField("Her silahla öldürme süresi (sn · atış), önden", EditorStyles.boldLabel);
        DrawKillHeader("Silah");
        foreach (WeaponData w in weapons) DrawKillRow(w, e, w.displayName);

        if (d != null)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.HelpBox("Taktik puanları üstteki 'Taktik ağırlıkları'nda (bütün düşmanlar), bu türe özel davranış aşağıda 'Taktik' bölümünde. Zırh ve kalkan prefab'daki Vuruş Bölgesi'nin \"Zırh ve kalkan\" bölümünde.", MessageType.None);
            showAll = EditorGUILayout.Foldout(showAll, "Bütün ayarlar", true);
            if (showAll)
            {
                Editor.CreateCachedEditor(d, null, ref enemyEditor);
                enemyEditor.OnInspectorGUI();
            }
        }
    }

    /// <summary>The tactic weights every enemy shares: how much they love cover, how hard they push.</summary>
    private void DrawTactics()
    {
        TacticsProfile profile = JamKitEnemyAssets.EnsureTactics();
        EditorGUILayout.BeginHorizontal();
        showTactics = EditorGUILayout.Foldout(showTactics, "Taktik ağırlıkları (bütün düşmanlar): siper sevgisi, saldırganlık, baskı", true);
        if (GUILayout.Button("Varsayılana dön", GUILayout.Width(110f))
            && EditorUtility.DisplayDialog("Taktik ağırlıkları", "Bütün taktik puanları kitin varsayılanına dönsün mü?", "Döndür", "Vazgeç"))
        {
            Undo.RecordObject(profile, "Taktik ağırlıkları");
            profile.weights = new TacticWeights();
            EditorUtility.SetDirty(profile);
        }
        EditorGUILayout.EndHorizontal();
        if (!showTactics) return;
        EditorGUILayout.HelpBox("Her düşman yarım saniyede bir bütün taktikleri puanlar, en yükseği seçer. Siper puanlarını artır: düşmanlar daha çok saklanır. " +
            "İlerleme ve kuşatmayı artır: daha saldırgan olurlar. Play'de değiştir, hemen etkiler.", MessageType.None);
        var so = new SerializedObject(profile);
        SerializedProperty weights = so.FindProperty("weights");
        weights.isExpanded = true;
        EditorGUILayout.PropertyField(weights, new GUIContent("Puanlar"), true);
        so.ApplyModifiedProperties();
        EditorGUILayout.Space(6f);
    }

    private static void Spawn(EnemyBrain prefab, bool dormant)
    {
        PlayerMotor player = PlayerMotor.Current;
        Vector3 forward = Vector3.ProjectOnPlane(player.ViewCamera.transform.forward, Vector3.up).normalized;
        Vector3 at = player.transform.position + forward * 8f;
        if (NavMesh.SamplePosition(at, out NavMeshHit hit, 4f, NavMesh.AllAreas)) at = hit.position;
        EnemyBrain e = Instantiate(prefab, at, Quaternion.LookRotation(-forward));
        e.dormant = dormant;
        if (!dormant) e.Engage(player.transform.position);
    }

    // ---- Difficulty ----

    private void DrawDifficulty()
    {
        DifficultyProfile profile = JamKitEnemyAssets.EnsureDifficulty();
        bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
        EditorGUILayout.LabelField("Oyuncu zorluğu Ayarlar menüsünden seçer (Kolay · Normal · Zor). Her düzeyin sayıları burada; " +
            "düşman dosyalarındaki değerlerle çarpılır.", JamStudioStyle.Wrap);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Şu an seçili", GUILayout.Width(90f));
        string[] names = System.Array.ConvertAll(profile.levels, l => l.name);
        int chosen = EditorGUILayout.Popup(Mathf.Clamp(GameSettings.Difficulty, 0, names.Length - 1), names, GUILayout.Width(140f));
        if (chosen != GameSettings.Difficulty) GameSettings.SetDifficulty(chosen);
        if (GUILayout.Button("Dosyayı seç", GUILayout.Width(90f))) { Selection.activeObject = profile; EditorGUIUtility.PingObject(profile); }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField("Can ve tepki yeni doğan düşmanlarda, hasar ve isabet hemen değişir.", EditorStyles.miniLabel);
        EditorGUILayout.Space(4f);
        var so = new SerializedObject(profile);
        SerializedProperty levels = so.FindProperty("levels");
        for (int i = 0; i < levels.arraySize; i++)
        {
            SerializedProperty level = levels.GetArrayElementAtIndex(i);
            level.isExpanded = true;
            EditorGUILayout.PropertyField(level, new GUIContent(profile.levels[i].name), true);
            EditorGUILayout.Space(4f);
        }
        so.ApplyModifiedProperties();
        EditorGUILayout.EndScrollView();
    }

    // ---- Hit feel ----

    private void DrawHitFeel()
    {
        HitFeelProfile profile = AssetDatabase.LoadAssetAtPath<HitFeelProfile>(JamKitVfxAssets.HitFeelPath);
        if (profile == null)
        {
            EditorGUILayout.HelpBox("Vuruş Hissi Profili yok: Tools → Hadebameyi → Kurulum'dan efekt varlıklarını kur.", MessageType.Warning);
            return;
        }
        bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
        EditorGUILayout.LabelField("Bütün düşmanlar bu tek dosyayı okur: tepki, sendeleme, ragdoll, kan, parçalanma, oyuncunun kanlı ekranı.", JamStudioStyle.Wrap);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(new GUIContent("Hafif", "Az kan, parçalanma yok."), GUILayout.Height(24f))) Apply(profile, Gentle);
        if (GUILayout.Button(new GUIContent("Varsayılan", "Kitin ayarı."), GUILayout.Height(24f))) Apply(profile, null);
        if (GUILayout.Button(new GUIContent("Vahşi", "Bol kan, kolay parçalanma, büyük kan gölleri."), GUILayout.Height(24f))) Apply(profile, Brutal);
        if (GUILayout.Button("Dosyayı seç", GUILayout.Height(24f), GUILayout.Width(90f))) { Selection.activeObject = profile; EditorGUIUtility.PingObject(profile); }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(4f);
        Editor.CreateCachedEditor(profile, null, ref feelEditor);
        feelEditor.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    /// <summary>Back to the defaults, then the preset on top; the sounds stay.</summary>
    private static void Apply(HitFeelProfile profile, System.Action<HitFeelProfile> preset)
    {
        Undo.RecordObject(profile, "Vuruş hissi ön ayarı");
        SoundCue heartbeat = profile.heartbeat, gib = profile.gibSound;
        HitFeelProfile defaults = CreateInstance<HitFeelProfile>();
        EditorUtility.CopySerialized(defaults, profile);
        DestroyImmediate(defaults);
        profile.name = HitFeelProfile.ResourcePath;
        profile.heartbeat = heartbeat;
        profile.gibSound = gib;
        preset?.Invoke(profile);
        EditorUtility.SetDirty(profile);
    }

    private static void Gentle(HitFeelProfile p)
    {
        p.bloodAmount = 0.35f;
        p.splatterSize = 0.6f;
        p.poolSize = 0.8f;
        p.headGibGore = 1.01f;
        p.limbSeverGore = 1.01f;
        p.explosionLimbs = 0;
        p.damageVignette = 0.5f;
    }

    private static void Brutal(HitFeelProfile p)
    {
        p.bloodAmount = 2f;
        p.splatterDistance = 5f;
        p.splatterSize = 1.5f;
        p.poolSize = 2.3f;
        p.headGibGore = 0.5f;
        p.limbSeverGore = 0.6f;
        p.explosionLimbs = 4;
        p.gibChunks = 24;
        p.ragdollForce = 1.4f;
        p.flinch = 1.3f;
    }
}
