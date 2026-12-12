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
        // Overwrite the file in place so the scene keeps its GUID (and its .meta) between rebuilds.
        if (System.IO.File.Exists(dst))
        {
            System.IO.File.Copy(src, dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
        }
        else if (!AssetDatabase.CopyAsset(src, dst)) return "kopyalanamadi";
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
        // A fight at given points (for areas without mannequins): each point lands on the floor below it
        // and faces 'look' (where the player comes from).
        System.Func<Transform, string, Vector3[], Vector3, Encounter> fightAt = (parent, name, pts, look) => {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(catismaPrefab, scene);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "LVL_Catisma_" + name; go.transform.SetParent(parent, false);
            foreach (Transform c in go.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(c.gameObject);
            var enc = go.GetComponent<Encounter>(); enc.trigger = null; enc.start = EncounterStart.Manual;
            go.transform.position = pts[0];
            var list = new List<Transform>();
            foreach (var p in pts) {
                var t = new GameObject("Nokta_" + (list.Count + 1)).transform; t.SetParent(go.transform, false);
                var pos = p; if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) pos.y = hit.point.y;
                Vector3 to = look - pos; to.y = 0f;
                t.SetPositionAndRotation(pos, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to : Vector3.forward));
                list.Add(t);
            }
            enc.spawnPoints = list.ToArray();
            return enc; };

        // Tables are per level: 1 Kolay, 2 Orta, 3 Zor, 4 and 5 Çok zor (the last value holds after that).
        // Points are used in order, so the first ones are the fair ones: nothing within ~12 m of where the
        // player comes in, the first contact is a guard behind cover at 13-25 m. Batu's mannequins at the
        // warehouse door and at the hall's entrance gap (z 17) are left out on purpose.

        // Riflemen groups mix in jumpers (Sıçrayan) and grenadiers (Topçu): about a third of the riflemen,
        // never the first one (who stands at the fairest point).

        // Room 1: the warehouse building, close quarters.
        var r1t = roomGo("Oda1_Bina"); var r1 = r1t.gameObject.AddComponent<RoguelikeRoom>(); r1.displayName = "Depo binası";
        // (Batu's mannequin at -12, 9 is left out: it stands in a walled-off yard the player cannot enter.)
        var aBina = fight(r1t, "Bina_Asker", new[] { new[]{0f,-17f}, new[]{-22f,-17f}, new[]{-3f,13f}, new[]{-25f,-11f}, new[]{-6f,16f}, new[]{-2f,-15f}, new[]{-6f,-19f} });
        var hBina = fight(r1t, "Bina_Hucumcu", new[] { new[]{-10f,13f}, new[]{-16f,6f}, new[]{-21f,-28f}, new[]{-15f,3f}, new[]{-6f,-28f} });
        // Batu's walled-off yard (x -11..1, z 2..12) is opened from the east (below) and holds a squad of its own.
        var yAvlu = fightAt(r1t, "Bina_Avlu", new[] { new Vector3(-8f, 0.25f, 6f), new Vector3(-4f, 0.25f, 9.5f), new Vector3(-9f, 0.25f, 10f), new Vector3(-3f, 0.25f, 4.5f), new Vector3(-6f, 0.25f, 3.5f) }, new Vector3(4f, 0.25f, 8f));
        r1.groups = new[] {
            new RoguelikeRoom.Group { encounter = aBina, enemy = E("Asker"), mix = new[] { E("Sicrayan"), E("Bombaci") }, counts = new[] { 3, 4, 4, 5, 6 }, elite = E("Kalkanli"), elites = new[] { 0, 0, 1, 1, 2 } },
            new RoguelikeRoom.Group { encounter = hBina, enemy = E("Hucumcu"), counts = new[] { 1, 2, 2, 3, 3 }, elite = E("Kosucu"), elites = new[] { 0, 0, 0, 1, 1 } },
            new RoguelikeRoom.Group { encounter = yAvlu, enemy = E("Asker"), mix = new[] { E("Bombaci") }, counts = new[] { 1, 2, 2, 3, 3 }, elite = E("Kalkanli"), elites = new[] { 0, 0, 1, 1, 1 } } };

        // Room 2: the hall, snipers on the balconies, the commander at the stage.
        var r2t = roomGo("Oda2_Salon"); var r2 = r2t.gameObject.AddComponent<RoguelikeRoom>(); r2.displayName = "Salon";
        var kSalon = fight(r2t, "Salon_KeskinNisanci", new[] { new[]{43f,36f}, new[]{29f,36f} });
        var aSalon = fight(r2t, "Salon_Asker", new[] { new[]{32f,26f}, new[]{39f,26f}, new[]{34f,37f}, new[]{41f,37f}, new[]{42f,32f}, new[]{28f,37f} });
        var cSalon = fight(r2t, "Salon_Komutan", new[] { new[]{39f,47f}, new[]{34f,47f}, new[]{41f,47f} });
        r2.groups = new[] {
            new RoguelikeRoom.Group { encounter = kSalon, enemy = E("KeskinNisanci"), counts = new[] { 1, 1, 2, 2, 2 } },
            new RoguelikeRoom.Group { encounter = aSalon, enemy = E("Asker"), mix = new[] { E("Sicrayan"), E("Bombaci") }, counts = new[] { 3, 4, 4, 5, 6 }, elite = E("Kalkanli"), elites = new[] { 0, 1, 1, 2, 2 } },
            new RoguelikeRoom.Group { encounter = cSalon, enemy = E("Komutan"), counts = new[] { 0, 1, 2, 2, 3 }, elite = E("Agir"), elites = new[] { 0, 0, 1, 1, 2 } } };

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
        // Supplies: ammo by the warehouse door, a medkit deeper in, both again in the lobby before the hall.
        var supplies = new GameObject("Malzemeler").transform; supplies.SetParent(root, false);
        var ammoPrefab = P("Assets/_JamKit/LevelKutuphanesi/12_Etkilesimli/Pref_AP_Cephane_Sandigi.prefab");
        var medPrefab = P("Assets/_JamKit/LevelKutuphanesi/12_Etkilesimli/Pref_AP_Ilkyardim_Cantasi.prefab");
        foreach (var (prefab, x, z) in new[] { (ammoPrefab, 7.5f, -27f), (medPrefab, -28f, -12f), (ammoPrefab, -14f, 17f),
                                               (ammoPrefab, 21f, -6f), (medPrefab, 21f, -2f), (medPrefab, 28f, 9f) }) {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); g.transform.SetParent(supplies, false);
            var pos = new Vector3(x, 0.25f, z);
            if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out var gh, 4f, ~0, QueryTriggerInteraction.Ignore)) pos.y = gh.point.y;
            g.transform.position = pos; }

        // Sound: Halil's background track (MSET_ArkaPlan) and a warehouse hum over the whole level.
        level.music = AssetDatabase.LoadAssetAtPath<MusicSet>("Assets/_Game/Audio/Music/MSET_ArkaPlan.asset");
        var akis = Object.FindAnyObjectByType<MusicDirector>(); if (akis != null) akis.set = level.music;
        var zone = new GameObject("Ortam_Sesi"); zone.transform.SetParent(root, false); zone.transform.position = new Vector3(0f, 5f, -25f);
        var zb = zone.AddComponent<BoxCollider>(); zb.isTrigger = true; zb.size = new Vector3(200f, 40f, 200f);
        zone.AddComponent<AudioZone>().ambience = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Game/Audio/SFX/Cue_Ortam_DepoUgultu.asset");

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

        level.rooms = new[] { r1, r2 }; // the base (Kroki_Us) is put in front further down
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

        // Playtest fixes (Documents/Jam/Hata_Listesi.md, 5-15).
        // Lone columns stood in the hall's east wing (each twice: two copies in one place; list 5 and 21).
        foreach (var sutun in GameObject.Find("Sutunlar").transform.Cast<Transform>()
                     .Where(t => t.name.StartsWith("AP_SUT_Kare") && (Flat(t.GetComponentInChildren<Renderer>().bounds.center, 41.6f, -1.7f) < 1f
                         || Flat(t.GetComponentInChildren<Renderer>().bounds.center, 41.6f, -6.1f) < 1f)).ToList())
        {
            sb.AppendLine("sutun silindi " + sutun.name);
            Object.DestroyImmediate(sutun.gameObject);
        }

        // A stair piece scaled up five times and turned on its side stood half sunk in the hall (list 22).
        foreach (var mrd in GameObject.Find("Merdivenler").transform.Cast<Transform>()
                     .Where(t => t.name.StartsWith("AP_MRD") && t.localScale.x > 3f && Flat(t.GetComponentInChildren<Renderer>().bounds.center, 32.2f, 1.6f) < 4f).ToList())
        {
            sb.AppendLine("merdiven silindi " + mrd.name);
            Object.DestroyImmediate(mrd.gameObject);
        }

        // Red barrels explode: each plain barrel becomes the explosive one in the same place.
        var plainBarrel = P("Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_VRL_Varil.prefab");
        var bombBarrel = P("Assets/_JamKit/AssetPack/Prefabs/05_Etkilesimli_Hazir/Pref_AP_Varil_Patlayici.prefab");
        int barrels = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)
                || PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) != plainBarrel) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(bombBarrel, scene);
            g.transform.SetParent(t.parent, false);
            g.transform.SetPositionAndRotation(t.position, t.rotation);
            g.transform.localScale = t.localScale;
            g.name = "Varil_Patlayici";
            Object.DestroyImmediate(t.gameObject);
            barrels++;
        }
        sb.AppendLine("patlayan varil=" + barrels);

        // The long crate in the lobby before the hall carries a weapon, a different one every level.
        var sandik = GameObject.Find("Siperler_Esyalar").transform.Cast<Transform>().Where(t => t.name.StartsWith("AP_KSA_Uzun"))
            .OrderBy(t => Flat(t.GetComponentInChildren<Renderer>().bounds.center, 26.6f, 6.2f)).First();
        var crate = sandik.GetComponentInChildren<Renderer>().bounds;
        var silah = (GameObject)PrefabUtility.InstantiatePrefab(P("Assets/_JamKit/LevelKutuphanesi/20_Silahlar/LVL_Silah_Pompali.prefab"), scene);
        silah.name = "Silah_Sandik_Ustu"; silah.transform.SetParent(supplies, false);
        silah.transform.position = new Vector3(crate.center.x, crate.max.y - 0.35f, crate.center.z);
        silah.AddComponent<RoguelikeWeaponDrop>();
        sb.AppendLine("silah sandigi " + crate.center.ToString("F1"));

        // Holes in the floor (the sky showed through beside the warehouse and under the vans): every gap
        // enclosed by floor or walls gets a tile just under the floor's level, so it never fights the others.
        sb.AppendLine("doldurulan zemin=" + FillFloorHoles(scene, P("Assets/_JamKit/AssetPack/Prefabs/01_Mimari/AP_ZMN_4x4_Karo.prefab")));

        // ---- The base (Kroki_Us) in front of the warehouse: the big first area of the level. ----
        // Turned so its quarry's east wall faces the warehouse's south door across a small square; raised
        // 2.25 m so the quarry floor meets Batu's floor. Batu's empty field where it stands goes.
        int field = 0;
        foreach (var c in GameObject.Find("Zemin").GetComponentsInChildren<Collider>().Where(c => c.name.StartsWith("AP_ZMN")).ToList())
        {
            Bounds b = c.bounds;
            if (b.min.z < -38.2f || (b.max.z < -28.5f && b.min.x > 10.3f)) { Object.DestroyImmediate(c.gameObject); field++; }
        }
        sb.AppendLine("silinen bos zemin=" + field);
        var us = KrokiLevelKurulum.BuildInto(null, new Vector3(13f, 2.25f, -114f), -90f);
        System.Func<float, float, float, Vector3> K = (x, y, z) => KrokiLevelKurulum.World(new Vector3(x, y, z));
        var usGate = KrokiLevelKurulum.ExitGate;
        Physics.SyncTransforms();
        // The square between the quarry gate (x 5) and the warehouse door (x 4-6): walls west and east, floor where missing.
        var duvar2 = P("Assets/_JamKit/AssetPack/Prefabs/01_Mimari/AP_DVR_Ic_Duz_2m.prefab");
        var tile = P("Assets/_JamKit/AssetPack/Prefabs/01_Mimari/AP_ZMN_4x4_Karo.prefab");
        var meydan = new GameObject("Giris_Meydani").transform;
        foreach (float x in new[] { 0f, 10f })
            for (float z = -38f; z < -29.2f; z += 2f)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(duvar2, scene); w.transform.SetParent(meydan, false);
                w.transform.SetPositionAndRotation(new Vector3(x, 0.25f, z), Quaternion.Euler(0f, -90f, 0f));
                if (z > -30.1f) w.transform.localScale = new Vector3(0.55f, 1f, 1f);
            }
        int patched = 0;
        for (float x = 0.5f; x < 10f; x += 1f)
            for (float z = -37.5f; z < -29f; z += 1f)
            {
                if (Physics.Raycast(new Vector3(x, 0.45f, z), Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                var t = (GameObject)PrefabUtility.InstantiatePrefab(tile, scene); t.transform.SetParent(meydan, false);
                t.transform.position = new Vector3(x - 0.5f, 0.25f, z - 0.5f); t.transform.localScale = new Vector3(0.25f, 1f, 0.25f);
                patched++;
            }
        sb.AppendLine("meydan zemini=" + patched);

        // Room 0: the base. Riflemen in the yard and the buildings, a squad on the helipad, shotguns among
        // the quarry's crates, a sniper above the quarry. The player starts at the base's south gate.
        Vector3 usStart = K(24f, 0f, 3f);
        var r0t = roomGo("Oda0_Us"); r0t.SetAsFirstSibling(); var r0 = r0t.gameObject.AddComponent<RoguelikeRoom>(); r0.displayName = "Üs";
        var usAvlu = fightAt(r0t, "Us_Avlu", new[] { K(36f, 0f, 39.5f), K(47f, 0f, 33.5f), K(29.5f, 0f, 35.4f), K(22.5f, 0f, 27f), K(44f, 0f, 46.5f), K(26f, 0f, 47f), K(16f, 0f, 22f), K(52f, 0f, 40f) }, usStart);
        var usPist = fightAt(r0t, "Us_Heliport", new[] { K(30f, 1.05f, 24f), K(46f, 1.05f, 24f), K(46f, 1.05f, 12f), K(38f, 1.05f, 26f) }, usStart);
        var usOcak = fightAt(r0t, "Us_Ocak", new[] { K(60f, -2f, 33f), K(63.5f, -2f, 21.5f), K(60f, -2f, 12f), K(67f, -2f, 26f), K(68f, -2f, 15f), K(66f, -2f, 36f) }, K(56f, 0f, 20f));
        var usKeskin = fightAt(r0t, "Us_KeskinNisanci", new[] { K(66f, 0f, 44.5f), K(58.5f, 0f, 44.5f) }, K(60f, -2f, 20f));
        r0.groups = new[] {
            new RoguelikeRoom.Group { encounter = usAvlu, enemy = E("Asker"), mix = new[] { E("Sicrayan"), E("Bombaci") }, counts = new[] { 3, 4, 4, 5, 6 }, elite = E("Kalkanli"), elites = new[] { 0, 0, 1, 1, 2 } },
            new RoguelikeRoom.Group { encounter = usPist, enemy = E("Asker"), counts = new[] { 1, 1, 2, 2, 3 }, elite = E("Komutan"), elites = new[] { 0, 0, 0, 1, 1 } },
            new RoguelikeRoom.Group { encounter = usOcak, enemy = E("Hucumcu"), counts = new[] { 2, 2, 3, 3, 4 }, elite = E("Kosucu"), elites = new[] { 0, 0, 1, 1, 1 } },
            new RoguelikeRoom.Group { encounter = usKeskin, enemy = E("KeskinNisanci"), counts = new[] { 0, 1, 1, 1, 2 } } };
        // The warehouse waits behind the quarry gate; it rolls up when the base is cleared.
        r1.gates = new[] { usGate };
        level.rooms = new[] { r0, r1, r2 };
        giris.SetPositionAndRotation(usStart, Quaternion.Euler(0f, 20f - 90f, 0f));
        sb.AppendLine("giris=" + usStart.ToString("F1"));
        foreach (var (prefab, at) in new[] { (ammoPrefab, K(20f, 0f, 10f)), (medPrefab, K(44f, 0f, 44f)), (ammoPrefab, K(40f, 1.05f, 6f)),
                                             (ammoPrefab, K(62f, -2f, 24f)), (medPrefab, K(64f, -2f, 5f)), (medPrefab, new Vector3(8f, 0.25f, -31f)) }) {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); g.transform.SetParent(supplies, false);
            var pos = at; if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out var gh, 4f, ~0, QueryTriggerInteraction.Ignore)) pos.y = gh.point.y;
            g.transform.position = pos; }

        // Batu's walled-off yard opens: two wall pieces of its east side go (a 4 m way in from the east),
        // and the short wall just inside them.
        foreach (var w in GameObject.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                     .Where(c => c.name.StartsWith("AP_DVR_Ic_Duz_2m") && c.bounds.center.x > -0.3f && c.bounds.center.x < 1.1f
                         && c.bounds.center.z > 6.5f && c.bounds.center.z < 9.3f).Select(c => c.gameObject).ToList())
        { sb.AppendLine("avlu duvari silindi " + w.transform.position.ToString("F1")); Object.DestroyImmediate(w); }

        // List 23: a wall piece turned askew stood in the hall's entrance passage.
        foreach (var w in GameObject.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                     .Where(c => c.name.StartsWith("AP_DVR_Ic_Duz_2m") && Flat(c.bounds.center, 26.7f, 1.9f) < 0.5f && c.bounds.size.z > 3f).Select(c => c.gameObject).ToList())
        { sb.AppendLine("egik duvar silindi " + w.name); Object.DestroyImmediate(w); }

        // List 24, 25: a 2 m gap in the warehouse's south wall (x -16..-14) looked out into nothing.
        var southPiece = GameObject.FindObjectsByType<Collider>(FindObjectsSortMode.None)
            .FirstOrDefault(c => c.name.StartsWith("AP_DVR_Ic_Duz_2m") && Mathf.Abs(c.bounds.min.x + 18f) < 0.1f && Mathf.Abs(c.bounds.center.z + 29.05f) < 0.2f);
        if (southPiece != null)
        {
            var patch = (GameObject)PrefabUtility.InstantiatePrefab(duvar2, scene); patch.transform.SetParent(southPiece.transform.parent, false);
            patch.transform.SetPositionAndRotation(southPiece.transform.position + Vector3.right * 2f, southPiece.transform.rotation);
            patch.name = "AP_DVR_Ic_Duz_2m_Yama";
            sb.AppendLine("guney duvar yamasi " + patch.transform.position.ToString("F1"));
        }
        Physics.SyncTransforms();

        // Shelves: all 11 were the same model with the same boxes. Each keeps its frame and gets its own
        // random load (seeded, so a rebuild gives the same level); bullets pass through the gaps.
        sb.AppendLine("raf=" + VaryShelves(scene));

        // Performance: the level is ~1500 separate pieces. Fixed geometry is marked for static batching
        // (fewer draw calls), and floor tiles lying on the ground stop casting shadows nobody can see.
        // Moving or picked-up things (shutters, traps, supplies, the exit, the start kit) stay dynamic.
        int batched = 0, unshadowed = 0;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r.gameObject.scene != scene) continue;
            Transform t = r.transform;
            if (t.IsChildOf(root) || t.root.name == "LVL_Level_Baslangici" || r.GetComponentInParent<Animator>(true) != null
                || r.GetComponentInParent<Pickup>(true) != null || r.GetComponentInParent<Rigidbody>(true) != null
                || r.GetComponentInParent<ExplosiveProp>(true) != null) continue;
            var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags | StaticEditorFlags.BatchingStatic);
            batched++;
            var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh != null && mesh.name.StartsWith("SM_ZMN_") && r.bounds.max.y < 0.6f)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                unshadowed++;
            }
        }
        sb.AppendLine("statik=" + batched + " golgesiz zemin=" + unshadowed);

        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        // The hall's gates are baked open: once they roll up, enemies walk through them both ways.
        foreach (var g in r1.gates.Concat(r2.gates)) g.SetActive(false);
        LevelQuickTools.BakeNavMesh();
        foreach (var g in r1.gates.Concat(r2.gates)) g.SetActive(true);
        // Spawn points that landed beside the walkable area move onto it (enemies need the NavMesh).
        int snapped = 0;
        foreach (var enc in Object.FindObjectsByType<Encounter>(FindObjectsSortMode.None))
            foreach (var t in enc.spawnPoints)
                if (UnityEngine.AI.NavMesh.SamplePosition(t.position, out var nh, 3f, -1) && Vector3.Distance(nh.position, t.position) > 0.3f) { t.position = nh.position; snapped++; }
        sb.AppendLine("navmesh'e kaydirilan nokta=" + snapped);
        // An enemy the player cannot walk to holds the level forever: warn about such points.
        foreach (var enc in Object.FindObjectsByType<Encounter>(FindObjectsSortMode.None))
            foreach (var t in enc.spawnPoints)
            {
                var path = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(giris.position, t.position, -1, path);
                if (path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                sb.AppendLine("ULASILAMAYAN nokta: " + enc.name + "/" + t.name + " " + t.position.ToString("F1"));
            }
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        sb.AppendLine("navmesh=" + AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>("Assets/_Game/Scenes/Sandbox/Roguelike_Deneme_NavMesh.asset"));
        return sb.ToString();
    }

    private static float Flat(Vector3 p, float x, float z) => new Vector2(p.x - x, p.z - z).sqrMagnitude;

    /// <summary>
    /// Every AP_RAF_Depo shelf loses its baked-in boxes (the frame mesh keeps the first three sub-meshes:
    /// posts, boards) and is loaded with boxes of random size, colour and spacing, some slots empty.
    /// </summary>
    private static int VaryShelves(UnityEngine.SceneManagement.Scene scene)
    {
        const string shelfPath = "Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/AP_RAF_Depo_3m_Y3.5.prefab";
        const string framePath = "Assets/_Game/Art/Models/SM_RAF_Depo_Cerceve.asset";
        var shelfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(shelfPath);
        var frame = AssetDatabase.LoadAssetAtPath<Mesh>(framePath);
        if (frame == null)
        {
            Mesh src = shelfPrefab.GetComponent<MeshFilter>().sharedMesh;
            frame = new Mesh { name = "SM_RAF_Depo_Cerceve" };
            frame.vertices = src.vertices;
            frame.normals = src.normals;
            frame.uv = src.uv;
            frame.subMeshCount = 3;
            for (int i = 0; i < 3; i++) frame.SetTriangles(src.GetTriangles(i), i);
            frame.RecalculateBounds();
            AssetDatabase.CreateAsset(frame, framePath);
        }
        Material[] boxMaterials = shelfPrefab.GetComponent<MeshRenderer>().sharedMaterials.Skip(3).ToArray(); // green, red, white
        // Board tops (measured on the frame) and the room above each one.
        var levels = new[] { (top: 0.24f, room: 1.02f), (top: 1.49f, room: 0.98f), (top: 2.69f, room: 0.72f) };
        var shelves = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
            .Where(f => PrefabUtility.GetCorrespondingObjectFromSource(f.gameObject) == shelfPrefab)
            .OrderBy(f => f.transform.position.x).ThenBy(f => f.transform.position.z).ToList();
        int index = 0;
        foreach (MeshFilter f in shelves)
        {
            var rng = new System.Random(1000 + index++);
            System.Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);
            f.sharedMesh = frame;
            var mr = f.GetComponent<MeshRenderer>();
            mr.sharedMaterials = mr.sharedMaterials.Take(3).ToArray();
            var mc = f.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = frame;
            var load = new GameObject("Raf_Yuku").transform;
            load.SetParent(f.transform, false);
            float fill = R(0.6f, 1f); // some shelves are nearly full, some half empty
            foreach (var level in levels)
            {
                float x = -1.42f + R(0f, 0.3f);
                while (true)
                {
                    float w = R(0.42f, 0.95f);
                    if (x + w > 1.42f) break;
                    if (rng.NextDouble() < fill)
                    {
                        float h = R(0.35f, level.room), d = R(0.5f, 0.95f);
                        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        box.name = "Kutu";
                        box.transform.SetParent(load, false);
                        box.transform.localPosition = new Vector3(x + w * 0.5f, level.top + h * 0.5f, R(-1f, 1f) * (0.95f - d) * 0.5f);
                        box.transform.localRotation = Quaternion.Euler(0f, R(-6f, 6f), 0f);
                        box.transform.localScale = new Vector3(w, h, d);
                        box.GetComponent<MeshRenderer>().sharedMaterial = boxMaterials[rng.Next(boxMaterials.Length)];
                    }
                    x += w + R(0.03f, 0.25f);
                }
            }
        }
        Physics.SyncTransforms();
        return shelves.Count;
    }

    /// <summary>
    /// Finds floor cells (0.5 m) with nothing under them that the open outside cannot reach (so they are
    /// gaps inside the level, not its edge) and covers them with 4x4 tiles 5 mm below the floor.
    /// (Inside the closed warehouse block this also lays some unseen tiles; they cost next to nothing.)
    /// </summary>
    private static int FillFloorHoles(UnityEngine.SceneManagement.Scene scene, GameObject tile)
    {
        const float step = 0.5f, floorY = 0.25f, sink = 0.005f;
        var floors = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("AP_ZMN")).ToList();
        Bounds bb = floors[0].bounds;
        foreach (var c in floors) bb.Encapsulate(c.bounds);
        int nx = Mathf.CeilToInt(bb.size.x / step) + 3, nz = Mathf.CeilToInt(bb.size.z / step) + 3;
        float x0 = bb.min.x - step, z0 = bb.min.z - step;
        // Empty: no floor just under the floor's level (a ray from below a van's body still finds the gap
        // under it). Walls: something solid at 2.5 m; they hold the flood back, and are never filled under.
        var empty = new bool[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float x = x0 + i * step, z = z0 + j * step;
                bool wall = Physics.CheckBox(new Vector3(x, 2.5f, z), Vector3.one * 0.05f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                empty[i, j] = !wall && !Physics.Raycast(new Vector3(x, floorY + 0.2f, z), Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore);
            }
        // Flood the open outside in from the border; what it cannot reach is a hole.
        var outside = new bool[nx, nz];
        var queue = new Queue<(int, int)>();
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                if ((i == 0 || j == 0 || i == nx - 1 || j == nz - 1) && empty[i, j]) { outside[i, j] = true; queue.Enqueue((i, j)); }
        while (queue.Count > 0)
        {
            var (i, j) = queue.Dequeue();
            foreach (var (a, b) in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) })
            {
                if (a < 0 || b < 0 || a >= nx || b >= nz || outside[a, b] || !empty[a, b]) continue;
                outside[a, b] = true;
                queue.Enqueue((a, b));
            }
        }
        var parent = new GameObject("Zemin_Dolgu").transform;
        parent.SetParent(GameObject.Find("Zemin").transform, false);
        int placed = 0;
        var covered = new bool[nx, nz];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                if (!empty[i, j] || outside[i, j] || covered[i, j]) continue;
                // A tile centred on the cell (the tile's pivot is its corner).
                Vector3 centre = new Vector3(x0 + i * step, floorY - sink, z0 + j * step);
                var g = (GameObject)PrefabUtility.InstantiatePrefab(tile, scene);
                g.name = "AP_ZMN_4x4_Karo_Dolgu";
                g.transform.SetParent(parent, false);
                g.transform.position = centre - new Vector3(2f, 0f, 2f);
                placed++;
                int r = Mathf.RoundToInt(2f / step);
                for (int a = Mathf.Max(0, i - r); a < Mathf.Min(nx, i + r); a++)
                    for (int b = Mathf.Max(0, j - r); b < Mathf.Min(nz, j + r); b++)
                        covered[a, b] = true;
            }
        Physics.SyncTransforms();
        return placed;
    }
}
