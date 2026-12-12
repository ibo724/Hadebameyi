using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the roguelike test level (Sandbox/Roguelike_Deneme) from Batu's BatuhanSahne1: mannequins become
/// fights (LVL_Catisma), shutters gate the hall, an exit waits in front of the stage, the NavMesh is baked.
/// Run again after BatuhanSahne1 changes; the test scene is rebuilt from scratch.
/// </summary>
public static class RoguelikeDenemeKurulum
{
    [MenuItem("Tools/Hadebameyi/Roguelike/Deneme sahnesini Batu'nun levelinden kur")]
    public static void Menu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        const string src = "Assets/_Game/Scenes/BatuhanSahne1.unity";
        const string dst = "Assets/_Game/Scenes/Sandbox/Roguelike_Deneme.unity";
        var sb = new System.Text.StringBuilder();
        AssetDatabase.DeleteAsset(dst);
        AssetDatabase.DeleteAsset("Assets/_Game/Scenes/Sandbox/Roguelike_Deneme_NavMesh.asset");
        if (!AssetDatabase.CopyAsset(src, dst)) return "kopyalanamadi";
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(dst);
        System.Func<string, GameObject> P = p => AssetDatabase.LoadAssetAtPath<GameObject>(p);
        System.Func<string, EnemyBrain> E = n => P("Assets/_JamKit/Prefabs/Enemies/Enemy_" + n + ".prefab").GetComponent<EnemyBrain>();
        System.Func<string, WeaponData> W = p => AssetDatabase.LoadAssetAtPath<WeaponData>(p);

        // Mannequins become spawn points: same place, same facing.
        var mankenRoot = GameObject.Find("Mankenler").transform;
        var mankens = mankenRoot.Cast<Transform>().ToList();
        mankenRoot.gameObject.SetActive(false); // their colliders must not catch the ground probe
        System.Func<float, float, Transform> near = (x, z) => mankens.OrderBy(m => (new Vector2(m.position.x - x, m.position.z - z)).sqrMagnitude).First();

        var root = new GameObject("Roguelike").transform;
        var level = root.gameObject.AddComponent<RoguelikeLevel>();
        var catismaPrefab = P("Assets/_JamKit/LevelKutuphanesi/00_Level_Kurulumu/LVL_Catisma.prefab");
        var used = new HashSet<Transform>();
        System.Func<Transform, string, float[][], Encounter> fight = (parent, name, pts) => {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(catismaPrefab, scene);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "LVL_Catisma_" + name; go.transform.SetParent(parent, false);
            foreach (Transform c in go.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
            var enc = go.GetComponent<Encounter>(); enc.trigger = null; enc.start = EncounterStart.Manual;
            var list = new List<Transform>();
            foreach (var p in pts) {
                Transform m = near(p[0], p[1]); used.Add(m);
                var t = new GameObject("Nokta_" + (list.Count + 1)).transform; t.SetParent(go.transform, false);
                var pos = m.position; if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) pos.y = hit.point.y;
                t.SetPositionAndRotation(pos, Quaternion.Euler(0f, m.eulerAngles.y, 0f));
                list.Add(t);
            }
            enc.spawnPoints = list.ToArray();
            var at = list[0].position; foreach (var t in list) t.SetParent(null, true);
            go.transform.position = at; foreach (var t in list) t.SetParent(go.transform, true);
            return enc; };
        System.Func<string, Transform> roomGo = n => { var t = new GameObject(n).transform; t.SetParent(root, false); return t; };

        // Room 1: the warehouse building, close quarters.
        var r1t = roomGo("Oda1_Bina"); var r1 = r1t.gameObject.AddComponent<RoguelikeRoom>(); r1.displayName = "Depo binası";
        var aBina = fight(r1t, "Bina_Asker", new[] { new[]{0f,-17f}, new[]{-6f,-19f}, new[]{-22f,-17f}, new[]{-3f,13f}, new[]{-12f,9f}, new[]{-25f,-11f}, new[]{-6f,16f}, new[]{-2f,-15f} });
        var hBina = fight(r1t, "Bina_Hucumcu", new[] { new[]{9f,-25f}, new[]{-15f,3f}, new[]{-21f,-28f}, new[]{-6f,-28f}, new[]{-16f,6f}, new[]{-10f,13f} });
        r1.groups = new[] {
            new RoguelikeRoom.Group { encounter = aBina, enemy = E("Asker"), countAtLevel1 = 4, extraPerLevel = 1f, elite = E("Kalkanli"), eliteFromLevel = 3 },
            new RoguelikeRoom.Group { encounter = hBina, enemy = E("Hucumcu"), countAtLevel1 = 2, extraPerLevel = 0.5f, elite = E("Kosucu"), eliteFromLevel = 4 } };

