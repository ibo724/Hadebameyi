using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds Assets/_JamKit/LevelKutuphanesi: every piece a level can use (floor tiles, walls, stairs,
/// cover, doors, traps, signs, enemies and gameplay volumes) in numbered folders, so the Project
/// window shows the whole set in one place. AssetPack pieces and enemies come in as prefab variants
/// that follow their source; gameplay pieces are built here. Existing files are kept, so edits stay.
/// </summary>
public static class JamLevelLibrary
{
    public const string Root = "Assets/_JamKit/LevelKutuphanesi";
    public const string Setup = Root + "/00_Level_Kurulumu";
    private const string Pack = "Assets/_JamKit/AssetPack/Prefabs";
    private const string Enemies = "Assets/_JamKit/Prefabs/Enemies";

    // Visual-only twins of the interactive Pref_AP_ pieces, weapon and character models stay out.
    private static readonly string[] Skip =
    {
        "AP_EQP_", "AP_WPN_", "CHR_AP_", "AP_FPS_", "AP_KPI_", "AP_ETK_DuvarSalteri", "AP_ETK_EnerjiPili",
        "AP_ETK_EnerjiYuvasi", "AP_ETK_KontrolTerminali", "AP_ISK_DuvarAlarmi", "ANM_AP_GuvenlikTaret"
    };

    // First match wins: name fragment -> library folder.
    private static readonly (string part, string folder)[] Rules =
    {
        ("_ZMN_", "01_Zemin"),
        ("_DVR_", "02_Duvar_Sutun"), ("_SUT_", "02_Duvar_Sutun"),
        ("_TVN_", "03_Tavan_Cati"), ("_CTI_", "03_Tavan_Cati"), ("_HVL_", "03_Tavan_Cati"), ("_TavanIzgara", "03_Tavan_Cati"),
        ("_MRD_", "04_Merdiven_Rampa"), ("_RMP_", "04_Merdiven_Rampa"), ("_Rampa_", "04_Merdiven_Rampa"),
        ("_TirmanmaMerdiveni", "04_Merdiven_Rampa"),
        ("_KRK_", "05_Platform_Korkuluk"), ("_BLK_", "05_Platform_Korkuluk"), ("_Kopru_", "05_Platform_Korkuluk"),
        ("_SPR_", "06_Siper"), ("_KSA_", "06_Siper"), ("_VRL_", "06_Siper"), ("_PLT_", "06_Siper"),
        ("_BRU_", "07_Endustriyel"), ("_KNT_", "07_Endustriyel"), ("_MKN_", "07_Endustriyel"), ("_RAF_", "07_Endustriyel"),
        ("_TNK_", "07_Endustriyel"), ("_FRK_", "07_Endustriyel"), ("_ARC_", "07_Endustriyel"),
        ("_OFIS_", "08_Ofis"),
        ("_DIS_", "09_Dis_Mekan"), ("_YIS_", "09_Dis_Mekan"),
        ("_Tuzak_", "13_Hareketli_Tuzak"),
        ("_ISK_", "14_Isik"),
        ("_SGN_", "15_Tabela_Isaret"), ("SGN_AP_", "15_Tabela_Isaret"), ("_BilgiPanosu", "15_Tabela_Isaret"),
        ("_DTL_", "16_Detay"),
        ("_PRP_", "17_Poligon"), ("_DugmeKolonu", "17_Poligon"),
        ("_BOS_", "18_Boss_Avlu"),
    };

    [MenuItem("Tools/Hadebameyi/Level/Level Kütüphanesini kur (tüm parçalar tek klasörde)", priority = 27)]
    public static void BuildMenu()
    {
        (int made, int kept) = Build();
        EditorUtility.DisplayDialog("Level Kütüphanesi",
            $"{made} yeni parça eklendi, {kept} parça zaten vardı.\n\n{Root}", "Tamam");
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(Root));
    }

    public static (int made, int kept) Build()
    {
        int made = 0, kept = 0;
        JamKitEditorUtil.EnsureFolder(Setup);
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Pack }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string name = Path.GetFileNameWithoutExtension(path);
            string folder = FolderFor(name, Path.GetFileName(Path.GetDirectoryName(path)));
            if (folder == null) continue;
            if (Variant(path, folder)) made++;
            else kept++;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Enemies }))
        {
            if (Variant(AssetDatabase.GUIDToAssetPath(guid), "19_Dusmanlar")) made++;
            else kept++;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:WeaponData", new[] { "Assets/_JamKit/Weapons", "Assets/_Game" }))
        {
            if (WeaponPickup(AssetDatabase.LoadAssetAtPath<WeaponData>(AssetDatabase.GUIDToAssetPath(guid)))) made++;
            else kept++;
        }
        (int builtNew, int builtKept) = BuildGameplay();
        made += builtNew;
        kept += builtKept;
        AssetDatabase.SaveAssets();
        return (made, kept);
    }

    /// <summary>Library folder for an AssetPack prefab, or null when it is not a level piece.</summary>
    public static string FolderFor(string name, string sourceFolder)
    {
        foreach (string skip in Skip)
            if (name.StartsWith(skip)) return null;
        if (sourceFolder == "08_Karakterler") return null;
        if (sourceFolder == "06_Tema_Korku_BilimKurgu") return "10_Tema_Korku_BilimKurgu";
        if (sourceFolder == "07_Hazir_Moduller") return "11_Hazir_Oda";
        if (sourceFolder == "05_Etkilesimli_Hazir") return "12_Etkilesimli";
        if (sourceFolder == "09_Hareketli_Hazir") return "13_Hareketli_Tuzak";
        foreach ((string part, string folder) in Rules)
            if (name.Contains(part)) return folder;
        return "99_Diger";
    }

    /// <summary>Makes a variant of the source in the library folder unless one is already there.</summary>
    private static bool Variant(string sourcePath, string folder)
    {
        string dir = $"{Root}/{folder}";
        string target = $"{dir}/{Path.GetFileName(sourcePath)}";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(target) != null) return false;
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
        if (source == null) return false;
        JamKitEditorUtil.EnsureFolder(dir);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.SaveAsPrefabAsset(instance, target);
        Object.DestroyImmediate(instance);
        return true;
    }

    /// <summary>A walk-over pickup in 20_Silahlar that hands out the weapon and shows its own model.</summary>
    private static bool WeaponPickup(WeaponData weapon)
    {
        if (weapon == null) return false;
        string dir = $"{Root}/20_Silahlar";
        string path = $"{dir}/LVL_Silah_{weapon.name.Replace("WPN_", "")}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return false;
        JamKitEditorUtil.EnsureFolder(dir);
        var root = new GameObject(Path.GetFileNameWithoutExtension(path));
        root.layer = GameLayers.Pickup;
        var visual = new GameObject("Gorsel").transform;
        visual.SetParent(root.transform, false);
        visual.localPosition = new Vector3(0f, 0.6f, 0f);
        var trigger = root.AddComponent<SphereCollider>();
        trigger.center = visual.localPosition;
        trigger.radius = 0.6f;
        trigger.isTrigger = true;
        var pickup = root.AddComponent<Pickup>();
        pickup.kind = PickupKind.Weapon;
        pickup.weapon = weapon;
        pickup.ammo = 60;
        pickup.visual = visual;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return true;
    }

    // ---- Gameplay pieces: start of level, volumes, encounter, patrol ----

    private static (int made, int kept) BuildGameplay()
    {
        int made = 0, kept = 0;
        void Save(GameObject root)
        {
            string path = $"{Setup}/{root.name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                made++;
            }
            else kept++;
            Object.DestroyImmediate(root);
        }

        var start = new GameObject("LVL_Level_Baslangici");
        var loop = new GameObject("Akis").AddComponent<GameLoop>();
        loop.transform.SetParent(start.transform, false);
        loop.gameObject.AddComponent<MusicDirector>().set = AssetDatabase.LoadAssetAtPath<MusicSet>(JamKitAudioSetup.MusicSetPath);
        Spawn(start.transform);
        foreach (GameObject ui in new[] { JamKitHudBuilder.Prefab, JamKitMenuBuilder.Prefab,
                     AssetDatabase.LoadAssetAtPath<GameObject>(JamKitInputSetup.EventSystemPath) })
            if (ui != null) PrefabUtility.InstantiatePrefab(ui, start.transform);
        Save(start);

        var spawn = Spawn(null);
        spawn.name = "LVL_OyuncuGirisi";
        Save(spawn);

        Save(Volume<CheckpointVolume>("LVL_KontrolNoktasi", new Vector3(4f, 3f, 4f)));
        Save(Volume<KillVolume>("LVL_OlumHacmi", new Vector3(40f, 2f, 40f)));
        Save(Volume<DamageZone>("LVL_HasarBolgesi", new Vector3(3f, 2f, 3f)));
        Save(Volume<TriggerVolume>("LVL_TetikHacmi", new Vector3(4f, 3f, 4f)));
        Save(Volume<MusicZone>("LVL_MuzikBolgesi", new Vector3(10f, 4f, 10f)));
        Save(Volume<LightingZone>("LVL_IsikBolgesi", new Vector3(10f, 4f, 10f)));
        Save(Volume<AudioZone>("LVL_SesBolgesi", new Vector3(10f, 4f, 10f)));
        Save(Encounter());
        Save(Patrol());
        return (made, kept);
    }

    private static GameObject Spawn(Transform parent)
    {
        var spawn = new GameObject("OyuncuGirisi").AddComponent<PlayerSpawn>();
        spawn.transform.SetParent(parent, false);
        spawn.playerPrefab = JamKitPlayerAssets.Prefab;
        var pistol = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_JamKit/Weapons/WPN_Tabanca.asset");
        spawn.startingWeapons = pistol != null ? new[] { pistol } : new WeaponData[0];
        return spawn.gameObject;
    }

    private static GameObject Volume<T>(string name, Vector3 size) where T : TriggerVolume
    {
        var go = new GameObject(name);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        go.AddComponent<T>();
        return go;
    }

    private static GameObject Encounter()
    {
        var root = Volume<TriggerVolume>("LVL_Catisma", new Vector3(6f, 3f, 2f));
        var encounter = root.AddComponent<Encounter>();
        encounter.start = EncounterStart.OnTrigger;
        encounter.trigger = root.GetComponent<TriggerVolume>();
        var points = new List<Transform>();
        foreach (Vector3 offset in new[] { new Vector3(-4f, 0f, 8f), new Vector3(0f, 0f, 10f), new Vector3(4f, 0f, 8f) })
        {
            var point = new GameObject($"Dogma_{points.Count + 1}").transform;
            point.SetParent(root.transform, false);
            point.localPosition = offset;
            points.Add(point);
        }
        encounter.spawnPoints = points.ToArray();
        EnemyBrain soldier = JamKitEnemyAssets.Prefab("Enemy_Asker");
        EnemyBrain rusher = JamKitEnemyAssets.Prefab("Enemy_Hucumcu");
        encounter.waves = new[]
        {
            new Encounter.Wave { prefab = soldier, count = 2, delay = 0.5f, waitForClear = true },
            new Encounter.Wave { prefab = rusher != null ? rusher : soldier, count = 2, delay = 1f, waitForClear = true },
        };
        return root;
    }

    private static GameObject Patrol()
    {
        var route = new GameObject("LVL_DevriyeRotasi").AddComponent<PatrolRoute>();
        foreach (Vector3 point in new[] { Vector3.zero, new Vector3(8f, 0f, 0f), new Vector3(8f, 0f, 8f) })
        {
            var p = new GameObject($"Nokta_{route.transform.childCount + 1}").transform;
            p.SetParent(route.transform, false);
            p.localPosition = point;
        }
        return route.gameObject;
    }
}
