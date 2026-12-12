using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The kit's weapons: pistol, magnum, shotgun, assault rifle, sniper rifle, rocket launcher and the
/// knife. Creates the assets and the extra AssetPack weapon prefabs, and holds the tuned defaults
/// ("Silah ayarlarını varsayılana döndür" re-applies them). Every number is in the WeaponData asset.
/// </summary>
public static class JamKitWeaponAssets
{
    public const string Folder = "Assets/_JamKit/Weapons";
    public const string ModelFolder = "Assets/_JamKit/AssetPack/Models/04_DisMekan_Silah";
    public const string ModelPrefabFolder = "Assets/_JamKit/AssetPack/Prefabs/04_DisMekan_Silah";
    public const string MaterialFolder = "Assets/_JamKit/AssetPack/Materials";
    public const string BarrelPath = "Assets/_JamKit/Prefabs/Props/Prop_PatlayanVaril.prefab";

    public static readonly string[] All = { "WPN_Tabanca", "WPN_Magnum", "WPN_Pompali", "WPN_Taramali", "WPN_Sniper", "WPN_Roketatar", "WPN_Bicak" };

    public static WeaponData Get(string name) => AssetDatabase.LoadAssetAtPath<WeaponData>($"{Folder}/{name}.asset");
    public static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelPrefabFolder}/AP_WPN_{name}.prefab");

    [MenuItem("Tools/Hadebameyi/Kurulum/Başlangıç silahlarını kur")]
    public static void CreateStarterWeapons()
    {
        JamKitEditorUtil.EnsureFolder(Folder);
        BuildExtraModels();
        // The assault rifle used to be WPN_Tufek: renaming keeps its GUID, so scene references survive.
        if (Get("WPN_Tufek") != null && Get("WPN_Taramali") == null) AssetDatabase.RenameAsset($"{Folder}/WPN_Tufek.asset", "WPN_Taramali");
        foreach (string name in All)
        {
            WeaponData w = Get(name);
            bool created = w == null;
            if (created)
            {
                w = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(w, $"{Folder}/{name}.asset");
            }
            // Model, positions and sounds always follow the kit; numbers only on new assets (the team's tuning stays).
            ApplyLook(w, name);
            if (created) ApplyTuning(w, name);
            EditorUtility.SetDirty(w);
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Hadebameyi/Kurulum/Silah ayarlarını varsayılana döndür")]
    public static void ResetTuning()
    {
        if (!EditorUtility.DisplayDialog("Silah ayarları", "Kitteki bütün silahların sayıları (hasar, tepme, yayılma...) varsayılana dönsün mü?", "Döndür", "Vazgeç"))
            return;
        ResetTuningSilently();
    }

    /// <summary>Re-applies the tuned defaults to every kit weapon without asking (setup, tests).</summary>
    public static void ResetTuningSilently()
    {
        CreateStarterWeapons();
        foreach (string name in All)
        {
            WeaponData w = Get(name);
            if (w == null) continue;
            ApplyTuning(w, name);
            EditorUtility.SetDirty(w);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Is this one of the kit's own weapons (with tuned defaults to go back to)?</summary>
    public static bool IsKitWeapon(WeaponData w) => w != null && System.Array.IndexOf(All, w.name) >= 0;

    /// <summary>Puts one kit weapon's numbers back to the tuned defaults (model and sounds stay).</summary>
    public static void ResetTuning(WeaponData w)
    {
        if (!IsKitWeapon(w)) return;
        Undo.RecordObject(w, "Silahı varsayılana döndür");
        ApplyTuning(w, w.name);
        EditorUtility.SetDirty(w);
    }

    // ---- Look: model, positions, colours, sounds ----

    private static void ApplyLook(WeaponData w, string name)
    {
        Palette palette = Palette.Active;
        if (palette != null)
        {
            w.bodyColor = palette.Has("Koyu") ? palette.Get("Koyu") : w.bodyColor;
            w.accentColor = palette.Has("Metal") ? palette.Get("Metal") : w.accentColor;
            w.tracerColor = palette.uiAccent;
        }
        // A model the team dropped in (outside the kit) keeps its own model and points.
        bool teamModel = w.model != null && !AssetDatabase.GetAssetPath(w.model).StartsWith("Assets/_JamKit/");
        var team = (w.displayName, w.model, w.hipPosition, w.aimPosition, w.muzzlePoint, w.ejectPoint);
        w.emptySound = JamKitAudioSetup.Cue("Silah_Bos");
        w.reloadSound = JamKitAudioSetup.Cue("Sarjor_Cikar") ?? JamKitAudioSetup.Cue("Silah_Doldur");
        w.reloadInsertSound = JamKitAudioSetup.Cue("Sarjor_Tak");
        w.readySound = JamKitAudioSetup.Cue("Silah_Hazir");
        // Switching weapons gets a short click, not the reload's bolt rack (some ready sounds are long).
        w.equipSound = name == "WPN_Bicak" ? null : JamKitAudioSetup.Cue("Silah_Hazir");
        // Crosshair glyphs from the AssetPack UI set: a dot for handguns, a spread ring for the shotgun.
        w.crosshairGlyph = null;
        w.glyphFollowsSpread = false;
        string glyph = name == "WPN_Tabanca" || name == "WPN_Magnum" ? "Nokta" : name == "WPN_Pompali" ? "Pompali"
            : name == "WPN_Roketatar" ? "Roket" : name == "WPN_Sniper" ? "Keskin" : null;
        if (glyph != null) w.crosshairGlyph = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_JamKit/AssetPack/UI/UI_Nisangah_{glyph}.png");
        w.glyphFollowsSpread = name == "WPN_Pompali";
        // HUD icon beside the ammo count, and the rocket's flying model (AssetPack).
        string icon = name == "WPN_Taramali" ? "Tufek" : name.Substring("WPN_".Length);
        w.hudIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_JamKit/AssetPack/UI/UI_Ikon_{icon}.png");
        // A team rocket model (outside the kit) stays, like a team weapon model.
        bool teamProjectile = w.projectileModel != null && !AssetDatabase.GetAssetPath(w.projectileModel).StartsWith("Assets/_JamKit/");
        if (!teamProjectile)
            w.projectileModel = name == "WPN_Roketatar" ? AssetDatabase.LoadAssetAtPath<GameObject>(KitArt.Pack + "Prefabs/14_Oynanis_Poligon/AP_EQP_Roket.prefab") : null;
        switch (name)
        {
            case "WPN_Tabanca":
                w.displayName = "Tabanca";
                w.model = Model("Tabanca");
                w.hipPosition = new Vector3(0.16f, -0.17f, 0.42f);
                w.aimPosition = new Vector3(0f, -0.097f, 0.4f);
                w.muzzlePoint = new Vector3(0f, 0.067f, 0.205f);
                w.ejectPoint = new Vector3(0.025f, 0.08f, 0.06f);
                w.fireSound = JamKitAudioSetup.Cue("Atis_Tabanca");
                RecordedReload(w, "Tabanca");
                break;
            case "WPN_Magnum":
                w.displayName = "Magnum";
                w.model = Model("Magnum");
                w.hipPosition = new Vector3(0.16f, -0.17f, 0.42f);
                w.aimPosition = new Vector3(0f, -0.09f, 0.4f);
                w.muzzlePoint = new Vector3(0f, 0.055f, 0.265f);
                w.fireSound = JamKitAudioSetup.Cue("Atis_Magnum");
                break;
            case "WPN_Pompali":
                w.displayName = "Pompalı";
                w.model = Model("Pompali");
                w.hipPosition = new Vector3(0.17f, -0.2f, 0.27f);
                w.aimPosition = new Vector3(0f, -0.108f, 0.32f);
                w.muzzlePoint = new Vector3(0f, 0.078f, 0.7f);
                w.ejectPoint = new Vector3(0.035f, 0.08f, 0.05f);
                w.fireSound = JamKitAudioSetup.Cue("Atis_Pompali");
                w.actionSound = JamKitAudioSetup.Cue("Pompa");
                w.reloadSound = null;
                w.reloadInsertSound = JamKitAudioSetup.Cue("Fisek_Sur");
                w.readySound = JamKitAudioSetup.Cue("Pompa");
                break;
            case "WPN_Taramali":
                w.displayName = "Taramalı";
                w.model = Model("Tufek");
                w.hipPosition = new Vector3(0.17f, -0.2f, 0.28f);
                w.aimPosition = new Vector3(0f, -0.19f, 0.24f);
                w.muzzlePoint = new Vector3(0f, 0.062f, 0.7f);
                w.ejectPoint = new Vector3(0.03f, 0.07f, 0.1f);
                w.fireSound = JamKitAudioSetup.Cue("Atis_Taramali");
                RecordedReload(w, "Taramali");
                break;
            case "WPN_Sniper":
                w.displayName = "Keskin Nişancı";
                w.model = Model("Sniper");
                w.hipPosition = new Vector3(0.16f, -0.2f, 0.22f);
                w.aimPosition = new Vector3(0f, -0.148f, 0.1f);
                w.muzzlePoint = new Vector3(0f, 0.056f, 1.11f);
                w.ejectPoint = new Vector3(0.04f, 0.07f, 0f);
                w.fireSound = JamKitAudioSetup.Cue("Atis_Sniper");
                w.actionSound = JamKitAudioSetup.Cue("Surgu");
                w.readySound = JamKitAudioSetup.Cue("Surgu");
                break;
            case "WPN_Roketatar":
                w.displayName = "Roketatar";
                w.model = Model("Roketatar");
                w.hipPosition = new Vector3(0.2f, -0.22f, 0.22f);
                w.aimPosition = new Vector3(0f, -0.225f, 0.3f);
                w.muzzlePoint = new Vector3(0f, 0.125f, 0.74f);
                w.fireSound = JamKitAudioSetup.Cue("Roket_Ates") ?? JamKitAudioSetup.Cue("Silah_Ates");
                w.explosionSound = JamKitAudioSetup.Cue("Patlama") ?? JamKitAudioSetup.Cue("Silah_Ates");
                if (palette != null && palette.Has("Tehlike")) w.tracerColor = palette.Get("Tehlike");
                break;
            case "WPN_Bicak":
                w.displayName = "Bıçak";
                w.model = Model("Bicak");
                w.melee = true;
                w.swingSound = JamKitAudioSetup.Cue("Bicak_Savur");
                w.meleeHitSound = JamKitAudioSetup.Cue("Bicak_Saplama");
                w.fireSound = null;
                break;
        }
        if (teamModel) (w.displayName, w.model, w.hipPosition, w.aimPosition, w.muzzlePoint, w.ejectPoint) = team;
    }

    /// <summary>
    /// A recorded reload from the sound team (Cue_Doldur_X) already holds both mag clicks, so it
    /// replaces the kit's two-part placeholder; an optional Cue_Surgu_X racks the bolt after an empty reload.
    /// </summary>
    private static void RecordedReload(WeaponData w, string weapon)
    {
        SoundCue reload = JamKitAudioSetup.Cue("Doldur_" + weapon);
        if (reload == null) return;
        w.reloadSound = reload;
        w.reloadInsertSound = null;
        w.readySound = JamKitAudioSetup.Cue("Surgu_" + weapon) ?? w.readySound;
    }

    // ---- Tuning: how each weapon feels ----

    private static void ApplyTuning(WeaponData w, string name)
    {
        // Shared defaults first, then each weapon's character.
        w.melee = name == "WPN_Bicak";
        w.pellets = 1;
        w.projectile = name == "WPN_Roketatar";
        w.action = WeaponAction.None;
        w.reloadStyle = ReloadStyle.Magazine;
        w.scoped = false;
        w.headshotMultiplier = 1f;
        w.penetration = 0;
        w.penetrationDamage = 0.6f;
        w.penetrationDepth = 0.2f;
        w.recoilPattern = AnimationCurve.Linear(0f, 0f, 1f, 0f);
        w.firstShotRecoil = 1f;
        w.fovPunch = 0f;
        w.hitStop = 0f;
        w.shellEject = true;
        w.tracerEvery = 1;
        w.tracerLife = 0.05f;
        w.moveSpread = 1.7f;
        w.crouchSpread = 0.75f;
        w.airSpread = 2.2f;
        w.infiniteAmmo = false;
        switch (name)
        {
            case "WPN_Tabanca":
                Fire(w, FireMode.Semi, 7f, 28f, 120f, 25f, 45f, 0.6f, 2.5f);
                w.headshotMultiplier = 1.25f;
                Spread(w, 1.4f, 0.2f, 0.7f, 3f, 8f);
                Recoil(w, 1.6f, 0.5f, 0.7f, 0.8f, 14f, 2.5f);
                Aim(w, -12f, 0.8f, 0.12f);
                Ammo(w, 12, 60, 120, 1.25f, 0.3f);
                Feel(w, 0.05f, 10f, 0.05f, 0f, 0.04f, 0.8f, 14f, 0.25f, 0.15f);
                w.tracerEvery = 2;
                break;
            case "WPN_Magnum":
                Fire(w, FireMode.Semi, 2.2f, 80f, 120f, 25f, 60f, 0.75f, 6f);
                w.headshotMultiplier = 1.4f;
                Pierce(w, 1, 0.7f, 0.25f);
                Spread(w, 1.8f, 0.12f, 2.5f, 4f, 5f);
                Recoil(w, 6.5f, 1.2f, 0.8f, 0.55f, 12f, 7f);
                w.fovPunch = 3f;
                Aim(w, -15f, 0.7f, 0.16f);
                Ammo(w, 6, 24, 36, 2.3f, 0f);
                Feel(w, 0.12f, 28f, 0.28f, 0.03f, 0.08f, 1.6f, 22f, 1f, 0.75f);
                w.shellEject = false;
                w.tracerLife = 0.06f;
                break;
            case "WPN_Pompali":
                Fire(w, FireMode.Semi, 1.6f, 15f, 45f, 6f, 20f, 0.25f, 9f);
                w.pellets = 9;
                w.action = WeaponAction.Pump;
                w.actionSeconds = 0.55f;
                Spread(w, 5.5f, 3.8f, 0.5f, 2f, 5f);
                w.moveSpread = 1.3f;
                Recoil(w, 5f, 1.4f, 0.85f, 0.5f, 10f, 6f);
                w.fovPunch = 2.5f;
                Aim(w, -10f, 0.75f, 0.18f);
                Ammo(w, 6, 24, 36, 0.35f, 0.5f);
                w.reloadStyle = ReloadStyle.OneByOne;
                w.reloadRoundSeconds = 0.48f;
                Feel(w, 0.14f, 22f, 0.35f, 0.02f, 0.07f, 1.8f, 22f, 0.85f, 0.95f);
                break;
            case "WPN_Taramali":
                Fire(w, FireMode.Auto, 11f, 21f, 100f, 30f, 70f, 0.65f, 2.5f);
                w.headshotMultiplier = 1.25f;
                Pierce(w, 1, 0.5f, 0.12f);
                Spread(w, 2.6f, 0.35f, 0.32f, 3.2f, 7f);
                w.moveSpread = 1.8f;
                Recoil(w, 0.45f, 0.25f, 0.35f, 0.75f, 12f, 0.8f);
                w.firstShotRecoil = 1.2f;
                // Climbs right for the first third, swings left, then wanders back.
                w.recoilPattern = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 0.4f), new Keyframe(0.35f, 0.9f),
                    new Keyframe(0.55f, -0.6f), new Keyframe(0.8f, -1f), new Keyframe(1f, 0.5f));
                Aim(w, -20f, 0.65f, 0.2f);
                Ammo(w, 30, 120, 240, 2.1f, 0.4f);
                Feel(w, 0.045f, 5f, 0.05f, 0f, 0.04f, 1f, 18f, 0.18f, 0.3f);
                w.tracerEvery = 2;
                break;
            case "WPN_Sniper":
                Fire(w, FireMode.Semi, 0.9f, 140f, 200f, 80f, 150f, 0.9f, 10f);
                w.headshotMultiplier = 1.6f;
                Pierce(w, 2, 0.75f, 0.5f);
                w.action = WeaponAction.Bolt;
                w.actionSeconds = 1f;
                Spread(w, 7f, 0f, 6f, 8f, 6f);
                Recoil(w, 4.5f, 1f, 0.9f, 0.4f, 6f, 5f);
                Aim(w, -20f, 0.5f, 0.28f);
                w.scoped = true;
                w.scopeFov = -55f;
                w.scopeSway = 0.7f;
                w.holdBreathSeconds = 3.5f;
                Ammo(w, 5, 20, 30, 2.8f, 0.6f);
                Feel(w, 0.16f, 18f, 0.25f, 0.04f, 0.12f, 1.4f, 30f, 1f, 1f);
                w.tracerLife = 0.9f;
                break;
            case "WPN_Roketatar":
                Fire(w, FireMode.Semi, 0.9f, 110f, 120f, 200f, 200f, 1f, 12f);
                w.projectileSpeed = 26f;
                w.projectileGravity = 0f;
                w.explosionRadius = 4.5f;
                w.projectileSize = 0.16f;
                Spread(w, 1.5f, 0.3f, 0f, 0f, 5f);
                Recoil(w, 5f, 0.6f, 0.9f, 0.5f, 8f, 4f);
                w.fovPunch = 2f;
                Aim(w, -12f, 0.6f, 0.25f);
                Ammo(w, 1, 5, 10, 1.7f, 0f);
                Feel(w, 0.2f, 12f, 0.3f, 0f, 0.06f, 2f, 30f, 1f, 1f);
                w.shellEject = false;
                w.tracerEvery = 0;
                break;
            case "WPN_Bicak":
                w.damage = 0f;
                w.meleeDamage = 55f;
                w.meleeHeavyDamage = 130f;
                w.meleeRange = 2.1f;
                w.meleeRadius = 0.35f;
                w.meleeCooldown = 0.42f;
                w.heavyChargeSeconds = 0.35f;
                w.backstabMultiplier = 10f;
                w.lunge = 3.5f;
                w.stagger = 0.6f;
                w.gore = 0.5f;
                w.infiniteAmmo = true;
                break;
        }
    }

    private static void Fire(WeaponData w, FireMode mode, float rate, float damage, float range, float falloffStart, float falloffEnd, float falloffMin, float force)
    {
        w.mode = mode;
        w.shotsPerSecond = rate;
        w.damage = damage;
        w.range = range;
        w.falloffStart = falloffStart;
        w.falloffEnd = falloffEnd;
        w.falloffMinimum = falloffMin;
        w.force = force;
    }

    private static void Pierce(WeaponData w, int count, float damageLeft, float depth)
    {
        w.penetration = count;
        w.penetrationDamage = damageLeft;
        w.penetrationDepth = depth;
    }

    private static void Spread(WeaponData w, float hip, float aim, float perShot, float maxBloom, float recovery)
    {
        w.hipSpread = hip;
        w.aimSpread = aim;
        w.spreadPerShot = perShot;
        w.maxBloom = maxBloom;
        w.bloomRecovery = recovery;
    }

    private static void Recoil(WeaponData w, float up, float side, float aimMultiplier, float recovery, float returnSpeed, float punch)
    {
        w.recoilUp = up;
        w.recoilSide = side;
        w.aimRecoil = aimMultiplier;
        w.recoilRecovery = recovery;
        w.recoilReturnSpeed = returnSpeed;
        w.viewPunch = punch;
    }

    private static void Aim(WeaponData w, float fov, float moveMultiplier, float seconds)
    {
        w.aimFov = fov;
        w.aimMoveMultiplier = moveMultiplier;
        w.aimSeconds = seconds;
    }

    private static void Ammo(WeaponData w, int magazine, int reserve, int maxReserve, float reload, float emptyExtra)
    {
        w.magazine = magazine;
        w.startReserve = reserve;
        w.maxReserve = maxReserve;
        w.reloadSeconds = reload;
        w.emptyReloadExtra = emptyExtra;
    }

    private static void Feel(WeaponData w, float kickBack, float kickRotation, float shake, float hitStop, float killHitStop, float flash, float noise, float stagger, float gore)
    {
        w.kickBack = kickBack;
        w.kickRotation = kickRotation;
        w.shake = shake;
        w.hitStop = hitStop;
        w.killHitStop = killHitStop;
        w.flashScale = flash;
        w.noiseRadius = noise;
        w.stagger = stagger;
        w.gore = gore;
    }

    // ---- Extra AssetPack weapon models ----

    /// <summary>Turns the Pack 6 FBX models (magnum, sniper, knife) into AP_WPN_* prefabs with the AssetPack palette materials.</summary>
    public static void BuildExtraModels()
    {
        JamKitEditorUtil.EnsureFolder(ModelPrefabFolder);
        foreach (string name in new[] { "Magnum", "Sniper", "Bicak" })
        {
            string fbx = $"{ModelFolder}/SM_WPN_{name}.fbx";
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer == null) continue;
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription
                || importer.materialLocation != ModelImporterMaterialLocation.InPrefab || importer.importCameras || importer.importLights || importer.importAnimation)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.importCameras = importer.importLights = importer.importAnimation = false;
                importer.meshCompression = ModelImporterMeshCompression.Low;
                importer.SaveAndReimport();
            }
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().FirstOrDefault();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var sourceRenderer = source != null ? source.GetComponentInChildren<MeshRenderer>() : null;
            if (mesh == null || sourceRenderer == null) continue;
            var materials = sourceRenderer.sharedMaterials.Select(m =>
            {
                string role = m != null ? m.name.Replace("Mat_", "") : "Koyu";
                var palette = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/M_AP_{role}.mat");
                return palette != null ? palette : m;
            }).ToArray();
            var root = new GameObject("AP_WPN_" + name);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = materials;
                root.AddComponent<Surface>().type = SurfaceType.Metal;
                var box = root.AddComponent<BoxCollider>();
                box.center = mesh.bounds.center;
                box.size = mesh.bounds.size;
                PrefabUtility.SaveAsPrefabAsset(root, $"{ModelPrefabFolder}/AP_WPN_{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }

    // ---- Explosive barrel ----

    /// <summary>Explosive barrel prefab: palette danger colour with a dark band, Health 30.</summary>
    [MenuItem("Tools/Hadebameyi/Kurulum/Patlayan varil prefab'ını kur")]
    public static void BuildBarrel()
    {
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Prefabs/Props");
        var root = new GameObject("Prop_PatlayanVaril");
        try
        {
            Palette palette = Palette.Active;
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Govde";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "Serit";
            band.transform.SetParent(root.transform, false);
            band.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            band.transform.localScale = new Vector3(0.62f, 0.06f, 0.62f);
            Object.DestroyImmediate(band.GetComponent<Collider>());
            if (palette != null)
            {
                body.GetComponent<Renderer>().sharedMaterial = PaletteTools.MaterialFor(palette, "Tehlike");
                band.GetComponent<Renderer>().sharedMaterial = PaletteTools.MaterialFor(palette, "Koyu");
            }
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.45f, 0f);
            collider.height = 0.9f;
            collider.radius = 0.3f;
            root.AddComponent<Health>().maximum = 30f;
            var explosive = root.AddComponent<ExplosiveProp>();
            explosive.sound = JamKitAudioSetup.Cue("Patlama") ?? JamKitAudioSetup.Cue("Silah_Ates");
            PrefabUtility.SaveAsPrefabAsset(root, BarrelPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
