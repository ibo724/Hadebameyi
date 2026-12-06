using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Creates the starter enemy data (soldier, rusher, turret, exploder) and bakes their prefabs from
/// palette-coloured primitives: a readable silhouette per type, head hitbox ×2, bark label.
/// </summary>
public static class JamKitEnemyAssets
{
    public const string DataFolder = "Assets/_JamKit/Enemies";
    public const string PrefabFolder = "Assets/_JamKit/Prefabs/Enemies";

    public static EnemyBrain Prefab(string name) => AssetDatabase.LoadAssetAtPath<EnemyBrain>($"{PrefabFolder}/{name}.prefab");

    [MenuItem("Tools/Hadebameyi/Kurulum/Düşman prefab'larını yeniden kur")]
    public static void Build()
    {
        JamKitEditorUtil.EnsureFolder(DataFolder);
        JamKitEditorUtil.EnsureFolder(PrefabFolder);
        EnemyData soldier = Data("ENM_Asker", d =>
        {
            d.displayName = "Asker";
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
        });
        foreach (EnemyData d in new[] { soldier, rusher, turret, exploder })
        {
            d.alertSound = JamKitAudioSetup.Cue("Dusman_Uyari");
            d.attackSound = JamKitAudioSetup.Cue("Silah_Ates");
            d.hurtSound = JamKitAudioSetup.Cue("Isabet");
            EditorUtility.SetDirty(d);
        }

        SavePrefab("Enemy_Asker", BuildHumanoid(soldier, "Karakter", "Karakter_Ikincil", true, 1f));
        SavePrefab("Enemy_Kosucu", BuildHumanoid(rusher, "Tehlike", "Koyu", false, 0.9f));
        SavePrefab("Enemy_Taret", BuildTurret(turret));
        SavePrefab("Enemy_Patlayan", BuildExploder(exploder));
        AssetDatabase.SaveAssets();
    }

    private static EnemyData Data(string file, System.Action<EnemyData> setup)
    {
        string path = $"{DataFolder}/{file}.asset";
        var d = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (d != null) return d;
        d = ScriptableObject.CreateInstance<EnemyData>();
        setup(d);
        AssetDatabase.CreateAsset(d, path);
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

    private static GameObject BuildHumanoid(EnemyData data, string bodyRole, string accentRole, bool gun, float scale)
    {
        GameObject root = Root("Enemy", data, true, out EnemyBrain brain);
        var body = root.AddComponent<CapsuleCollider>();
        body.center = new Vector3(0f, 0.85f, 0f);
        body.height = 1.5f;
        body.radius = 0.32f;
        Transform visual = new GameObject("Gorsel").transform;
        visual.SetParent(root.transform, false);
        brain.visual = visual;
        Part(visual, PrimitiveType.Capsule, "Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 0.75f, 0.42f) * scale, Mat(bodyRole), false);
        Part(visual, PrimitiveType.Cube, "Kemer", new Vector3(0f, 0.72f, 0f), new Vector3(0.62f, 0.12f, 0.45f) * scale, Mat(accentRole), false);
        GameObject head = Part(visual, PrimitiveType.Sphere, "Kafa", new Vector3(0f, 1.58f, 0f), Vector3.one * 0.34f * scale, Mat(accentRole), true);
        var headBox = head.AddComponent<Hitbox>();
        headBox.multiplier = 2f;
        headBox.weakPoint = true;
        Part(visual, PrimitiveType.Cube, "Vizor", new Vector3(0f, 1.6f, 0.15f), new Vector3(0.26f, 0.07f, 0.06f) * scale, Mat("Vurgu"), false);
        brain.eye = new GameObject("Goz").transform;
        brain.eye.SetParent(visual, false);
        brain.eye.localPosition = new Vector3(0f, 1.58f, 0.2f);
        if (gun)
        {
            Part(visual, PrimitiveType.Cube, "Silah", new Vector3(0.22f, 1.12f, 0.35f), new Vector3(0.07f, 0.1f, 0.55f), Mat("Koyu"), false);
            brain.muzzle = new GameObject("Namlu").transform;
            brain.muzzle.SetParent(visual, false);
            brain.muzzle.localPosition = new Vector3(0.22f, 1.14f, 0.66f);
        }
        else
        {
            Part(visual, PrimitiveType.Cube, "Kol_Sol", new Vector3(-0.38f, 1.0f, 0.25f), new Vector3(0.12f, 0.12f, 0.6f) * scale, Mat(bodyRole), false);
            Part(visual, PrimitiveType.Cube, "Kol_Sag", new Vector3(0.38f, 1.0f, 0.25f), new Vector3(0.12f, 0.12f, 0.6f) * scale, Mat(bodyRole), false);
        }
        brain.barkLabel = Label(root.transform, 2.15f);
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
        return root;
    }

    private static GameObject BuildExploder(EnemyData data)
    {
        GameObject root = Root("Enemy", data, true, out EnemyBrain brain);
        var body = root.AddComponent<SphereCollider>();
        body.center = new Vector3(0f, 0.6f, 0f);
        body.radius = 0.45f;
        Transform visual = new GameObject("Gorsel").transform;
        visual.SetParent(root.transform, false);
        brain.visual = visual;
        Part(visual, PrimitiveType.Sphere, "Govde", new Vector3(0f, 0.6f, 0f), Vector3.one * 0.9f, Mat("Tehlike"), false);
        Part(visual, PrimitiveType.Sphere, "Cekirdek", new Vector3(0f, 0.65f, 0.32f), Vector3.one * 0.35f, Mat("Vurgu"), false);
        brain.eye = new GameObject("Goz").transform;
        brain.eye.SetParent(visual, false);
        brain.eye.localPosition = new Vector3(0f, 0.9f, 0.3f);
        brain.barkLabel = Label(root.transform, 1.6f);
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
