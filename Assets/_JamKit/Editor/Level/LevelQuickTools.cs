using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click level helpers: NavMesh bake, cover points, LD roles for prefab-library pieces,
/// play from where the Scene view looks, and turning a selection into a level section prefab.
/// </summary>
[InitializeOnLoad]
public static class LevelQuickTools
{
    private const string LibraryFolder = "Assets/_LevelProject/PrefabKutuphanesi/Prefablar/";
    /// <summary>AssetPack pieces get roles too, so enemies find cover behind the dressed props.</summary>
    private const string AssetPackFolder = "Assets/_JamKit/AssetPack/Prefabs/";
    private const string PlayHereKey = "JamKit.PlayHere";

    static LevelQuickTools()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    [MenuItem("Tools/Hadebameyi/Level/NavMesh'i bake et", priority = 20)]
    public static void BakeNavMesh()
    {
        LDNavTools.BakeActiveScene(true);
        Debug.Log("NavMesh bake edildi.");
    }

    [MenuItem("Tools/Hadebameyi/Level/Siper noktalarını üret", priority = 21)]
    public static void GenerateCoverPoints()
    {
        LDScanResult scan = LDSceneScanner.Scan();
        GameObject root = LDCoverPointGenerator.Generate(scan.Pieces);
        int count = root != null ? root.transform.childCount : 0;
        Debug.Log($"{count} siper noktası üretildi. Siper parçalarının LD rolü olmalı (Otomatik rol ata).");
    }

