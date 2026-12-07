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
        EnemyData dummy = Data("ENM_Manken", d =>
        {
            d.displayName = "Manken asker";
            d.passive = true;
            d.hearing = 0f;
            d.useCover = false;
            d.canFlank = false;
            d.barkSpotted = "";
            d.barkLost = "";
        });
        foreach (EnemyData d in new[] { soldier, rusher, turret, exploder, dummy })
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
        SavePrefab("Enemy_Manken", BuildHumanoid(dummy, "Karakter", "Karakter_Ikincil", true, 1f));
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

    /// <summary>
    /// A jointed puppet (EnemyBody): hips, torso, head, two-part arms and legs. Every bone has a box or
    /// sphere collider, a kinematic rigidbody, a character joint for the ragdoll and a hitbox
    /// (head ×2 weak point, torso ×1, limbs ×0.75).
    /// </summary>
    private static GameObject BuildHumanoid(EnemyData data, string bodyRole, string accentRole, bool gun, float s)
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

        if (gun)
        {
            // The AssetPack rifle held at the chest; it follows the torso's aim and drops on death.
            Transform weapon = new GameObject("Silah").transform;
            weapon.SetParent(spine, false);
            weapon.localPosition = new Vector3(0.1f, 0.34f, 0.26f) * s;
            GameObject model = JamKitWeaponAssets.Model("Tufek");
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
            brain.muzzle.localPosition = new Vector3(0f, 0.062f, 0.72f);
        }
        else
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
