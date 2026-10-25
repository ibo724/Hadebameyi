using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Shows a lesson's build table as see-through ghosts, or builds it for real as a worked example.</summary>
public static class LDExampleBuilder
{
    public const string GhostRootName = "LD_Hayalet";

    /// <summary>Ghost copies of the rows to trace over: no colliders, no roles, kept out of builds and NavMesh bakes.</summary>
    public static GameObject ShowGhosts(IEnumerable<LDTableRow> rows)
    {
        GameObject root = FindRoot(GhostRootName);
        if (root == null)
        {
            root = new GameObject(GhostRootName) { tag = "EditorOnly" };
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            Undo.RegisterCreatedObjectUndo(root, "LD hayalet göster");
        }
        Material ghost = LDMaterials.Get(LDMaterials.Hayalet);
        foreach (LDTableRow row in rows)
        {
            string name = "Hayalet_" + row.Name;
            if (!row.HasGhost) continue;
            bool marker = row.Scale == Vector3.zero;
            Transform existing = root.transform.Find(name);
            if (existing != null)
            {
                // A later lesson may move or resize the same piece; follow the newest table.
                Undo.RecordObject(existing, "LD hayalet güncelle");
                existing.position = row.Position;
                existing.localScale = marker ? Vector3.one * 0.5f : row.Scale;
                continue;
            }
            GameObject go = GameObject.CreatePrimitive(row.Role == LDRoleType.OyuncuGirisi ? PrimitiveType.Capsule : marker ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(root.transform, false);
            go.transform.position = row.Position;
            go.transform.localScale = marker ? Vector3.one * 0.5f : row.Scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ghost;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Undo.RegisterCreatedObjectUndo(go, "LD hayalet göster");
        }
        return root;
    }

    public static void ClearGhosts()
    {
        GameObject root = FindRoot(GhostRootName);
        if (root != null) Undo.DestroyObjectImmediate(root);
    }

    /// <summary>The finished lesson layout from real, role-tagged ProBuilder pieces under one Arena object.</summary>
    public static GameObject BuildPieces(LDTableRow[] table)
    {
        var root = new GameObject("Arena");
        foreach (LDTableRow row in table)
        {
            GameObject go;
            if (row.Light) go = LDKit.PointLight(row.Name);
            else if (row.Zone.HasValue)
            {
                go = new GameObject(row.Name);
                var zone = go.AddComponent<LDZone>();
                zone.type = row.Zone.Value;
                zone.size = row.Scale;
            }
            else if (row.Role == LDRoleType.OyuncuGirisi) go = LDKit.PlayerCapsule(row.Position);
            else if (row.Role == LDRoleType.Merdiven) go = LDKit.Stairs(row.Name, row.Scale);
            else if (row.Scale == Vector3.zero)
            {
                go = new GameObject(row.Name);
                go.AddComponent<LDRole>().role = row.Role;
            }
            else
            {
                bool cover = row.Role == LDRoleType.AlcakSiper || row.Role == LDRoleType.YuksekSiper;
                go = LDKit.Box(row.Name, row.Scale, row.Role, cover ? LDMaterials.Sari : LDMaterials.Gri);
            }
            go.name = row.Name;
            go.transform.position = row.Position;
            go.transform.SetParent(root.transform, true);
        }
        Undo.RegisterCreatedObjectUndo(root, "LD örnek kur");
        return root;
    }

    /// <summary>Bakes a NavMesh for the scene; with a path the data is saved as an asset so it survives reopening.</summary>
    public static GameObject BakeNavMesh(Scene scene, string assetPath)
    {
        var go = new GameObject("NavMesh");
        SceneManager.MoveGameObjectToScene(go, scene);
        var surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.BuildNavMesh();
        if (!string.IsNullOrEmpty(assetPath))
        {
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
            EditorUtility.SetDirty(surface);
        }
        return go;
    }

    /// <summary>Builds the lesson's finished arena in its own scene, bakes the NavMesh and opens it.</summary>
    public static void BuildExampleScene(LDLesson lesson)
    {
        if (Application.isPlaying || lesson.Table == null || string.IsNullOrEmpty(lesson.ExampleScenePath)) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(lesson.ExampleScenePath) != null
            && !EditorUtility.DisplayDialog("Örnek sahne", "Örnek sahne zaten var. Baştan kurulsun mu? (Örnekte yaptığın değişiklikler kaybolur.)", "Baştan kur", "Var olanı aç"))
        {
            EditorSceneManager.OpenScene(lesson.ExampleScenePath);
            return;
        }

        string folder = System.IO.Path.GetDirectoryName(lesson.ExampleScenePath).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder).Replace('\\', '/'), System.IO.Path.GetFileName(folder));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        BuildPieces(lesson.Table);
        BakeNavMesh(scene, lesson.ExampleScenePath.Replace(".unity", "_NavMesh.asset"));
        lesson.AfterExampleBuilt?.Invoke();
        EditorSceneManager.SaveScene(scene, lesson.ExampleScenePath);
        LDScanService.RequestScan();
    }

    private static GameObject FindRoot(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }
}