        // Room 2: the hall, snipers on the balconies, the commander at the stage.
        var r2t = roomGo("Oda2_Salon"); var r2 = r2t.gameObject.AddComponent<RoguelikeRoom>(); r2.displayName = "Salon";
        var kSalon = fight(r2t, "Salon_KeskinNisanci", new[] { new[]{43f,36f}, new[]{29f,36f} });
        var aSalon = fight(r2t, "Salon_Asker", new[] { new[]{36f,17f}, new[]{32f,26f}, new[]{41f,37f}, new[]{28f,37f}, new[]{39f,26f}, new[]{31f,17f}, new[]{41f,17f}, new[]{34f,37f}, new[]{42f,32f} });
        var cSalon = fight(r2t, "Salon_Komutan", new[] { new[]{39f,47f}, new[]{34f,47f}, new[]{41f,47f} });
        r2.groups = new[] {
            new RoguelikeRoom.Group { encounter = kSalon, enemy = E("KeskinNisanci"), countAtLevel1 = 1, extraPerLevel = 0.34f },
            new RoguelikeRoom.Group { encounter = aSalon, enemy = E("Asker"), countAtLevel1 = 4, extraPerLevel = 1f, elite = E("Kalkanli"), eliteFromLevel = 2 },
            new RoguelikeRoom.Group { encounter = cSalon, enemy = E("Komutan"), countAtLevel1 = 1, extraPerLevel = 0.5f, elite = E("Agir"), eliteFromLevel = 3 } };

        // Remaining mannequins (stage row, trap bridge) go; the stage stays as the commander's backdrop.
        sb.AppendLine("manken=" + mankens.Count + " nokta=" + used.Count);
        Object.DestroyImmediate(mankenRoot.gameObject);

        // Shutters: the hall's west door opens after room 1, its south and east doors stay shut.
        var kepenk = P("Assets/_JamKit/AssetPack/Prefabs/09_Hareketli_Hazir/ANM_AP_KepenkKapi.prefab");
        var kapilar = new GameObject("Kepenkler").transform; kapilar.SetParent(root, false);
        System.Func<string, Vector3, float, GameObject> shutter = (n, pos, yaw) => {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(kepenk, scene); g.name = n; g.transform.SetParent(kapilar, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); return g; };
        var icKepenk = GameObject.Find("Tuzaklar").transform.Cast<Transform>().Where(t => t.name.StartsWith("ANM_AP_KepenkKapi"))
            .OrderBy(t => (t.position - new Vector3(36f, 0.5f, 5f)).sqrMagnitude).First();
        icKepenk.name = "Kepenk_Salon_Ic"; sb.AppendLine("ic kepenk " + icKepenk.position.ToString("F1"));
        r2.gates = new[] { shutter("Kepenk_Salon_Bati", new Vector3(25.55f, 0.25f, -4f), 90f), icKepenk.gameObject };
        shutter("Kepenk_Salon_Guney_Kapali", new Vector3(36.25f, 0.25f, -13.45f), 0f);
        shutter("Kepenk_Salon_Dogu_Kapali", new Vector3(46.55f, 0.25f, -4f), 90f);

