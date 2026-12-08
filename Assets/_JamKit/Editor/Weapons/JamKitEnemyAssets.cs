using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Creates the enemy data (soldier, assault, sniper, grenadier, shield, heavy, rusher, turret,
/// exploder, dummy) and bakes their prefabs: jointed puppets holding AssetPack guns, a readable
/// silhouette per type (shield, armour plates, grenade belt), head hitbox ×2, bark label.
/// </summary>
public static class JamKitEnemyAssets
{
    public const string DataFolder = "Assets/_JamKit/Enemies";
    public const string PrefabFolder = "Assets/_JamKit/Prefabs/Enemies";

    public static EnemyBrain Prefab(string name) => AssetDatabase.LoadAssetAtPath<EnemyBrain>($"{PrefabFolder}/{name}.prefab");

    public const string DifficultyPath = "Assets/_JamKit/Resources/JamKitDifficulty.asset";
    public const string TacticsPath = "Assets/_JamKit/Resources/JamKitTactics.asset";

    /// <summary>The shared tactic weights file in Resources (created once; tuned values stay).</summary>
    public static TacticsProfile EnsureTactics()
    {
        var profile = AssetDatabase.LoadAssetAtPath<TacticsProfile>(TacticsPath);
        if (profile != null) return profile;
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
        profile = ScriptableObject.CreateInstance<TacticsProfile>();
        AssetDatabase.CreateAsset(profile, TacticsPath);
        return profile;
    }

    /// <summary>The difficulty levels file in Resources (created once; tuned values stay).</summary>
    public static DifficultyProfile EnsureDifficulty()
    {
        var profile = AssetDatabase.LoadAssetAtPath<DifficultyProfile>(DifficultyPath);
        if (profile != null) return profile;
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
        profile = ScriptableObject.CreateInstance<DifficultyProfile>();
        AssetDatabase.CreateAsset(profile, DifficultyPath);
        return profile;
    }

    /// <summary>Bumped when a kit update adds data defaults; older files get them once, tuned values stay.</summary>
    public const int KitVersion = 5;

    /// <summary>Every enemy prefab with its Turkish name and one line on how to beat it (Vitrin gallery, docs).</summary>
    public static readonly (string prefab, string title, string tip)[] Types =
    {
        ("Enemy_Asker", "Asker", "Dengeli. Siper alır, baskı ateşi açar, kuşatır."),
        ("Enemy_Hucumcu", "Hücumcu", "Pompalı. Siperden sipere koşarak yaklaşır. Uzakta tut."),
        ("Enemy_KeskinNisanci", "Keskin Nişancı", "Kırmızı lazer kilitlenince ateş eder. Lazeri görünce saklan."),
        ("Enemy_Bombaci", "Bombacı", "Aynı siperde oyalanırsan bomba atar. Yer değiştir."),
        ("Enemy_Kalkanli", "Kalkanlı", "Önden mermi geçmez. Bacağa ateş et, yandan dolan ya da bomba at."),
        ("Enemy_Agir", "Ağır", "Zırhlı ve yavaş, kurşun yağdırır. Zırh parçalanınca altı açılır."),
        ("Enemy_Kosucu", "Koşucu", "Bıçakla üstüne koşar."),
        ("Enemy_Patlayan", "Patlayan", "Yaklaşıp patlar. Uzaktan vur."),
    };

    private static readonly System.Collections.Generic.Dictionary<string, Vector3> Muzzles = new System.Collections.Generic.Dictionary<string, Vector3>
    {
        { "Tufek", new Vector3(0f, 0.062f, 0.72f) },
        { "Pompali", new Vector3(0f, 0.078f, 0.72f) },
        { "Sniper", new Vector3(0f, 0.056f, 1.13f) },
        { "Tabanca", new Vector3(0f, 0.067f, 0.22f) },
    };

    [MenuItem("Tools/Hadebameyi/Kurulum/Düşman prefab'larını yeniden kur")]
    public static void Build()
    {
        JamKitEditorUtil.EnsureFolder(DataFolder);
        JamKitEditorUtil.EnsureFolder(PrefabFolder);
        EnsureDifficulty();
        EnsureTactics();
        EnemyData soldier = Data("ENM_Asker", d =>
        {
            d.displayName = "Asker";
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Taramali");
        });
        EnemyData rusher = Data("ENM_Kosucu", d =>
        {
            d.displayName = "Koşucu";
            d.maxHealth = 60f;
            d.walkSpeed = 3f;
            d.runSpeed = 6.5f;
            d.attack = EnemyAttack.Melee;
            d.damage = 15f;
            d.attackInterval = 0.8f;
            d.useCover = false;
            d.canFlank = false;
            d.reaction = 0.3f;
            d.barkSpotted = "Yakaladım seni!";
        }, d =>
        {
            d.magazine = 0;
            d.attackSound = JamKitAudioSetup.Cue("Bicak_Savur");
        });
        EnemyData turret = Data("ENM_Taret", d =>
        {
            d.displayName = "Taret";
            d.maxHealth = 150f;
            d.stationary = true;
            d.sightRange = 25f;
            d.fieldOfView = 120f;
            d.attackRange = 25f;
            d.burst = 5;
            d.burstInterval = 0.09f;
            d.attackInterval = 1.6f;
            d.damage = 5f;
            d.spread = 3f;
            d.useCover = false;
            d.canFlank = false;
            d.hearing = 0f;
            d.barkSpotted = "HEDEF";
            d.barkLost = "TARAMA";
            d.barkHurt = "";
        }, d =>
        {
            d.magazine = 0;
            d.canSuppress = false;
            d.blindFire = false;
            d.retreatHealth = 0f;
            d.staggerScale = 0f;
            d.suppressible = 0f;
        });
        EnemyData exploder = Data("ENM_Patlayan", d =>
        {
            d.displayName = "Patlayan";
            d.maxHealth = 40f;
            d.walkSpeed = 2.5f;
            d.runSpeed = 5.5f;
            d.attack = EnemyAttack.Explode;
            d.damage = 60f;
            d.useCover = false;
            d.canFlank = false;
            d.reaction = 0.2f;
            d.barkSpotted = "!!!";
        }, d =>
        {
            d.magazine = 0;
            d.suppressible = 0f;
        });
        EnemyData dummy = Data("ENM_Manken", d =>
        {
            d.displayName = "Manken asker";
            d.passive = true;
            d.hearing = 0f;
            d.useCover = false;
            d.canFlank = false;
            d.barkSpotted = "";
            d.barkLost = "";
        }, null);
        EnemyData assault = Data("ENM_Hucumcu", d =>
        {
            d.displayName = "Hücumcu";
            d.maxHealth = 110f;
            d.walkSpeed = 2.6f;
            d.runSpeed = 5.2f;
            d.reaction = 0.45f;
            d.attackRange = 11f;
            d.preferredRange = 4.5f;
            d.minRange = 1.5f;
            d.attackInterval = 1f;
            d.burst = 1;
            d.pellets = 7;
            d.damage = 4.5f;
            d.spread = 6.5f;
            d.magazine = 6;
            d.reloadSeconds = 2.6f;
            d.advances = true;
            d.canSuppress = false;
            d.blindFire = false;
            d.retreatHealth = 0f;
            d.suppressible = 0.45f;
            d.barkSpotted = "Üstüne gidiyorum!";
            d.barkAdvance = "İlerliyorum, ört beni!";
            d.barkFlank = "Yanından giriyorum!";
        }, d => d.attackSound = JamKitAudioSetup.Cue("Atis_Pompali"));
        EnemyData sniper = Data("ENM_KeskinNisanci", d =>
        {
            d.displayName = "Keskin Nişancı";
            d.maxHealth = 70f;
            d.sightRange = 45f;
            d.fieldOfView = 90f;
            d.reaction = 0.8f;
            d.attackRange = 42f;
            d.preferredRange = 16f;
            d.minRange = 7f;
            d.attackInterval = 2.6f;
            d.burst = 1;
            d.damage = 40f;
            d.spread = 1.2f;
            d.magazine = 5;
            d.reloadSeconds = 3f;
            d.aimTime = 1.5f;
            d.relocateAfterShots = 2;
            d.canFlank = false;
            d.canSuppress = false;
            d.blindFire = false;
            d.retreatHealth = 0.5f;
            d.coverSearchRadius = 22f;
            d.barkSpotted = "Hedef görüldü.";
            d.barkRelocate = "Yer değiştiriyorum.";
        }, d => d.attackSound = JamKitAudioSetup.Cue("Atis_Sniper"));
        EnemyData grenadier = Data("ENM_Bombaci", d =>
        {
            d.displayName = "Bombacı";
            d.maxHealth = 90f;
            d.attackRange = 14f;
            d.preferredRange = 11f;
            d.burst = 2;
            d.burstInterval = 0.25f;
            d.damage = 6f;
            d.spread = 4.5f;
            d.magazine = 12;
            d.grenades = 4;
            d.grenadeCooldown = 6f;
            d.canFlank = false;
            d.barkSpotted = "Bombalar hazır!";
        }, d => d.attackSound = JamKitAudioSetup.Cue("Atis_Tabanca"));
        EnemyData shield = Data("ENM_Kalkanli", d =>
        {
            d.displayName = "Kalkanlı";
            d.maxHealth = 120f;
            d.walkSpeed = 1.9f;
            d.runSpeed = 3.2f;
            d.reaction = 0.5f;
            d.attackRange = 14f;
            d.preferredRange = 5f;
            d.minRange = 2f;
            d.attackInterval = 1.6f;
            d.burst = 2;
            d.burstInterval = 0.3f;
            d.damage = 7f;
            d.spread = 3.5f;
            d.magazine = 12;
            d.useCover = false;
            d.canFlank = false;
            d.canSuppress = false;
            d.blindFire = false;
            d.retreatHealth = 0f;
            d.staggerScale = 0.8f;
            d.suppressible = 0.15f;
            d.barkSpotted = "Kalkan önde!";
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Tabanca");
            d.footstepVolume = 1.25f;
        });
        EnemyData heavy = Data("ENM_Agir", d =>
        {
            d.displayName = "Ağır";
            d.maxHealth = 260f;
            d.walkSpeed = 1.4f;
            d.runSpeed = 2f;
            d.reaction = 0.7f;
            d.attackRange = 20f;
            d.preferredRange = 11f;
            d.attackInterval = 2.4f;
            d.burst = 14;
            d.burstInterval = 0.07f;
            d.damage = 3.5f;
            d.spread = 6.5f;
            d.magazine = 70;
            d.reloadSeconds = 3.5f;
            d.useCover = false;
            d.canFlank = false;
            d.prefersSuppress = true;
            d.blindFire = false;
            d.retreatHealth = 0f;
            d.staggerScale = 0.25f;
            d.suppressible = 0f;
            d.barkSpotted = "Yağdırıyorum!";
            d.barkSuppress = "Başını kaldırtmıyorum!";
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Taramali");
            d.footstepVolume = 1.5f; // the heavy is heard before it is seen
        });

        foreach (EnemyData d in new[] { soldier, rusher, turret, exploder, dummy, assault, sniper, grenadier, shield, heavy })
        {
            d.alertSound = JamKitAudioSetup.Cue("Dusman_Uyari");
            if (d.attackSound == null) d.attackSound = JamKitAudioSetup.Cue("Silah_Ates");
            d.hurtSound = JamKitAudioSetup.Cue("Isabet");
            d.reloadSound = JamKitAudioSetup.Cue("Sarjor_Tak");
            d.grenadeSound = JamKitAudioSetup.Cue("Patlama");
            d.grenadeBounceSound = JamKitAudioSetup.Cue("Bomba_Sekme");
            d.barkSound = JamKitAudioSetup.Cue("Telsiz");
            d.whizSound = JamKitAudioSetup.Cue("Vizilti");
            d.grenadeModel = AssetDatabase.LoadAssetAtPath<GameObject>(KitArt.Pack + "Prefabs/14_Oynanis_Poligon/AP_EQP_ElBombasi.prefab");
            EditorUtility.SetDirty(d);
        }

        SavePrefab("Enemy_Asker", Dressed(BuildHumanoid(soldier, "Karakter", "Karakter_Ikincil", "Tufek", 1f), "CHR_AP_TaktikAsker", 1f));
        SavePrefab("Enemy_Kosucu", Dressed(BuildHumanoid(rusher, "Tehlike", "Koyu", null, 0.9f), "CHR_AP_KorkuGolge", 0.9f));
        SavePrefab("Enemy_Taret", BuildTurret(turret));
        // The exploder is a puppet too (it ragdolls and bursts apart), dressed as the explosive minion; "" = empty hands.
        SavePrefab("Enemy_Patlayan", Dressed(BuildHumanoid(exploder, "Tehlike", "Vurgu", "", 0.85f), "CHR_AP_PatlayiciMinyon", 0.85f));
        SavePrefab("Enemy_Manken", Dressed(BuildHumanoid(dummy, "Karakter", "Karakter_Ikincil", "Tufek", 1f), "CHR_AP_TaktikAsker", 1f));
        SavePrefab("Enemy_Hucumcu", Dressed(BuildHumanoid(assault, "Koyu", "Tehlike", "Pompali", 1f), "CHR_AP_GuvenlikBotu", 1f));
        GameObject marksman = Dressed(BuildHumanoid(sniper, "Karakter_Ikincil", "Vurgu", "Sniper", 0.97f), "CHR_AP_KeskinNisanci", 0.95f);
        SavePrefab("Enemy_KeskinNisanci", marksman);
        GameObject bomber = Dressed(BuildHumanoid(grenadier, "Karakter", "Tehlike", "Tabanca", 1f), "CHR_AP_TaktikAsker", 1f);
        GrenadeBelt(bomber.GetComponent<EnemyBody>(), 1f);
        SavePrefab("Enemy_Bombaci", bomber);
        GameObject shielded = Dressed(BuildHumanoid(shield, "Karakter_Ikincil", "Koyu", "Tabanca", 1f, new Vector3(0.3f, 0.34f, 0.3f)), "CHR_AP_AgirZirhli", 1f);
        Shield(shielded.GetComponent<EnemyBody>(), 1f);
        SavePrefab("Enemy_Kalkanli", shielded);
        const float big = 1.18f;
        GameObject tank = Dressed(BuildHumanoid(heavy, "Koyu", "Metal", "Tufek", big, null, 1.3f), "CHR_AP_AgirZirhli", big);
        Armour(tank.GetComponent<EnemyBody>(), big);
        SavePrefab("Enemy_Agir", tank);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Loads or creates one enemy file. setup runs on new files; upgrade runs once on files older than KitVersion (and on new ones).</summary>
    private static EnemyData Data(string file, System.Action<EnemyData> setup, System.Action<EnemyData> upgrade)
    {
        string path = $"{DataFolder}/{file}.asset";
        var d = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (d == null)
        {
            d = ScriptableObject.CreateInstance<EnemyData>();
            setup(d);
            AssetDatabase.CreateAsset(d, path);
        }
        if (d.kitVersion < KitVersion)
        {
            upgrade?.Invoke(d);
            d.kitVersion = KitVersion;
            EditorUtility.SetDirty(d);
        }
        return d;
    }

    private static void SavePrefab(string name, GameObject root)
    {
        SetLayer(root, GameLayers.Enemy);
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Material Mat(string role)
    {
        Palette palette = Palette.Active;
        Material m = palette != null ? PaletteTools.MaterialFor(palette, role) : null;
        return m != null ? m : AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
    }

    private static GameObject Root(string name, EnemyData data, bool agent, out EnemyBrain brain)
    {
        var root = new GameObject(name);
        if (agent)
        {
            var nav = root.AddComponent<NavMeshAgent>();
            nav.radius = 0.35f;
            nav.height = 1.8f;
        }
        root.AddComponent<Health>();
        brain = root.AddComponent<EnemyBrain>();
        brain.data = data;
        return root;
    }

    /// <summary>
    /// A jointed puppet (EnemyBody): hips, torso, head, two-part arms and legs. Every bone has a box or
    /// sphere collider, a kinematic rigidbody, a character joint for the ragdoll and a hitbox
    /// (head ×2 weak point, torso ×1, limbs ×0.75).
    /// </summary>
    private const string CharacterFolder = "Assets/_JamKit/AssetPack/Prefabs/08_Karakterler";
    private static readonly string[] PuppetBodyParts = { "Kemer", "Gogus", "Yelek", "Yuz", "Kask", "Vizor", "Pazu", "Onkol", "El", "Uyluk", "Baldir", "Bot" };

    /// <summary>
    /// Dresses a puppet in an AssetPack rigged character (CHR_AP_*): the character follows the puppet's
    /// bones (EnemyRigVisual), its collider is removed so hits land on the puppet's hitboxes.
    /// </summary>
    private static void Dress(GameObject root, string character, float s)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterFolder}/{character}.prefab");
        if (prefab == null) return; // no AssetPack characters: the plain puppet stays
        EnemyBody puppet = root.GetComponent<EnemyBody>();
        var parts = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            if (System.Array.IndexOf(PuppetBodyParts, r.name) >= 0) parts.Add(r);
        var rig = (GameObject)Object.Instantiate(prefab, root.GetComponent<EnemyBrain>().visual, false);
        rig.name = "Karakter";
        rig.transform.localScale = Vector3.one * s;
        foreach (Collider c in rig.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (Renderer r in rig.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        var visual = root.AddComponent<EnemyRigVisual>();
        visual.rig = rig.transform;
        visual.puppetParts = parts.ToArray();
        foreach (Renderer r in parts) r.enabled = false;
    }

    private static GameObject BuildHumanoid(EnemyData data, string bodyRole, string accentRole, string weaponModel, float s,
        Vector3? gunAt = null, float gunScale = 1f)
    {
        GameObject root = Root("Enemy", data, true, out EnemyBrain brain);
        Transform visual = new GameObject("Gorsel").transform;
        visual.SetParent(root.transform, false);
        brain.visual = visual;
        Material body = Mat(bodyRole), accent = Mat(accentRole), dark = Mat("Koyu");
        var puppet = root.AddComponent<EnemyBody>();

        Transform hips = Bone(visual, "Kalca", new Vector3(0f, 0.98f, 0f) * s, 10f, new Vector3(0.34f, 0.22f, 0.24f) * s, Vector3.zero, BodyPart.Torso, 1f);
        Part(hips, PrimitiveType.Cube, "Kemer", Vector3.zero, new Vector3(0.36f, 0.2f, 0.26f) * s, accent, false);
        Transform spine = Bone(hips, "Govde", new Vector3(0f, 0.1f, 0f) * s, 12f, new Vector3(0.46f, 0.52f, 0.28f) * s, new Vector3(0f, 0.28f, 0f) * s, BodyPart.Torso, 1f);
        Joint(spine, -15f, 30f, 15f, 15f);
        Part(spine, PrimitiveType.Cube, "Gogus", new Vector3(0f, 0.28f, 0f) * s, new Vector3(0.46f, 0.52f, 0.28f) * s, body, false);
        Part(spine, PrimitiveType.Cube, "Yelek", new Vector3(0f, 0.3f, 0.02f) * s, new Vector3(0.48f, 0.3f, 0.3f) * s, dark, false);

        Transform head = Bone(spine, "Kafa", new Vector3(0f, 0.56f, 0f) * s, 4f, Vector3.zero, new Vector3(0f, 0.14f, 0f) * s, BodyPart.Head, 2f, 0.14f * s);
        Joint(head, -40f, 40f, 30f, 30f);
        Part(head, PrimitiveType.Sphere, "Yuz", new Vector3(0f, 0.14f, 0f) * s, Vector3.one * 0.27f * s, accent, false);
        Part(head, PrimitiveType.Cube, "Kask", new Vector3(0f, 0.22f, -0.01f) * s, new Vector3(0.3f, 0.12f, 0.31f) * s, dark, false);
        Part(head, PrimitiveType.Cube, "Vizor", new Vector3(0f, 0.15f, 0.13f) * s, new Vector3(0.22f, 0.06f, 0.05f) * s, Mat("Vurgu"), false);
        brain.eye = new GameObject("Goz").transform;
        brain.eye.SetParent(head, false);
        brain.eye.localPosition = new Vector3(0f, 0.15f, 0.16f) * s;

        Transform[] arms = new Transform[4];
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -0.29f : 0.29f;
            string tag = side == 0 ? "Sol" : "Sag";
            Transform upper = Bone(spine, "Kol_Ust_" + tag, new Vector3(x, 0.5f, 0f) * s, 2.5f, new Vector3(0.12f, 0.32f, 0.12f) * s, new Vector3(0f, -0.15f, 0f) * s, BodyPart.Arm, 0.75f);
            Joint(upper, -90f, 60f, 70f, 40f);
            Part(upper, PrimitiveType.Cube, "Pazu", new Vector3(0f, -0.15f, 0f) * s, new Vector3(0.12f, 0.32f, 0.12f) * s, body, false);
            Transform lower = Bone(upper, "Kol_Alt_" + tag, new Vector3(0f, -0.3f, 0f) * s, 1.5f, new Vector3(0.11f, 0.3f, 0.11f) * s, new Vector3(0f, -0.14f, 0f) * s, BodyPart.Arm, 0.75f);
            Joint(lower, -130f, 0f, 5f, 5f);
            Part(lower, PrimitiveType.Cube, "Onkol", new Vector3(0f, -0.13f, 0f) * s, new Vector3(0.105f, 0.28f, 0.105f) * s, body, false);
            Part(lower, PrimitiveType.Cube, "El", new Vector3(0f, -0.3f, 0f) * s, Vector3.one * 0.1f * s, accent, false);
            arms[side * 2] = upper;
            arms[side * 2 + 1] = lower;
        }
        Transform[] legs = new Transform[4];
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -0.11f : 0.11f;
            string tag = side == 0 ? "Sol" : "Sag";
            Transform thigh = Bone(hips, "Bacak_Ust_" + tag, new Vector3(x, -0.08f, 0f) * s, 6f, new Vector3(0.16f, 0.44f, 0.16f) * s, new Vector3(0f, -0.22f, 0f) * s, BodyPart.Leg, 0.75f);
            Joint(thigh, -90f, 30f, 35f, 20f);
            Part(thigh, PrimitiveType.Cube, "Uyluk", new Vector3(0f, -0.22f, 0f) * s, new Vector3(0.16f, 0.44f, 0.16f) * s, body, false);
            Transform shin = Bone(thigh, "Bacak_Alt_" + tag, new Vector3(0f, -0.44f, 0f) * s, 3.5f, new Vector3(0.14f, 0.42f, 0.14f) * s, new Vector3(0f, -0.2f, 0f) * s, BodyPart.Leg, 0.75f);
            Joint(shin, 0f, 130f, 5f, 5f);
            Part(shin, PrimitiveType.Cube, "Baldir", new Vector3(0f, -0.2f, 0f) * s, new Vector3(0.14f, 0.4f, 0.14f) * s, body, false);
            Part(shin, PrimitiveType.Cube, "Bot", new Vector3(0f, -0.42f, 0.04f) * s, new Vector3(0.15f, 0.09f, 0.26f) * s, dark, false);
            legs[side * 2] = thigh;
            legs[side * 2 + 1] = shin;
        }

        puppet.hips = hips;
        puppet.spine = spine;
        puppet.head = head;
        puppet.upperArmLeft = arms[0];
        puppet.lowerArmLeft = arms[1];
        puppet.upperArmRight = arms[2];
        puppet.lowerArmRight = arms[3];
        puppet.thighLeft = legs[0];
        puppet.shinLeft = legs[1];
        puppet.thighRight = legs[2];
        puppet.shinRight = legs[3];

        if (!string.IsNullOrEmpty(weaponModel))
        {
            // The AssetPack gun held at the chest; it follows the torso's aim and drops on death.
            Transform weapon = new GameObject("Silah").transform;
            weapon.SetParent(spine, false);
            weapon.localPosition = (gunAt ?? new Vector3(0.1f, 0.34f, 0.26f)) * s;
            weapon.localScale = Vector3.one * gunScale;
            GameObject model = JamKitWeaponAssets.Model(weaponModel);
            if (model != null)
            {
                GameObject copy = Object.Instantiate(model, weapon, false);
                copy.name = "Model";
                foreach (Collider c in copy.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (MonoBehaviour m in copy.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m);
            }
            else Part(weapon, PrimitiveType.Cube, "Govde", new Vector3(0f, 0.04f, 0.15f), new Vector3(0.07f, 0.1f, 0.6f), dark, false);
            puppet.gun = weapon;
            brain.muzzle = new GameObject("Namlu").transform;
            brain.muzzle.SetParent(weapon, false);
            brain.muzzle.localPosition = Muzzles.TryGetValue(weaponModel, out Vector3 tip) ? tip : new Vector3(0f, 0.06f, 0.7f);
        }
        else if (weaponModel == null)
        {
            // Rushers carry a knife in the right hand.
            GameObject knife = JamKitWeaponAssets.Model("Bicak");
            if (knife != null)
            {
                GameObject copy = Object.Instantiate(knife, arms[3], false);
                copy.name = "Bicak";
                copy.transform.localPosition = new Vector3(0f, -0.3f, 0.03f) * s;
                copy.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                foreach (Collider c in copy.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (MonoBehaviour m in copy.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(m);
            }
        }
        brain.barkLabel = Label(root.transform, 2.2f * s);
        return root;
    }

    /// <summary>One puppet bone: collider (box, or sphere when radius &gt; 0), kinematic rigidbody and hitbox.</summary>
    private static Transform Bone(Transform parent, string name, Vector3 position, float mass, Vector3 size, Vector3 center,
        BodyPart part, float multiplier, float radius = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        if (radius > 0f)
        {
            var sphere = go.AddComponent<SphereCollider>();
            sphere.radius = radius;
            sphere.center = center;
        }
        else
        {
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.center = center;
        }
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.isKinematic = true;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.6f;
        var hitbox = go.AddComponent<Hitbox>();
        hitbox.part = part;
        hitbox.multiplier = multiplier;
        hitbox.weakPoint = part == BodyPart.Head;
        return go.transform;
    }

    /// <summary>Ragdoll joint to the parent bone: twist around local X (bend), swing limits around Y and Z.</summary>
    private static void Joint(Transform bone, float lowTwist, float highTwist, float swing1, float swing2)
    {
        var joint = bone.gameObject.AddComponent<CharacterJoint>();
        joint.connectedBody = bone.parent.GetComponent<Rigidbody>();
        joint.axis = Vector3.right;
        joint.swingAxis = Vector3.forward;
        joint.lowTwistLimit = new SoftJointLimit { limit = lowTwist };
        joint.highTwistLimit = new SoftJointLimit { limit = highTwist };
        joint.swing1Limit = new SoftJointLimit { limit = swing1 };
        joint.swing2Limit = new SoftJointLimit { limit = swing2 };
        joint.enableProjection = true;
        joint.enablePreprocessing = false;
    }

    /// <summary>A riot shield in front of the torso: stops every bullet, leaves the shins open, swings aside on a stagger.</summary>
    private static void Shield(EnemyBody puppet, float s)
    {
        Transform shield = new GameObject("Kalkan").transform;
        shield.SetParent(puppet.spine, false);
        shield.localPosition = new Vector3(-0.05f, 0.3f, 0.42f) * s;
        var box = shield.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(0.64f, 1.18f, 0.06f) * s;
        var hitbox = shield.gameObject.AddComponent<Hitbox>();
        hitbox.shield = true;
        hitbox.part = BodyPart.Other;
        shield.gameObject.AddComponent<Surface>().type = SurfaceType.Metal;
        Part(shield, PrimitiveType.Cube, "Plaka", Vector3.zero, new Vector3(0.64f, 1.18f, 0.05f) * s, Mat("Metal"), false);
        Part(shield, PrimitiveType.Cube, "Kenar", new Vector3(0f, 0f, 0.01f), new Vector3(0.68f, 0.06f, 0.06f) * s, Mat("Koyu"), false).transform.localPosition = new Vector3(0f, 0.6f * s, 0.01f);
        Part(shield, PrimitiveType.Cube, "Pencere", new Vector3(0f, 0.36f, 0.03f) * s, new Vector3(0.36f, 0.09f, 0.02f) * s, Mat("Koyu"), false);
        puppet.shield = shield;
        // The AssetPack tactical shield replaces the box look; the collider and hitbox stay.
        GameObject look = KitArt.Look(shield, "Prefabs/08_Karakterler/AP_EQP_TaktikKalkan", 1.18f * s, false);
        if (look != null)
        {
            look.transform.localPosition = Vector3.zero;
            foreach (string part in new[] { "Plaka", "Kenar", "Pencere" }) KitArt.HideBox(shield.Find(part)?.gameObject);
        }
    }

    /// <summary>Breakable plates on chest and head: bullets wear them down (sparks), then they fall off.</summary>
    private static void Armour(EnemyBody puppet, float s)
    {
        Plate(puppet.spine, "Zirh_Gogus", new Vector3(0f, 0.3f, 0f) * s, new Vector3(0.46f, 0.5f, 0.38f) * s, BodyPart.Torso, 160f, 0.15f, "AP_EQP_ZirhGogus");
        Plate(puppet.head, "Zirh_Kask", new Vector3(0f, 0.16f, 0f) * s, new Vector3(0.34f, 0.31f, 0.35f) * s, BodyPart.Head, 80f, 0.2f, "AP_EQP_ZirhKask");
    }

    /// <summary>A plate wearing the AssetPack armour piece (art) stretched to its box; it falls off with it.</summary>
    private static void Plate(Transform bone, string name, Vector3 center, Vector3 size, BodyPart part, float armour, float passThrough, string art)
    {
        var plate = new GameObject(name);
        plate.transform.SetParent(bone, false);
        plate.transform.localPosition = center;
        plate.AddComponent<BoxCollider>().size = size;
        var hitbox = plate.AddComponent<Hitbox>();
        hitbox.part = part;
        hitbox.armor = armour;
        hitbox.armorPassThrough = passThrough;
        plate.AddComponent<Surface>().type = SurfaceType.Metal;
        GameObject box = Part(plate.transform, PrimitiveType.Cube, "Plaka", Vector3.zero, size * 1.02f, Mat("Metal"), false);
        GameObject look = KitArt.Look(box.transform, "Prefabs/08_Karakterler/" + art, 0f, false);
        if (look == null) return;
        KitArt.FitInto(look, box.transform);
        KitArt.HideBox(box);
    }

    /// <summary>A bandolier of grenades across the chest so the grenadier reads at a glance.</summary>
    private static void GrenadeBelt(EnemyBody puppet, float s)
    {
        Material red = Mat("Tehlike");
        Part(puppet.spine, PrimitiveType.Cube, "Kemer", new Vector3(0f, 0.3f, 0.15f) * s, new Vector3(0.5f, 0.07f, 0.03f) * s, Mat("Koyu"), false)
            .transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
        for (int i = 0; i < 4; i++)
            Part(puppet.spine, PrimitiveType.Sphere, "Bomba_" + i, new Vector3(-0.15f + i * 0.1f, 0.2f + i * 0.07f, 0.17f) * s, Vector3.one * 0.08f * s, red, false);
        // The AssetPack bandolier replaces the box and spheres.
        GameObject look = KitArt.Look(puppet.spine, "Prefabs/08_Karakterler/AP_EQP_BombaKemeri", 0f, false);
        if (look == null) return;
        look.transform.localPosition = new Vector3(0f, 0.12f, 0.1f) * s;
        look.transform.localRotation = Quaternion.identity;
        look.transform.localScale = Vector3.one * s;
        KitArt.HideBox(puppet.spine.Find("Kemer")?.gameObject);
        for (int i = 0; i < 4; i++) KitArt.HideBox(puppet.spine.Find("Bomba_" + i)?.gameObject);
    }

    /// <summary>
    /// Dresses the turret in the AssetPack security turret: its base on the stand, its head under our
    /// aiming head (the brain turns it). Colliders and the red weak-point eye stay ours; its animator is
    /// off because the brain aims the head.
    /// </summary>
    private static void DressTurret(Transform root, Transform aimHead)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_JamKit/AssetPack/Prefabs/09_Hareketli_Hazir/ANM_AP_GuvenlikTaret.prefab");
        if (prefab == null) return;
        var turret = (GameObject)Object.Instantiate(prefab, root, false);
        turret.name = "Taret_Gorunum";
        foreach (Collider c in turret.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (Animator a in turret.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        Transform head = turret.transform.Find("Head");
        if (head != null)
        {
            head.SetParent(aimHead, true);
            head.localRotation = Quaternion.identity;
        }
        Hide(root, "Ayak");
        Hide(aimHead, "Govde");
        Hide(aimHead, "Namlu");
    }

    /// <summary>Hides a box part's look; its collider keeps working.</summary>
    private static void Hide(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
    }

    private static GameObject Dressed(GameObject root, string character, float s)
    {
        Dress(root, character, s);
        return root;
    }

    private static GameObject BuildTurret(EnemyData data)
    {
        GameObject root = Root("Enemy", data, false, out EnemyBrain brain);
        Part(root.transform, PrimitiveType.Cylinder, "Ayak", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), Mat("Koyu"), true);
        Transform head = new GameObject("Kafa").transform;
        head.SetParent(root.transform, false);
        head.localPosition = new Vector3(0f, 1.1f, 0f);
        brain.visual = head;
        GameObject box = Part(head, PrimitiveType.Cube, "Govde", Vector3.zero, new Vector3(0.7f, 0.45f, 0.7f), Mat("Metal"), true);
        var weak = Part(head, PrimitiveType.Cube, "Goz", new Vector3(0f, 0.05f, 0.36f), new Vector3(0.3f, 0.12f, 0.06f), Mat("Tehlike"), true).AddComponent<Hitbox>();
        weak.multiplier = 2.5f;
        weak.weakPoint = true;
        Part(head, PrimitiveType.Cube, "Namlu", new Vector3(0f, -0.05f, 0.6f), new Vector3(0.1f, 0.1f, 0.6f), Mat("Koyu"), false);
        brain.eye = new GameObject("Goz").transform;
        brain.eye.SetParent(head, false);
        brain.eye.localPosition = new Vector3(0f, 0.05f, 0.45f);
        brain.muzzle = new GameObject("NamluUcu").transform;
        brain.muzzle.SetParent(head, false);
        brain.muzzle.localPosition = new Vector3(0f, -0.05f, 0.95f);
        brain.barkLabel = Label(root.transform, 1.8f);
        box.name = "Govde";
        DressTurret(root.transform, head);
        return root;
    }

    private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static TextMesh Label(Transform parent, float height)
    {
        var go = new GameObject("Haykiris");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, height, 0f);
        var mesh = go.AddComponent<TextMesh>();
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 48;
        mesh.characterSize = 0.04f;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        Palette palette = Palette.Active;
        mesh.color = palette != null ? palette.uiAccent : Color.yellow;
        go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        go.AddComponent<WorldText>(); // a shout must not give away an enemy behind a wall
        go.SetActive(false);
        return mesh;
    }

    private static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }
}
