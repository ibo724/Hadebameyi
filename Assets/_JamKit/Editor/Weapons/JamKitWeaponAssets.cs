using UnityEditor;
using UnityEngine;

/// <summary>Creates the starter weapon assets (pistol, rifle, shotgun) with placeholder sounds.</summary>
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
        AssetDatabase.SaveAssets();
    }

    private static void Make(string file, string name, FireMode mode, float rate, float damage, int pellets, float hip, float aim,
        int magazine, int reserve, int maxReserve, float reload, float recoilUp, float recoilSide, Vector2 size, float shake)
    {
        string path = $"{Folder}/{file}.asset";
        if (AssetDatabase.LoadAssetAtPath<WeaponData>(path) != null) return;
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
    }
}