        // The hall's north end was open to the outside behind the stage: two rows of wall close it.
        var duvar = P("Assets/_JamKit/AssetPack/Prefabs/01_Mimari/AP_DVR_Ic_Duz_2m.prefab");
        var kuzey = new GameObject("Salon_Kuzey_Duvar").transform; kuzey.SetParent(GameObject.Find("Duvarlar").transform, false);
        for (int row = 0; row < 2; row++) for (int k = 0; k < 10; k++) {
            var w = (GameObject)PrefabUtility.InstantiatePrefab(duvar, scene); w.transform.SetParent(kuzey, false);
            w.transform.position = new Vector3(26f + 2f * k, 0.25f + 3.5f * row, 61.13f); w.name = "AP_DVR_Ic_Duz_2m"; }
        // Exit in front of the stage.
        var exitGo = new GameObject("Cikis"); exitGo.transform.SetParent(root, false); exitGo.transform.position = new Vector3(36.5f, 0.25f, 48.5f);
        var box = exitGo.AddComponent<BoxCollider>(); box.size = new Vector3(4f, 3f, 3f); box.center = new Vector3(0f, 1.5f, 0f); box.isTrigger = true;
        var exit = exitGo.AddComponent<RoguelikeExit>();
        var vis = new GameObject("Gorsel"); vis.transform.SetParent(exitGo.transform, false);
        var gold = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("M_AP_Vurgu t:Material")[0]));
        foreach (var spec in new[] { (new Vector3(0f, 0.02f, 0f), new Vector3(3f, 0.03f, 3f)), (new Vector3(0f, 1.6f, 0f), new Vector3(0.25f, 1.6f, 0.25f)) }) {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(vis.transform, false); c.transform.localPosition = spec.Item1; c.transform.localScale = spec.Item2;
            c.GetComponent<MeshRenderer>().sharedMaterial = gold; c.name = "Isaret"; }
        var lightGo = new GameObject("Isik"); lightGo.transform.SetParent(vis.transform, false); lightGo.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        var li = lightGo.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1f, 0.8f, 0.4f); li.range = 9f; li.intensity = 4f;
        exit.visual = vis;

        level.rooms = new[] { r1, r2 };
        level.exit = exit;
        level.weaponPool = new[] { W("Assets/_JamKit/Weapons/WPN_Taramali.asset"), W("Assets/_Game/Data/Weapons/WPN_Bren.asset"),
            W("Assets/_JamKit/Weapons/WPN_Pompali.asset"), W("Assets/_JamKit/Weapons/WPN_Sniper.asset"), W("Assets/_JamKit/Weapons/WPN_Magnum.asset") };

        // Player starts outside the warehouse's south door.
        var startRoot = GameObject.Find("LVL_Level_Baslangici").transform;
        var giris = startRoot.Find("OyuncuGirisi");
        giris.SetPositionAndRotation(new Vector3(5.1f, 0.25f, -33f), Quaternion.Euler(0f, 0f, 0f));
        sb.AppendLine("giris zemini=" + Physics.Raycast(new Vector3(5.1f, 2f, -33f), Vector3.down, 3f));

        // Sandbag line in the hall: the crate that narrowed the gap goes.
        var kasa = GameObject.Find("Siperler_Esyalar").transform.Cast<Transform>().Where(t => t.name.StartsWith("AP_KSA_Kasa_1m"))
            .OrderBy(t => (new Vector2(t.position.x - 35.5f, t.position.z - 46.5f)).sqrMagnitude).First();
        sb.AppendLine("kasa " + kasa.position.ToString("F1")); Object.DestroyImmediate(kasa.gameObject);

        // A bench stood right inside the warehouse's south door and blocked it.
        var bank = GameObject.Find("Siperler_Esyalar").transform.Cast<Transform>().Where(t => t.name.StartsWith("AP_DIS_Bank"))
            .OrderBy(t => (new Vector2(t.position.x - 4.8f, t.position.z + 28.4f)).sqrMagnitude).First();
        sb.AppendLine("bank " + bank.position.ToString("F1")); Object.DestroyImmediate(bank.gameObject);

        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        LevelQuickTools.BakeNavMesh();
        // Spawn points that landed beside the walkable area move onto it (enemies need the NavMesh).
        int snapped = 0;
        foreach (var enc in Object.FindObjectsByType<Encounter>(FindObjectsSortMode.None))
            foreach (var t in enc.spawnPoints)
                if (UnityEngine.AI.NavMesh.SamplePosition(t.position, out var nh, 3f, -1) && Vector3.Distance(nh.position, t.position) > 0.3f) { t.position = nh.position; snapped++; }
        sb.AppendLine("navmesh'e kaydirilan nokta=" + snapped);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        sb.AppendLine("navmesh=" + AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>("Assets/_Game/Scenes/Sandbox/Roguelike_Deneme_NavMesh.asset"));
        return sb.ToString();
    }
}
