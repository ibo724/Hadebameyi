using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>One-click NavMesh bake for the lesson scenes.</summary>
public static class LDNavTools
{
    /// <summary>Rebuilds every NavMesh Surface in the active scene, adding one when there is none.
    /// With saveAsset the data is stored next to a saved scene so it survives reopening.</summary>
    public static NavMeshSurface[] BakeActiveScene(bool saveAsset = true)
    {
        Scene scene = SceneManager.GetActiveScene();
        NavMeshSurface[] surfaces = System.Array.FindAll(Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None), s => s.gameObject.scene == scene);
        if (surfaces.Length == 0)
            surfaces = new[] { LDExampleBuilder.BakeNavMesh(scene, null).GetComponent<NavMeshSurface>() };
        else
            foreach (NavMeshSurface surface in surfaces) surface.BuildNavMesh();

        if (saveAsset && !string.IsNullOrEmpty(scene.path))
        {
            string folder = Path.GetDirectoryName(scene.path).Replace('\\', '/');
            for (int i = 0; i < surfaces.Length; i++)
            {
                string path = $"{folder}/{scene.name}_NavMesh{(i == 0 ? "" : i.ToString())}.asset";
                AssetDatabase.DeleteAsset(path);
                if (surfaces[i].navMeshData == null) continue;   // nothing to bake (no geometry)
                AssetDatabase.CreateAsset(surfaces[i].navMeshData, path);
                EditorUtility.SetDirty(surfaces[i]);
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }
        LDScanService.RequestScan();
        return surfaces;
    }
}
