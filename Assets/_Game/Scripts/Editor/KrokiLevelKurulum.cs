using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds Sandbox/Kroki_Us from Halil's hand-drawn sketch (an industrial yard by a river): closed blocks
/// along the river with small annexes, a warehouse with a double gate in the north, a raised helipad in
/// the middle of the yard, and a sunken quarry behind a rock edge in the east. Run again to rebuild.
/// Units: metres, x east, z north; the sketch's 25 px are 1 m (x = px * 0.04 - 4.8, z = (1450 - py) * 0.04).
/// </summary>
public static class KrokiLevelKurulum
{
    private const string ScenePath = "Assets/_Game/Scenes/Sandbox/Kroki_Us.unity";
    private const string Pack = "Assets/_JamKit/AssetPack/Prefabs/";
    private const float Storey = 3.5f;
    private const float Quarry = -2f;

    private static Transform root;
    private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    [MenuItem("Tools/Hadebameyi/Level/Kroki üssünü kur (Sandbox/Kroki_Us)")]
    public static void Menu() => Debug.Log(Build());

    public static string Build()
    {
        cache.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        foreach (GameObject g in scene.GetRootGameObjects())
        {
            if (g.GetComponent<Camera>() != null) Object.DestroyImmediate(g);
            else if (g.TryGetComponent(out Light sun)) g.transform.rotation = Quaternion.Euler(50f, 330f, 0f);
        }
        BuildInto(null, Vector3.zero, 0f);
        Gameplay();

        StaticAndShadows();
        EditorSceneManager.SaveScene(scene, ScenePath);
        LevelQuickTools.BakeNavMesh();
        EditorSceneManager.SaveScene(scene, ScenePath);
        return "Kroki_Us kuruldu: " + root.GetComponentsInChildren<Transform>().Length + " nesne";
    }

    /// <summary>The shutter in the quarry's east wall (closed until the level opens it).</summary>
    public static GameObject ExitGate { get; private set; }

    /// <summary>The base as one object, placed and turned (yaw, degrees) in the open scene. Everything inside uses its own (local) coordinates.</summary>
    public static Transform BuildInto(Transform parent, Vector3 position, float yaw)
    {
        cache.Clear();
        root = new GameObject("Kroki_Us").transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Ground();
        Buildings();
        Warehouse();
        Helipad();
        YardProps();
        QuarryArea();
        River();
        Bounds();
        return root;
    }

    /// <summary>A point of the base (its own coordinates) in the scene.</summary>
    public static Vector3 World(Vector3 local) => root.TransformPoint(local);

    /// <summary>Marks the base's fixed pieces for static batching (call after placing it).</summary>
    public static void MakeStatic() => StaticAndShadows();

    // ---- Pieces ----