    [MenuItem("Tools/Hadebameyi/Level/Kütüphane parçalarına otomatik rol ata", priority = 22)]
    public static void AutoAssignRoles()
    {
        var groups = new Dictionary<LDRoleType, List<GameObject>>();
        int skipped = 0;
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go) || go.GetComponent<LDRole>() != null) continue;
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            if (!path.StartsWith(LibraryFolder) && !path.StartsWith(AssetPackFolder)) continue;
            LDRoleType? role = RoleFor(System.IO.Path.GetFileNameWithoutExtension(path), HeightOf(go));
            if (role == null)
            {
                skipped++;
                continue;
            }
            if (!groups.TryGetValue(role.Value, out List<GameObject> list)) groups[role.Value] = list = new List<GameObject>();
            list.Add(go);
        }
        int total = 0;
        foreach (KeyValuePair<LDRoleType, List<GameObject>> pair in groups) total += LDRoleAssigner.Assign(pair.Value.ToArray(), pair.Key);
        Debug.Log($"{total} parçaya rol verildi, {skipped} parça atlandı (süs/eşya).");
    }

    /// <summary>LD role for a prefab-library piece from its name prefix (and height for crates and barrels).</summary>
    public static LDRoleType? RoleFor(string prefabName, float height)
    {
        string n = prefabName;
        if (n.StartsWith("Pref_AP_")) return null; // ready-made interactive props (doors, carryable crates) are not cover
        if (n.StartsWith("AP_"))
        {
            n = n.Substring(3);
            // AssetPack props that stop bullets: cover by height.
            if (n.StartsWith("SPR_Taktik") || n.StartsWith("KNT_") || n.StartsWith("PLT_Palet") || n.StartsWith("TNK_") || n.StartsWith("ARC_")
                || n.StartsWith("FRK_") || n.StartsWith("MKN_") || n.StartsWith("BLG_Siper") || n.StartsWith("RAF_") || n.StartsWith("OFIS_DosyaDolabi"))
                return height >= 1.8f ? LDRoleType.YuksekSiper : LDRoleType.AlcakSiper;
        }
        if (n.StartsWith("SPR_Alcak") || n.StartsWith("DVR_Yarim") || n.StartsWith("SPR_KumTorbasi")) return LDRoleType.AlcakSiper;
        if (n.StartsWith("SPR_Yuksek") || n.StartsWith("DVR_Bolme") || n.StartsWith("SPR_L") || n.StartsWith("SPR_U")
            || n.StartsWith("SPR_BetonBariyer")) return height >= 1.8f ? LDRoleType.YuksekSiper : LDRoleType.AlcakSiper;
        if (n.StartsWith("KSA_") || n.StartsWith("VRL_")) return height >= 1.8f ? LDRoleType.YuksekSiper : LDRoleType.AlcakSiper;
        if (n.StartsWith("SUT_") || n.StartsWith("DVR_KoseKolonu")) return LDRoleType.Blok;
        if (n.StartsWith("ZMN_") || n.StartsWith("BLK_Seki") || n.StartsWith("PLT_")) return LDRoleType.Zemin;
        if (n.StartsWith("MRD_") || n.StartsWith("RMP_")) return LDRoleType.Merdiven;
        if (n.StartsWith("DVR_")) return LDRoleType.Duvar;
        return null;
    }

    private static float HeightOf(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 0f;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    [MenuItem("Tools/Hadebameyi/Level/Buradan oyna (Scene görünümünün baktığı yer) %#p", priority = 40)]
    public static void PlayHere()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null)
        {
            Debug.LogWarning("Önce bir Scene görünümü aç.");
            return;
        }
        Transform cam = view.camera.transform;
        Vector3 point = view.pivot;
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore))
            point = hit.point;
        if (Physics.Raycast(point + Vector3.up * 1.5f, Vector3.down, out RaycastHit ground, 10f, ~0, QueryTriggerInteraction.Ignore))
            point = ground.point;
        SessionState.SetVector3(PlayHereKey, point);
        SessionState.SetFloat(PlayHereKey + ".yaw", cam.eulerAngles.y);
        SessionState.SetBool(PlayHereKey + ".on", true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PlayHereKey + ".on", false)) return;
        SessionState.SetBool(PlayHereKey + ".on", false);
        Vector3 point = SessionState.GetVector3(PlayHereKey, Vector3.zero);
        float yaw = SessionState.GetFloat(PlayHereKey + ".yaw", 0f);
        // EnteredPlayMode can arrive before the scene's Awake, so wait (up to 5 s) for the player to exist.
        double giveUp = EditorApplication.timeSinceStartup + 5.0;
        void Wait()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Wait;
                return;
            }
            if (PlayerMotor.Current != null)
            {
                EditorApplication.update -= Wait;
                PlayerMotor.Current.Teleport(point + Vector3.up * 0.05f, yaw);
            }
            else if (EditorApplication.timeSinceStartup > giveUp)
            {
                EditorApplication.update -= Wait;
                Debug.LogWarning("Buradan oyna: sahnede oyuncu yok (Oyuncu Doğma Noktası ekle).");
            }
        }
        EditorApplication.update += Wait;
    }

    [MenuItem("Tools/Hadebameyi/Level/Seçimi bölüm prefab'ı yap", priority = 60)]
    public static void SelectionToSection()
    {
        GameObject[] selected = Selection.gameObjects.Where(g => g.scene.IsValid()).ToArray();
        if (selected.Length == 0)
        {
            EditorUtility.DisplayDialog("Bölüm prefab'ı", "Önce sahnede parçaları seç.", "Tamam");
            return;
        }
        string scene = EditorSceneManager.GetActiveScene().name;
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Levels");
        string path = EditorUtility.SaveFilePanelInProject("Bölüm prefab'ı", $"{scene}_Bolum", "prefab",
            "Ad örneği: Level01_Giris (Türkçe karakter ve boşluk yok)", "Assets/_Game/Levels");
        if (string.IsNullOrEmpty(path)) return;
        MakeSection(selected, path);
    }

    /// <summary>Parents the objects under a new root at their centre and saves it as a connected prefab.</summary>
    public static GameObject MakeSection(GameObject[] objects, string path)
    {
        Bounds b = new Bounds(objects[0].transform.position, Vector3.zero);
        foreach (GameObject g in objects) b.Encapsulate(g.transform.position);
        var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        Undo.RegisterCreatedObjectUndo(root, "Bölüm prefab'ı");
        root.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (GameObject g in objects) Undo.SetTransformParent(g.transform, root.transform, "Bölüm prefab'ı");
        GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.UserAction);
        Selection.activeGameObject = root;
        return prefab;
    }
}
