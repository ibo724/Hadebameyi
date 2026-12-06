using UnityEditor;
using UnityEngine;

/// <summary>Creates the starter weapon assets (pistol, rifle, shotgun, rocket launcher) with placeholder sounds.</summary>
public static class JamKitWeaponAssets
{
    public const string Folder = "Assets/_JamKit/Weapons";

    public static WeaponData Get(string name) => AssetDatabase.LoadAssetAtPath<WeaponData>($"{Folder}/{name}.asset");

    [MenuItem("Tools/Hadebameyi/Kurulum/Başlangıç silahlarını kur")]
    public static void CreateStarterWeapons()
    {
        JamKitEditorUtil.EnsureFolder(Folder);
        Make("WPN_Tabanca", "Tabanca", FireMode.Semi, 6f, 25f, 1, 1.2f, 0.2f, 12, 48, 96, 1.2f, 1.6f, 0.3f, new Vector2(0.22f, 0.08f), 0.05f);
        Make("WPN_Tufek", "Tüfek", FireMode.Auto, 9f, 18f, 1, 2.8f, 0.5f, 30, 90, 180, 1.9f, 0.7f, 0.35f, new Vector2(0.45f, 0.25f), 0.05f);
        Make("WPN_Pompali", "Pompalı", FireMode.Semi, 1.3f, 11f, 8, 6f, 4f, 6, 24, 48, 2.4f, 3.5f, 0.8f, new Vector2(0.5f, 0.3f), 0.18f);
        WeaponData rocket = Make("WPN_Roketatar", "Roketatar", FireMode.Semi, 0.9f, 110f, 1, 1.5f, 0.3f, 1, 5, 10, 1.7f, 5f, 0.6f, new Vector2(0.7f, 0.4f), 0.3f);
        if (rocket != null)
        {
            rocket.projectile = true;
            rocket.projectileSpeed = 26f;
            rocket.projectileGravity = 0f;
            rocket.explosionRadius = 4.5f;
            rocket.projectileSize = 0.16f;
            rocket.force = 12f;
            rocket.fireSound = JamKitAudioSetup.Cue("Roket_Ates") ?? rocket.fireSound;
            rocket.explosionSound = JamKitAudioSetup.Cue("Patlama") ?? JamKitAudioSetup.Cue("Silah_Ates");
            Palette palette = Palette.Active;
            if (palette != null && palette.Has("Tehlike")) rocket.tracerColor = palette.Get("Tehlike");
            EditorUtility.SetDirty(rocket);
        }
        AssetDatabase.SaveAssets();
    }

    public const string BarrelPath = "Assets/_JamKit/Prefabs/Props/Prop_PatlayanVaril.prefab";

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

    /// <summary>Creates the asset if missing and returns it; returns null when it already existed (left untouched).</summary>
    private static WeaponData Make(string file, string name, FireMode mode, float rate, float damage, int pellets, float hip, float aim,
        int magazine, int reserve, int maxReserve, float reload, float recoilUp, float recoilSide, Vector2 size, float shake)
    {
        string path = $"{Folder}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<WeaponData>(path) != null) return null;
        var w = ScriptableObject.CreateInstance<WeaponData>();
        w.displayName = name;
        w.mode = mode;
        w.shotsPerSecond = rate;
        w.damage = damage;
        w.pellets = pellets;
        w.hipSpread = hip;
        w.aimSpread = aim;
        w.magazine = magazine;
        w.startReserve = reserve;
        w.maxReserve = maxReserve;
        w.reloadSeconds = reload;
        w.recoilUp = recoilUp;
        w.recoilSide = recoilSide;
        w.modelSize = size;
        w.shake = shake;
        w.force = pellets > 1 ? 1.5f : 2f;
        w.fireSound = JamKitAudioSetup.Cue("Silah_Ates");
        w.emptySound = JamKitAudioSetup.Cue("Silah_Bos");
        w.reloadSound = JamKitAudioSetup.Cue("Silah_Doldur");
        w.readySound = JamKitAudioSetup.Cue("Silah_Hazir");
        Palette palette = Palette.Active;
        if (palette != null)
        {
            w.bodyColor = palette.Has("Koyu") ? palette.Get("Koyu") : w.bodyColor;
            w.accentColor = palette.Has("Metal") ? palette.Get("Metal") : w.accentColor;
            w.tracerColor = palette.uiAccent;
        }
        AssetDatabase.CreateAsset(w, path);
        return w;
    }
}