    private static GameObject P(string path)
    {
        if (!cache.TryGetValue(path, out GameObject prefab))
        {
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + path + ".prefab");
            if (prefab == null) throw new System.Exception("Parça yok: " + path);
            cache[path] = prefab;
        }
        return prefab;
    }

    private static Transform Group(string path)
    {
        Transform t = root;
        foreach (string part in path.Split('/'))
        {
            Transform child = t.Find(part);
            if (child == null)
            {
                child = new GameObject(part).transform;
                child.SetParent(t, false);
            }
            t = child;
        }
        return t;
    }

    private static GameObject Put(string path, string group, Vector3 at, float yaw = 0f, Vector3? scale = null)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(P(path));
        g.transform.SetParent(Group(group), false);
        g.transform.localPosition = at;
        g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (scale.HasValue) g.transform.localScale = scale.Value;
        return g;
    }

    /// <summary>Yaw that turns a piece's +x onto the direction a -> b (walls run along their +x).</summary>
    private static float YawAlong(Vector3 a, Vector3 b) => -Mathf.Atan2(b.z - a.z, b.x - a.x) * Mathf.Rad2Deg;

    /// <summary>
    /// A wall from a to b in 4 m pieces (a 2 m piece closes the rest), one storey at height y. pieceAt
    /// picks another piece for a 4 m slot (a door, a window); null keeps the plain wall.
    /// </summary>
    private static void WallLine(Vector3 a, Vector3 b, float y, string group, System.Func<int, string> pieceAt = null)
    {
        Vector3 d = b - a;
        d.y = 0f;
        float length = d.magnitude;
        Vector3 dir = d / length;
        float yaw = YawAlong(a, b);
        int slots = Mathf.FloorToInt(length / 4f + 0.01f);
        for (int i = 0; i < slots; i++)
        {
            string piece = pieceAt?.Invoke(i) ?? "01_Mimari/AP_DVR_Ic_Duz_4m";
            Vector3 p = a + dir * (4f * i);
            Put(piece, group, new Vector3(p.x, y, p.z), yaw);
        }
        float rest = length - slots * 4f;
        if (rest > 1.9f)
        {
            Vector3 p = a + dir * (4f * slots);
            Put("01_Mimari/AP_DVR_Ic_Duz_2m", group, new Vector3(p.x, y, p.z), yaw);
        }
    }

    /// <summary>4x4 tiles over a rectangle (tile pivot: its corner, its top face at y).</summary>
    private static void Tiles(float x0, float x1, float z0, float z1, float y, string group)
    {
        for (float x = x0; x < x1 - 0.01f; x += 4f)
            for (float z = z0; z < z1 - 0.01f; z += 4f)
                Put("01_Mimari/AP_ZMN_4x4_Karo", group, new Vector3(x, y, z));
    }

    /// <summary>
    /// A closed block: walls round a rectangle (counter-clockwise from the south-west corner), storeys
    /// high, a flat roof. doors: "S0" = a door in the first 4 m of the south side, "E1" the second of the east...
    /// </summary>
    private static void Block(string name, float x0, float z0, float x1, float z1, int storeys, params string[] doors)
    {
        string group = "Binalar/" + name;
        var corners = new[] { new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1) };
        string[] sides = { "S", "E", "N", "W" };
        for (int s = 0; s < 4; s++)
        {
            string side = sides[s];
            for (int f = 0; f < storeys; f++)
            {
                int floor = f;
                WallLine(corners[s], corners[(s + 1) % 4], f * Storey, group,
                    i => floor == 0 && System.Array.IndexOf(doors, side + i) >= 0 ? "01_Mimari/AP_DVR_Ic_KapiTek_4m" : null);
            }
        }
        foreach (Vector3 c in corners)
            Put("01_Mimari/AP_DVR_KoseKolonu_Y3.5", group, c, 0f, new Vector3(1.2f, storeys, 1.2f));
        Tiles(x0, x1, z0, z1, storeys * Storey + 0.25f, group);
        // Inside (the yard's tiles are its floor): a lamp, so an open door shows a room, not the dark.
        var lamp = new GameObject("Isik").AddComponent<Light>();
        lamp.transform.SetParent(Group(group), false);
        lamp.transform.localPosition = new Vector3((x0 + x1) * 0.5f, storeys * Storey - 0.6f, (z0 + z1) * 0.5f);
        lamp.type = LightType.Point;
        lamp.range = Mathf.Max(x1 - x0, z1 - z0);
        lamp.intensity = 2f;
        lamp.color = new Color(1f, 0.92f, 0.78f);
    }

    // ---- Areas ----

    private static void Ground()
    {
        Tiles(0f, 56f, 0f, 56f, 0f, "Zemin/Avlu");          // the yard and everything west of the quarry
        Tiles(56f, 76f, 0f, 42f, Quarry, "Zemin/Ocak");     // the sunken quarry
        Tiles(56f, 76f, 42f, 56f, 0f, "Zemin/KuzeyDogu");   // the high ground behind the warehouse
    }

    private static void Buildings()
    {
        // Three closed blocks along the river (the sketch's hatched roofs), two storeys.
        Block("Blok_Kuzey", 0f, 39f, 16f, 47f, 2);
        Block("Blok_Orta", 0f, 26f, 12f, 38f, 2);
        Block("Blok_Guney", 0f, 13f, 8f, 25f, 2);
        // The annexes on their yard side, each with a door to the yard.
        // Neighbours stand 0.3 m apart: two walls on one line would flicker.
        Block("Ek_1", 16.3f, 40f, 20.3f, 44f, 1, "E0");
        Block("Ek_3", 14f, 20f, 18f, 24f, 1, "E0");
        Module("07_Hazir_Moduller/Mod_AP_Koridor_4x8", new Vector3(16f, 0f, 27f));
        Module("07_Hazir_Moduller/Mod_AP_GuvenlikOdasi_8x8", new Vector3(8.3f, 0f, 10f));
        // North: the long building along the edge, a small office before it, the south-west store.
        Block("Kuzey_Uzun", 16f, 50f, 56f, 56f, 2);
        Block("Ofis", 24f, 45f, 28f, 49f, 1, "S0");
        Block("Guneybati_Depo", 2f, 2f, 10f, 8f, 1, "N1");
        Block("KuzeyDogu_Bina", 62f, 46f, 70f, 54f, 1, "S1");

        // The pipe over the roofs: down the east edge of the north block, west, then south.
        var pipe = new (Vector3 a, Vector3 b)[]
        {
            (new Vector3(14.5f, 0, 47f), new Vector3(14.5f, 0, 29f)),
            (new Vector3(14.5f, 0, 29f), new Vector3(6f, 0, 29f)),
            (new Vector3(6f, 0, 29f), new Vector3(6f, 0, 15f)),
        };
        foreach (var (a, b) in pipe)
        {
            Vector3 dir = (b - a).normalized;
            float length = Vector3.Distance(a, b);
            for (float s = 0f; s < length - 0.1f; s += 4f)
            {
                Vector3 p = a + dir * s;
                float piece = Mathf.Min(4f, length - s);
                Put("02_Siper_Endustriyel/AP_BRU_Boru_4m", "Boru", new Vector3(p.x, 2f * Storey + 0.3f, p.z), YawAlong(a, b), new Vector3(piece / 4f, 1f, 1f));
            }
        }

        // The raised path from the office down to the corridor: a low wall with a railing on it.
        WallLineLow(new Vector3(23.8f, 0, 45f), new Vector3(22f, 0, 37f), "Yol_Duvari");
    }

    /// <summary>A ready room from the pack, unpacked; its floor goes (the yard's tiles lie at the same height).</summary>
    private static void Module(string path, Vector3 at)
    {
        var m = (GameObject)PrefabUtility.InstantiatePrefab(P(path));
        PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        m.transform.SetParent(Group("Binalar"), false);
        m.transform.localPosition = at;
        foreach (Transform t in new List<Transform>(m.GetComponentsInChildren<Transform>()))
            if (t != null && t != m.transform && t.name.StartsWith("AP_ZMN")) Object.DestroyImmediate(t.gameObject);
        // The corridor's wall alarm went off with a siren when the fight began; the base has no use for it.
        foreach (AlarmLight alarm in m.GetComponentsInChildren<AlarmLight>(true))
            if (alarm != null) Object.DestroyImmediate(PrefabUtility.GetOutermostPrefabInstanceRoot(alarm.gameObject) ?? alarm.gameObject);
    }

    private static void WallLineLow(Vector3 a, Vector3 b, string group)
    {
        Vector3 dir = (b - a).normalized;
        float length = Vector3.Distance(a, b);
        float yaw = YawAlong(a, b);
        for (float s = 0f; s < length - 0.5f; s += 4f)
        {
            Vector3 p = a + dir * s;
            float piece = Mathf.Min(4f, length - s);
            Put("12_Mimari_Boss_Avlu/AP_DVR_Yarim_4m_Y1.05", group, p, yaw, new Vector3(piece / 4f, 1f, 1f));
        }
    }

    private static void Warehouse()
    {
        // The warehouse with the double gate (its back wall is the long building's front).
        const float x0 = 34f, x1 = 54f, z0 = 42f, z1 = 50f;
        string group = "Binalar/Ambar";
        for (int f = 0; f < 2; f++)
        {
            int floor = f;
            WallLine(new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), f * Storey, group,
                i => floor == 0 && (i == 1 || i == 2) ? "12_Mimari_Boss_Avlu/AP_DVR_Ic_KapiCift_4m" : null);
            WallLine(new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), f * Storey, group);
            WallLine(new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), f * Storey, group);
        }
        foreach (Vector3 c in new[] { new Vector3(x0, 0, z0), new Vector3(x1, 0, z0) })
            Put("01_Mimari/AP_DVR_KoseKolonu_Y3.5", group, c, 0f, new Vector3(2.5f, 2.2f, 2.5f));
        Tiles(x0, x1, z0, z1, 2f * Storey + 0.25f, group);
        // Inside: shelves along the back, crates, a forklift, two lamps.
        for (int i = 0; i < 5; i++)
            Put("02_Siper_Endustriyel/AP_RAF_Depo_3m_Y3.5", group, new Vector3(36.5f + 3.6f * i, 0f, 49f));
        Put("02_Siper_Endustriyel/AP_FRK_Forklift", group, new Vector3(50f, 0f, 45f), 90f);
        Put("13_Istek_Kutuphane/AP_KSA_Kasa_2", group, new Vector3(37f, 0f, 44.5f), 10f);
        Put("13_Istek_Kutuphane/AP_KSA_Yigin_2Kat", group, new Vector3(39.5f, 0f, 46f), 0f);
        foreach (float x in new[] { 39f, 49f })
        {
            var lamp = new GameObject("Isik").AddComponent<Light>();
            lamp.transform.SetParent(Group(group), false);
            lamp.transform.localPosition = new Vector3(x, 6f, 46f);
            lamp.type = LightType.Point;
            lamp.range = 14f;
            lamp.intensity = 2.5f;
            lamp.color = new Color(1f, 0.92f, 0.78f);
        }
    }

    private static void Helipad()
    {
        // A platform 1.05 m up, 24 x 24 m: low walls round it, tiles on top, stairs on all four sides.
        const float x0 = 26f, x1 = 50f, z0 = 4f, z1 = 28f, h = 1.05f;
        const string group = "Heliport";
        Vector3 sw = new Vector3(x0, 0, z0), se = new Vector3(x1, 0, z0), ne = new Vector3(x1, 0, z1), nw = new Vector3(x0, 0, z1);
        foreach (var (a, b) in new[] { (sw, se), (se, ne), (ne, nw), (nw, sw) })
            for (float s = 0f; s < 23.9f; s += 4f)
                Put("12_Mimari_Boss_Avlu/AP_DVR_Yarim_4m_Y1.05", group, a + (b - a).normalized * s, YawAlong(a, b));
        Tiles(x0, x1, z0, z1, h, group);

        // Stairs (1 m rise): west and east at z 13, south at x 31, north at x 44. The gap in the rail matches.
        Put("13_Istek_Kutuphane/AP_MRD_Duz_G2_Y1", group, new Vector3(x0 - 1.46f, 0f, 13f), 90f);
        Put("13_Istek_Kutuphane/AP_MRD_Duz_G2_Y1", group, new Vector3(x1 + 1.46f, 0f, 13f), -90f);
        Put("13_Istek_Kutuphane/AP_MRD_Duz_G2_Y1", group, new Vector3(31f, 0f, z0 - 1.46f), 0f);
        Put("13_Istek_Kutuphane/AP_MRD_Duz_G2_Y1", group, new Vector3(45f, 0f, z1 + 1.46f), 180f);
        RailSide(sw, se, h, group, 31f, true);
        RailSide(se, ne, h, group, 13f, false);
        RailSide(nw, sw, h, group, 13f, false);
        // North side: wire fence on both ends (as drawn), rail in the middle, stairs at x 45.
        for (float x = x0; x < 33.9f; x += 4f) Put("04_DisMekan_Silah/AP_DIS_TelCit_4m", group, new Vector3(x, h, z1), 0f);
        Put("04_DisMekan_Silah/AP_DIS_TelCit_4m", group, new Vector3(46f, h, z1), 0f);
        for (float x = 34f; x < 45.9f; x += 2f)
            if (Mathf.Abs(x - 44f) > 0.1f) Put("01_Mimari/AP_KRK_Korkuluk_2m", group, new Vector3(x, h, z1), 0f);

        // The pad: a dark disc, a light ring, an H. Thin discs without colliders, just above the tiles.
        Disc(group, new Vector3(38f, h + 0.005f, 16f), 20f, "M_AP_Koyu");
        Disc(group, new Vector3(38f, h + 0.01f, 16f), 17f, "M_AP_Vurgu");
        Disc(group, new Vector3(38f, h + 0.015f, 16f), 16.2f, "M_AP_Koyu");
        Bar(group, new Vector3(36.2f, h + 0.02f, 16f), new Vector3(0.9f, 0.01f, 7f));
        Bar(group, new Vector3(39.8f, h + 0.02f, 16f), new Vector3(0.9f, 0.01f, 7f));
        Bar(group, new Vector3(38f, h + 0.02f, 16f), new Vector3(3.6f, 0.01f, 0.9f));
        foreach (Vector3 c in new[] { new Vector3(27f, h, 5f), new Vector3(49f, h, 5f), new Vector3(27f, h, 27f), new Vector3(49f, h, 27f) })
            Put("03_Ofis_Etkilesim/AP_ISK_SokakLambasi", group, c, 0f);
    }

    /// <summary>Railing along one side of the pad, 2 m pieces, leaving 2 m open at the stairs (gapAt along the side).</summary>
    private static void RailSide(Vector3 a, Vector3 b, float h, string group, float gapAt, bool alongX)
    {
        Vector3 dir = (b - a).normalized;
        float yaw = YawAlong(a, b);
        for (float s = 0f; s < 23.9f; s += 2f)
        {
            Vector3 p = a + dir * s;
            float mid = alongX ? p.x + dir.x : p.z + dir.z;
            if (Mathf.Abs(mid - gapAt) < 1.1f) continue;
            Put("01_Mimari/AP_KRK_Korkuluk_2m", group, new Vector3(p.x, h, p.z), yaw);
        }
    }

    private static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_JamKit/AssetPack/Materials/" + name + ".mat");

    private static void Disc(string group, Vector3 at, float diameter, string material)
    {
        var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(d.GetComponent<Collider>());
        d.name = "Isaret";
        d.transform.SetParent(Group(group), false);
        d.transform.localPosition = at;
        d.transform.localScale = new Vector3(diameter, 0.005f, diameter);
        d.GetComponent<MeshRenderer>().sharedMaterial = Mat(material);
    }

    private static void Bar(string group, Vector3 at, Vector3 size)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.name = "Isaret_H";
        b.transform.SetParent(Group(group), false);
        b.transform.localPosition = at;
        b.transform.localScale = size;
        b.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_AP_Vurgu");
    }

    private static void YardProps()
    {
        const string g = "Avlu_Esyalari";
        Put("12_Mimari_Boss_Avlu/AP_DIS_Cadir_Taktik", g, new Vector3(36f, 0f, 35.5f), 0f, new Vector3(1.3f, 1f, 1.8f));
        Put("13_Istek_Kutuphane/AP_KSA_Yigin_2Kat", g, new Vector3(47.3f, 0f, 37f), 0f);
        Put("13_Istek_Kutuphane/AP_KSA_Yigin_2Kat", g, new Vector3(48.4f, 0f, 37f), 0f);
        Put("13_Istek_Kutuphane/AP_KSA_Kasa_1.5", g, new Vector3(47.9f, 0f, 35.2f), 8f);
        foreach (float x in new[] { 28f, 31.2f }) Put("02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", g, new Vector3(x, 0f, 33.9f), 0f);
        foreach (float x in new[] { 25.5f, 28.7f }) Put("02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", g, new Vector3(x, 0f, 30f), 0f);
        Put("02_Siper_Endustriyel/AP_MKN_Jenerator", g, new Vector3(21.5f, 0f, 24.5f), 90f);
        Put("13_Istek_Kutuphane/AP_KSA_Kasa_2", g, new Vector3(21f, 0f, 1.2f), 0f);
        Put("02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", g, new Vector3(22.5f, 0f, 20.5f), 35f);
        foreach (Vector3 c in new[] { new Vector3(24f, 0f, 35.5f), new Vector3(54.5f, 0f, 30f), new Vector3(54.5f, 0f, 12f), new Vector3(14f, 0f, 4f) })
            Put("03_Ofis_Etkilesim/AP_ISK_SokakLambasi", g, c, 0f);
        // The wire fence south of the security room, as drawn.
        for (float x = 12f; x < 23.9f; x += 4f) Put("04_DisMekan_Silah/AP_DIS_TelCit_4m", g, new Vector3(x, 0f, 8f), 0f);
    }

    private static void QuarryArea()
    {
        const string g = "Ocak";
        // The yard's east edge: a wall from the quarry floor up to a 1.5 m parapet, open at the ramp (z 4-8).
        WallLine(new Vector3(56f, 0, 0f), new Vector3(56f, 0, 4f), Quarry, g);
        WallLine(new Vector3(56f, 0, 8f), new Vector3(56f, 0, 42f), Quarry, g);
        // The north edge of the quarry: open where the stairs come down (x 60-62).
        WallLine(new Vector3(56f, 0, 42f), new Vector3(60f, 0, 42f), Quarry, g);
        WallLine(new Vector3(62f, 0, 42f), new Vector3(76f, 0, 42f), Quarry, g);
        Put("01_Mimari/AP_MRD_Duz_G2_Y2", g, new Vector3(61f, Quarry, 42f - 3.2f), 0f);
        Put("10_YerIsareti_Detay/AP_ARC_Rampa_20deg_G2_Y2", g, new Vector3(56f + 5.5f, Quarry, 6f), -90f);

        // Rocks along both edges (the sketch's hatched cliffs): seeded, so a rebuild is the same level.
        var rng = new System.Random(7);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (float z = 1f; z < 41f; z += 2.6f)
        {
            if (z > 3.5f && z < 8.5f) continue; // keep the ramp clear
            Put("04_DisMekan_Silah/AP_DIS_Kaya_Buyuk", g, new Vector3(56.9f + R(0f, 0.8f), Quarry, z), R(0f, 360f), Vector3.one * R(1.4f, 2.2f));
        }
        for (float z = 1f; z < 42f; z += 3f)
        {
            float big = R(2.5f, 3.5f), tall = R(2.5f, 4f), deep = R(2.5f, 3.5f), shift = R(-0.5f, 0.8f), turn = R(0f, 360f);
            if (z > 3f && z < 13f) continue; // the way out to the east stays clear
            Put("04_DisMekan_Silah/AP_DIS_Kaya_Buyuk", g, new Vector3(73.5f + shift, Quarry, z), turn, new Vector3(big, tall, deep));
        }
        // The quarry's east wall, with a shutter in it: the way on (where the sketch's quarry opens out).
        WallLine(new Vector3(76f, 0, 0f), new Vector3(76f, 0, 6f), Quarry, g);
        WallLine(new Vector3(76f, 0, 10f), new Vector3(76f, 0, 42f), Quarry, g);
        ExitGate = Put("09_Hareketli_Hazir/ANM_AP_KepenkKapi", g, new Vector3(76f, Quarry, 8f), 90f);
        ExitGate.name = "Kepenk_Ocak_Cikis";
        for (int i = 0; i < 14; i++)
            Put("04_DisMekan_Silah/AP_DIS_Kaya_Kucuk", g, new Vector3(R(58f, 71f), Quarry, R(2f, 40f)), R(0f, 360f), Vector3.one * R(0.8f, 1.6f));

        // Three crate stacks on the quarry floor.
        foreach (float z in new[] { 30.4f, 19.4f, 8.6f })
        {
            Put("13_Istek_Kutuphane/AP_KSA_Kasa_2", g, new Vector3(60.4f, Quarry, z + 1f), R(-5f, 5f));
            Put("13_Istek_Kutuphane/AP_KSA_Kasa_1.5", g, new Vector3(62.6f, Quarry, z + 1.1f), R(-8f, 8f));
            Put("13_Istek_Kutuphane/AP_KSA_Kasa_1.5", g, new Vector3(60.5f, Quarry, z - 1f), R(-8f, 8f));
            Put("13_Istek_Kutuphane/AP_KSA_Kasa_2", g, new Vector3(62.6f, Quarry, z - 1.1f), R(-5f, 5f));
        }
    }

    private static void River()
    {
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.name = "Dere";
        water.transform.SetParent(root, false);
        water.transform.localPosition = new Vector3(-6f, -0.7f, 28f);
        water.transform.localScale = new Vector3(1.2f, 1f, 6.4f);
        water.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_AP_Karakter");
        // The bank: a low wall along the river where no building stands.
        foreach (var (z0, z1) in new[] { (0f, 13f), (25f, 26f), (38f, 39f), (47f, 56f) })
            WallLineLow(new Vector3(0f, -0.7f, z0), new Vector3(0f, -0.7f, z1), "Dere_Kiyisi");
    }

    private static void Bounds()
    {
        // The open edges get a low wall, so the map ends at something and not at a drop into nothing.
        WallLineLow(new Vector3(0f, 0, 0f), new Vector3(56f, 0, 0f), "Kenar_Duvari");
        WallLineLow(new Vector3(0f, 0, 56f), new Vector3(16f, 0, 56f), "Kenar_Duvari");
        WallLineLow(new Vector3(56f, 0, 56f), new Vector3(76f, 0, 56f), "Kenar_Duvari");
        WallLineLow(new Vector3(76f, 0, 42f), new Vector3(76f, 0, 56f), "Kenar_Duvari");
        // Invisible walls round the map, and a kill volume below it.
        var edges = new[]
        {
            (new Vector3(-0.4f, 4f, 28f), new Vector3(0.8f, 12f, 58f)),
            (new Vector3(76.4f, 4f, 2.75f), new Vector3(0.8f, 12f, 7.5f)),
            (new Vector3(76.4f, 4f, 33.25f), new Vector3(0.8f, 12f, 45.5f)),
            (new Vector3(38f, 4f, -0.4f), new Vector3(78f, 12f, 0.8f)),
            (new Vector3(38f, 4f, 56.4f), new Vector3(78f, 12f, 0.8f)),
        };
        foreach (var (c, s) in edges)
        {
            var wall = new GameObject("Sinir");
            wall.transform.SetParent(Group("Sinirlar"), false);
            wall.transform.localPosition = c;
            wall.AddComponent<BoxCollider>().size = s;
        }
        var kill = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_JamKit/LevelKutuphanesi/00_Level_Kurulumu/LVL_OlumHacmi.prefab"));
        kill.transform.SetParent(Group("Sinirlar"), false);
        kill.transform.localPosition = new Vector3(38f, -14f, 28f);
        kill.transform.localScale = Vector3.one;
        if (kill.TryGetComponent(out BoxCollider box)) box.size = new Vector3(140f, 4f, 120f);
    }

    private static void Gameplay()
    {
        var start = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_JamKit/LevelKutuphanesi/00_Level_Kurulumu/LVL_Level_Baslangici.prefab"));
        start.transform.SetParent(null, false);
        Transform spawn = start.transform.Find("OyuncuGirisi");
        spawn.SetPositionAndRotation(new Vector3(24f, 0f, 3f), Quaternion.Euler(0f, 20f, 0f));
        var director = start.GetComponentInChildren<MusicDirector>();
        if (director != null) director.set = AssetDatabase.LoadAssetAtPath<MusicSet>("Assets/_Game/Audio/Music/MSET_ArkaPlan.asset");
    }

    /// <summary>Everything that does not move is batched; floor tiles on the ground cast no shadow nobody sees.</summary>
    private static void StaticAndShadows()
    {
        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            // Moving things stay dynamic: a batched door leaf stays put while its collider swings open.
            if (r.GetComponentInParent<Animator>(true) != null || r.GetComponentInParent<Pickup>(true) != null
                || r.GetComponentInParent<Door>(true) != null || r.GetComponentInParent<Rigidbody>(true) != null) continue;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, GameObjectUtility.GetStaticEditorFlags(r.gameObject) | StaticEditorFlags.BatchingStatic);
            Mesh mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh != null && mesh.name.StartsWith("SM_ZMN_") && r.bounds.max.y < 0.6f)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
