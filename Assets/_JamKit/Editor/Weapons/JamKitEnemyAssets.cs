using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Creates the enemy data and bakes the prefabs of the ten elite types (Tim Askeri, Kapı Kırıcı,
/// Keskin Nişancı, Topçu, Kalkan Öncüsü, Ağır Makineli, Gölge, Fanatik, Komutan, Sıçrayan) plus the
/// turret and the training dummy: jointed puppets holding AssetPack guns, a readable silhouette per
/// type (shield, armour, grenade belt, cooler, antenna, jump pack...), head hitbox ×2, bark label,
/// and each type's special ability component (EnemyAbility).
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
    public const int KitVersion = 9;

    /// <summary>Every enemy prefab with its Turkish name and one line on how to beat it (Vitrin gallery, docs).</summary>
    public static readonly (string prefab, string title, string tip)[] Types =
    {
        ("Enemy_Asker", "Tim Askeri", "Nişan alınca yana yuvarlanır. Nişanı uzatma: ani ateş et ya da yuvarlanmayı harcatıp vur."),
        ("Enemy_Hucumcu", "Kapı Kırıcı", "Çömelip parlar, sonra üstüne atılır. Parlarken vur (atılamaz) ya da son anda yana adım at."),
        ("Enemy_KeskinNisanci", "Keskin Nişancı", "Lazer kilitlenince ateş eder, düz koşanı önden vurur. Zikzak çiz; yaklaşınca geriye sıçrar."),
        ("Enemy_Bombaci", "Topçu", "Üç bombayı üst üste atar. Durma; göğsündeki bomba kemerini vur, patlar."),
        ("Enemy_Kalkanli", "Kalkan Öncüsü", "Kalkanla üstüne hücum eder. Yana çekil; hücumdan sonra kalkan açıkken vur."),
        ("Enemy_Agir", "Ağır Makineli", "Namlu dönerken saklan; tarama bitince ısınır: sırtındaki parlayan soğutucuyu vur."),
        ("Enemy_Kosucu", "Gölge", "Görünmez: göz parıltısı ve ayak sesi ele verir. Fener görünür yapar; saldırmadan önce belirir."),
        ("Enemy_Patlayan", "Fanatik", "Zikzakla koşar, yakında sıçrayıp patlar. Uzaktan vur; arkadaşlarının yanında patlat."),
        ("Enemy_Komutan", "Komutan", "Yakınındakiler hızlı ve isabetli. Arkada durur: önce onu indir, takım bozguna uğrar."),
        ("Enemy_Sicrayan", "Sıçrayan", "Yandan ve tepeden sıçrayarak gelir. Havada yön değiştiremez: havadayken vur."),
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
            d.displayName = "Tim Askeri";
            d.walkSpeed = 2.4f;
            d.runSpeed = 5f;
            d.reaction = 0.35f;
            d.aimLag = 0.12f;
            d.strafe = 0.75f;
            d.grenades = 1;
            d.grenadeCooldown = 12f;
            d.barkSpotted = "Temas! Orada!";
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
            d.displayName = "Gölge";
            d.maxHealth = 70f;
            d.runSpeed = 7.2f;
            // Two of them caught a still player for 56 damage a second (dead in two): now about 30.
            d.damage = 15f;
            d.attackInterval = 1f;
            d.reaction = 0.25f;
            d.strafe = 0.8f;
            d.searchSeconds = 12f;
            d.barkSpotted = "";
            d.barkLost = "";
            d.barkHurt = "";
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
            d.displayName = "Fanatik";
            d.maxHealth = 45f;
            d.runSpeed = 7f;
            d.damage = 80f;
            d.explodeRadius = 5f;
            d.strafe = 0.9f;
            d.barkSpotted = "Sonunda!";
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
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Pompali");
            d.displayName = "Kapı Kırıcı";
            d.runSpeed = 5.8f;
            d.reaction = 0.3f;
            d.strafe = 0.5f;
        });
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
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Sniper");
            d.sightRange = 50f;
            d.attackRange = 46f;
            d.reaction = 0.5f;
            // It leads a straight runner perfectly, but judges the run from 0.55 s ago: a zigzag beats it.
            d.aimLag = 0.55f;
            d.leadTarget = true;
            d.strafe = 0.3f;
        });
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
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Tabanca");
            d.displayName = "Topçu";
            d.grenades = 9;
            d.grenadeVolley = 3;
            d.grenadeVolleyInterval = 0.4f;
            d.grenadeCooldown = 6.5f;
            d.grenadeEagerness = 0.75f;
            d.reaction = 0.4f;
            d.barkGrenade = "Bombalar geliyor, üç tane!";
        });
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
            d.displayName = "Kalkan Öncüsü";
            d.reaction = 0.4f;
            d.strafe = 0f;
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
            d.displayName = "Ağır Makineli";
            d.magazine = 120;
            d.attackRange = 22f;
            d.reaction = 0.5f;
            d.strafe = 0f;
            d.aimLag = 0.15f;
        });
        EnemyData commander = Data("ENM_Komutan", d =>
        {
            d.displayName = "Komutan";
            d.maxHealth = 150f;
            d.walkSpeed = 2f;
            d.runSpeed = 4.2f;
            d.sightRange = 30f;
            d.attackRange = 26f;
            d.preferredRange = 16f;
            d.minRange = 8f;
            d.burst = 3;
            d.damage = 8f;
            d.spread = 2.5f;
            d.magazine = 30;
            d.grenades = 2;
            d.canFlank = false;
            d.retreatHealth = 0.5f;
            d.staggerScale = 0.6f;
            d.alertShareRadius = 30f;
            d.barkSpotted = "Tüm birimler, hedef orada!";
            d.barkHurt = "Beni koruyun!";
            d.barkRetreat = "Geri çekiliyorum, ateşi sürdürün!";
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Taramali");
            d.reaction = 0.3f;
            d.aimLag = 0.08f;
            d.leadTarget = true;
            d.strafe = 0.5f;
        });
        EnemyData leaper = Data("ENM_Sicrayan", d =>
        {
            d.displayName = "Sıçrayan";
            d.maxHealth = 85f;
            d.walkSpeed = 3f;
            d.runSpeed = 6.2f;
            d.attackRange = 16f;
            d.preferredRange = 8f;
            d.minRange = 3f;
            d.attackInterval = 0.9f;
            d.burst = 4;
            d.burstInterval = 0.08f;
            d.damage = 5.5f;
            d.spread = 4.5f;
            d.magazine = 32;
            d.reloadSeconds = 1.6f;
            d.retreatHealth = 0f;
            d.barkSpotted = "Tepeden geliyorum!";
            d.barkFlank = "Yanına iniyorum!";
        }, d =>
        {
            d.attackSound = JamKitAudioSetup.Cue("Atis_Taramali");
            d.reaction = 0.25f;
            d.aimLag = 0.1f;
            d.strafe = 1f;
        });

        foreach (EnemyData d in new[] { soldier, rusher, turret, exploder, dummy, assault, sniper, grenadier, shield, heavy, commander, leaper })
        {
            d.bashSound = JamKitAudioSetup.Cue("Dipcik");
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

        SoundCue whine = JamKitAudioSetup.Cue("Elektrik"), swoosh = JamKitAudioSetup.Cue("Bicak_Savur"), thud = JamKitAudioSetup.Cue("Dipcik");

        GameObject trooper = Dressed(BuildHumanoid(soldier, "Karakter", "Karakter_Ikincil", "Tufek", 1f), "CHR_AP_TaktikAsker", 1f);
        Add<AbilityDodge>(trooper, a => a.cooldown = 3.5f);
        SavePrefab("Enemy_Asker", trooper);

        GameObject ghost = Dressed(BuildHumanoid(rusher, "Tehlike", "Koyu", null, 0.9f), "CHR_AP_KorkuGolge", 0.9f);
        Renderer[] glints = EyeGlints(ghost.GetComponent<EnemyBody>(), 0.9f);
        Add<AbilityCloak>(ghost, a =>
        {
            a.cooldown = 0f;
            a.glints = glints;
            a.revealSound = whine;
        });
        SavePrefab("Enemy_Kosucu", ghost);

        SavePrefab("Enemy_Taret", BuildTurret(turret));

        // The exploder is a puppet too (it ragdolls and bursts apart), dressed as the explosive minion; "" = empty hands.
        GameObject fanatic = Dressed(BuildHumanoid(exploder, "Tehlike", "Vurgu", "", 0.85f), "CHR_AP_PatlayiciMinyon", 0.85f);
        GameObject vestLight = BombVest(fanatic.GetComponent<EnemyBody>(), 0.85f);
        Add<AbilityKamikaze>(fanatic, a =>
        {
            a.cooldown = 99f;
            a.beepSound = JamKitAudioSetup.Cue("Silah_Bos");
            a.blinker = vestLight;
        });
        SavePrefab("Enemy_Patlayan", fanatic);

        SavePrefab("Enemy_Manken", Dressed(BuildHumanoid(dummy, "Karakter", "Karakter_Ikincil", "Tufek", 1f), "CHR_AP_TaktikAsker", 1f));

        // A human breacher: its own model once the AssetPack has it, until then the trooper in a helmet and chest plate.
        string breacherLook = Pick("CHR_AP_KapiKirici", "CHR_AP_TaktikAsker");
        GameObject breacher = Dressed(BuildHumanoid(assault, "Koyu", "Tehlike", "Pompali", 1f), breacherLook, 1f);
        if (breacherLook != "CHR_AP_KapiKirici") BreacherGear(breacher.GetComponent<EnemyBody>(), 1f);
        Add<AbilityDash>(breacher, a =>
        {
            a.cooldown = 5f;
            a.windupSound = whine;
        });
        SavePrefab("Enemy_Hucumcu", breacher);

        GameObject marksman = Dressed(BuildHumanoid(sniper, "Karakter_Ikincil", "Vurgu", "Sniper", 0.97f), "CHR_AP_KeskinNisanci", 0.95f);
        Add<AbilityLeap>(marksman, a =>
        {
            a.mode = LeapMode.Away;
            a.cooldown = 7f;
            a.minRange = 0f;
            a.maxRange = 9f;
            a.leapLength = new Vector2(7f, 11f);
            a.score = 92f;
            a.leapSound = swoosh;
            a.bark = "Fazla yakın, çekiliyorum!";
        });
        SavePrefab("Enemy_KeskinNisanci", marksman);

        GameObject bomber = Dressed(BuildHumanoid(grenadier, "Karakter", "Tehlike", "Tabanca", 1f), "CHR_AP_TaktikAsker", 1f);
        GrenadeBelt(bomber.GetComponent<EnemyBody>(), 1f);
        BeltWeakPoint(bomber.GetComponent<EnemyBody>(), 1f);
        SavePrefab("Enemy_Bombaci", bomber);

        GameObject shielded = Dressed(BuildHumanoid(shield, "Karakter_Ikincil", "Koyu", "Tabanca", 1f, new Vector3(0.3f, 0.34f, 0.3f)), "CHR_AP_AgirZirhli", 1f);
        Shield(shielded.GetComponent<EnemyBody>(), 1f);
        Add<AbilityShieldCharge>(shielded, a =>
        {
            a.cooldown = 7f;
            a.chargeSound = whine;
            a.hitSound = thud;
        });
        SavePrefab("Enemy_Kalkanli", shielded);

        const float big = 1.18f;
        GameObject tank = Dressed(BuildHumanoid(heavy, "Koyu", "Metal", "Tufek", big, null, 1.3f), "CHR_AP_AgirZirhli", big);
        Armour(tank.GetComponent<EnemyBody>(), big);
        (Hitbox cooler, GameObject coolerGlow) = Cooler(tank.GetComponent<EnemyBody>(), big);
        Add<AbilityMinigun>(tank, a =>
        {
            a.cooldown = 2.5f;
            a.cooler = cooler;
            a.coolerGlow = coolerGlow;
            a.spinSound = whine;
            a.ventSound = whine;
        });
        SavePrefab("Enemy_Agir", tank);

        GameObject officer = Dressed(BuildHumanoid(commander, "Karakter", "Vurgu", "Tufek", 1.03f), Pick("CHR_AP_Komutan", "CHR_AP_TaktikAsker"), 1.03f);
        CommandGear(officer.GetComponent<EnemyBody>(), 1.03f);
        Add<AbilityCommandAura>(officer, null);
        SavePrefab("Enemy_Komutan", officer);

        GameObject jumper = Dressed(BuildHumanoid(leaper, "Karakter_Ikincil", "Vurgu", "Tufek", 0.95f, null, 0.8f), Pick("CHR_AP_Sicrayan", "CHR_AP_TaktikAsker"), 0.95f);
        JumpPack(jumper.GetComponent<EnemyBody>(), 0.95f);
        Add<AbilityLeap>(jumper, a =>
        {
            a.mode = LeapMode.Flank;
            a.cooldown = 4.5f;
            a.leapSound = swoosh;
        });
        SavePrefab("Enemy_Sicrayan", jumper);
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

    private static T Add<T>(GameObject root, System.Action<T> setup) where T : Component
    {
        var component = root.AddComponent<T>();
        setup?.Invoke(component);
        return component;
    }

    /// <summary>The grenadier's belt is a weak point: enough hits set its grenades off (him and anyone near).</summary>
    private static void BeltWeakPoint(EnemyBody puppet, float s)
    {
        Transform belt = new GameObject("Kemer_ZayifNokta").transform;
        belt.SetParent(puppet.spine, false);
        belt.localPosition = new Vector3(0f, 0.27f, 0.18f) * s;
        belt.localRotation = Quaternion.Euler(0f, 0f, 35f);
        belt.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.52f, 0.14f, 0.07f) * s;
        var hitbox = belt.gameObject.AddComponent<Hitbox>();
        hitbox.part = BodyPart.Torso;
        hitbox.multiplier = 1.2f;
        hitbox.weakPoint = true;
        var weak = belt.gameObject.AddComponent<ExplosiveWeakPoint>();
        weak.toughness = 20f;
        weak.damage = 100f;
        weak.radius = 5f;
        weak.sound = JamKitAudioSetup.Cue("Patlama");
    }

    /// <summary>
    /// The fanatic's explosive vest: red charges on the chest, a weak point (×2) that brings the blast sooner.
    /// Returns its little light, which the kamikaze ability blinks (slowly at rest, fast on a lit fuse).
    /// </summary>
    private static GameObject BombVest(EnemyBody puppet, float s)
    {
        Transform vest = new GameObject("Bomba_Yelegi").transform;
        vest.SetParent(puppet.spine, false);
        vest.localPosition = new Vector3(0f, 0.28f, 0.17f) * s;
        vest.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.42f, 0.34f, 0.07f) * s;
        var hitbox = vest.gameObject.AddComponent<Hitbox>();
        hitbox.part = BodyPart.Torso;
        hitbox.multiplier = 2f;
        hitbox.weakPoint = true;
        for (int i = 0; i < 3; i++)
            Part(vest, PrimitiveType.Cube, "Kalip_" + i, new Vector3(-0.13f + i * 0.13f, 0f, 0.02f) * s, new Vector3(0.1f, 0.16f, 0.06f) * s, Mat("Tehlike"), false);
        Part(vest, PrimitiveType.Cube, "Kablo", new Vector3(0f, 0.1f, 0.05f) * s, new Vector3(0.36f, 0.015f, 0.015f) * s, Mat("Vurgu"), false);
        GameObject bulb = Part(vest, PrimitiveType.Sphere, "Isik", new Vector3(0.13f, 0.12f, 0.06f) * s, Vector3.one * 0.05f * s, Mat("Vurgu"), false);
        bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = bulb.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 2.5f;
        light.intensity = 3f;
        light.color = new Color(1f, 0.3f, 0.15f);
        light.shadows = LightShadows.None;
        bulb.SetActive(false);
        return bulb;
    }

    /// <summary>The first AssetPack character that exists: a requested model, else its stand-in (the last one).</summary>
    private static string Pick(params string[] characters)
    {
        foreach (string c in characters)
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{CharacterFolder}/{c}.prefab") != null) return c;
        return characters[characters.Length - 1];
    }

    /// <summary>The stand-in breacher's helmet and chest plate: looks only (no armour), so it reads heavier than a trooper.</summary>
    private static void BreacherGear(EnemyBody puppet, float s)
    {
        Gear(puppet.spine, "Kirici_Yelek", new Vector3(0f, 0.3f, 0.02f) * s, new Vector3(0.46f, 0.48f, 0.36f) * s, "AP_EQP_ZirhGogus");
        Gear(puppet.head, "Kirici_Kask", new Vector3(0f, 0.17f, 0f) * s, new Vector3(0.33f, 0.3f, 0.34f) * s, "AP_EQP_ZirhKask");
    }

    /// <summary>A worn piece with no collider: the AssetPack look stretched to a box, or the plain box when the pack is missing.</summary>
    private static void Gear(Transform bone, string name, Vector3 center, Vector3 size, string art)
    {
        GameObject box = Part(bone, PrimitiveType.Cube, name, center, size, Mat("Metal"), false);
        GameObject look = KitArt.Look(box.transform, "Prefabs/08_Karakterler/" + art, 0f, false);
        if (look == null) return;
        KitArt.FitInto(look, box.transform);
        KitArt.HideBox(box);
    }

    /// <summary>
    /// The heavy's back cooler: a weak point (×2.5) that glows and takes far more while the minigun
    /// overheats. Returns the hitbox and the glow (off until it vents).
    /// </summary>
    private static (Hitbox, GameObject) Cooler(EnemyBody puppet, float s)
    {
        Transform cooler = new GameObject("Sogutucu").transform;
        cooler.SetParent(puppet.spine, false);
        cooler.localPosition = new Vector3(0f, 0.32f, -0.25f) * s;
        Vector3 size = new Vector3(0.38f, 0.42f, 0.16f) * s;
        cooler.gameObject.AddComponent<BoxCollider>().size = size;
        var hitbox = cooler.gameObject.AddComponent<Hitbox>();
        hitbox.part = BodyPart.Torso;
        hitbox.multiplier = 2.5f;
        hitbox.weakPoint = true;
        cooler.gameObject.AddComponent<Surface>().type = SurfaceType.Metal;
        Part(cooler, PrimitiveType.Cube, "Govde", Vector3.zero, size * 0.98f, Mat("Metal"), false);
        for (int i = 0; i < 3; i++)
            Part(cooler, PrimitiveType.Cube, "Kanat_" + i, new Vector3(0f, -0.12f + i * 0.12f, -0.085f) * s, new Vector3(0.34f, 0.03f, 0.02f) * s, Mat("Koyu"), false);
        GameObject glow = Part(cooler, PrimitiveType.Cube, "Sogutucu_Isik", new Vector3(0f, 0f, -0.095f) * s, new Vector3(0.3f, 0.34f, 0.02f) * s, Mat("Tehlike"), false);
        glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 3f;
        light.intensity = 4f;
        light.color = new Color(1f, 0.35f, 0.1f);
        light.shadows = LightShadows.None;
        glow.SetActive(false);
        return (hitbox, glow);
    }

    /// <summary>Two small red eye glints: all that stays visible of a cloaked enemy.</summary>
    private static Renderer[] EyeGlints(EnemyBody puppet, float s)
    {
        var glints = new Renderer[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject eye = Part(puppet.head, PrimitiveType.Sphere, "Goz_Parilti_" + i, new Vector3(i == 0 ? -0.05f : 0.05f, 0.16f, 0.15f) * s,
                Vector3.one * 0.035f * s, Mat("Tehlike"), false);
            glints[i] = eye.GetComponent<Renderer>();
            glints[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return glints;
    }

    /// <summary>The commander's radio pack and tall antenna, and a red armband: easy to pick out of a squad.</summary>
    private static void CommandGear(EnemyBody puppet, float s)
    {
        Part(puppet.spine, PrimitiveType.Cube, "Telsiz", new Vector3(0f, 0.3f, -0.2f) * s, new Vector3(0.26f, 0.32f, 0.1f) * s, Mat("Koyu"), false);
        Part(puppet.spine, PrimitiveType.Cylinder, "Anten", new Vector3(0.09f, 0.85f, -0.22f) * s, new Vector3(0.02f, 0.4f, 0.02f) * s, Mat("Koyu"), false);
        Part(puppet.spine, PrimitiveType.Sphere, "Anten_Ucu", new Vector3(0.09f, 1.26f, -0.22f) * s, Vector3.one * 0.06f * s, Mat("Vurgu"), false);
        Part(puppet.upperArmLeft, PrimitiveType.Cube, "Kol_Bandi", new Vector3(0f, -0.08f, 0f) * s, new Vector3(0.13f, 0.06f, 0.13f) * s, Mat("Tehlike"), false);
        Part(puppet.upperArmRight, PrimitiveType.Cube, "Kol_Bandi", new Vector3(0f, -0.08f, 0f) * s, new Vector3(0.13f, 0.06f, 0.13f) * s, Mat("Tehlike"), false);
    }

    /// <summary>
    /// The leaper's jump pack: a box with two nozzles (the leap's flame comes out there) and a bright stripe on
    /// the back, and two thruster tubes above the shoulders so it stands out from a trooper from the front too.
    /// </summary>
    private static void JumpPack(EnemyBody puppet, float s)
    {
        for (int i = 0; i < 2; i++)
        {
            GameObject tube = Part(puppet.spine, PrimitiveType.Cylinder, "Itici_Boru_" + i, new Vector3(i == 0 ? -0.23f : 0.23f, 0.62f, -0.2f) * s,
                new Vector3(0.13f, 0.28f, 0.13f) * s, Mat("Metal"), false);
            tube.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 16f : -16f);
            Part(tube.transform, PrimitiveType.Cylinder, "Ucu", new Vector3(0f, 0.92f, 0f), new Vector3(1.2f, 0.16f, 1.2f), Mat("Vurgu"), false);
            Part(tube.transform, PrimitiveType.Cylinder, "Bant", new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 0.1f, 1.1f), Mat("Tehlike"), false);
        }
        Part(puppet.spine, PrimitiveType.Cube, "Sirt_Itici", new Vector3(0f, 0.3f, -0.21f) * s, new Vector3(0.34f, 0.4f, 0.14f) * s, Mat("Metal"), false);
        for (int i = 0; i < 2; i++)
            Part(puppet.spine, PrimitiveType.Cylinder, "Nozul_" + i, new Vector3(i == 0 ? -0.1f : 0.1f, 0.06f, -0.23f) * s, new Vector3(0.08f, 0.06f, 0.08f) * s, Mat("Koyu"), false);
        Part(puppet.spine, PrimitiveType.Cube, "Serit", new Vector3(0f, 0.42f, -0.285f) * s, new Vector3(0.35f, 0.05f, 0.01f) * s, Mat("Vurgu"), false);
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
