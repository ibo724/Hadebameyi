using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Scene geometry/physics/lighting profiler and _Game/_JamKit disk-size budget analyzer for
/// WebGL & Windows jam builds.
/// </summary>
public static class JamPerformanceAnalyzer
{
    public const int RecommendedWebGlMaxTriangles = 150000;
    public const int RecommendedMaxShadowLights = 4;
    public const long RecommendedMaxGameBytes = 100L * 1024L * 1024L; // 100 MB raw assets budget

    public sealed class HeavyObject
    {
        public GameObject Target;
        public string Name;
        public int Triangles;
        public int MaterialCount;
        public bool IsStatic;
    }

    public sealed class SceneStats
    {
        public int TotalTriangles;
        public int TotalVertices;
        public int MeshRendererCount;
        public int SkinnedRendererCount;
        public int ActiveLightCount;
        public int ShadowLightCount;
        public int RigidbodyCount;
        public int ParticleSystemCount;
        public readonly List<GameObject> NonConvexDynamicColliders = new List<GameObject>();
        public readonly List<GameObject> StaticBatchCandidates = new List<GameObject>();
        public readonly List<HeavyObject> TopHeavyObjects = new List<HeavyObject>();
    }

    public sealed class AssetEntry
    {
        public string AssetPath;
        public string Category;
        public long Bytes;
    }

    public sealed class BudgetReport
    {
        public long AudioBytes;
        public long TextureBytes;
        public long ModelBytes;
        public long ScenePrefabBytes;
        public long OtherBytes;
        public int FileCount;
        public readonly List<AssetEntry> TopFiles = new List<AssetEntry>();

        public long TotalBytes => AudioBytes + TextureBytes + ModelBytes + ScenePrefabBytes + OtherBytes;
    }

    /// <summary>
    /// True when a mesh GameObject is safe to mark BatchingStatic (not moving, not animated,
    /// not interactive/physics/AI/light-animated).
    /// </summary>
    public static bool IsSafeStaticCandidate(GameObject go)
    {
        if (go == null) return false;
        if (go.GetComponentInParent<Rigidbody>() != null) return false;
        if (go.GetComponentInParent<NavMeshAgent>() != null) return false;
        if (go.GetComponentInParent<EnemyBrain>() != null) return false;
        if (go.GetComponentInParent<PlayerMotor>() != null) return false;
        if (go.GetComponentInParent<Door>() != null) return false;
        if (go.GetComponentInParent<Switch>() != null) return false;
        if (go.GetComponentInParent<PressurePlate>() != null) return false;
        if (go.GetComponentInParent<Carryable>() != null) return false;
        if (go.GetComponentInParent<Pickup>() != null) return false;
        if (go.GetComponentInParent<ExplosiveProp>() != null) return false;
        if (go.GetComponentInParent<TargetDummy>() != null) return false;
        if (go.GetComponentInParent<LightFlicker>() != null) return false;
        if (go.GetComponentInParent<AlarmLight>() != null) return false;
        if (go.GetComponentInParent<Animator>() != null) return false;
        return true;
    }

    public static SceneStats AnalyzeActiveScene()
    {
        var stats = new SceneStats();
        var heavy = new List<HeavyObject>();

        foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (mr == null || !mr.enabled) continue;
            stats.MeshRendererCount++;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            Mesh mesh = mf != null ? mf.sharedMesh : null;
            int tris = mesh != null ? mesh.triangles.Length / 3 : 0;
            int verts = mesh != null ? mesh.vertexCount : 0;
            stats.TotalTriangles += tris;
            stats.TotalVertices += verts;

            bool isStatic = GameObjectUtility.AreStaticEditorFlagsSet(mr.gameObject, StaticEditorFlags.BatchingStatic);
            if (!isStatic && tris >= 12 && IsSafeStaticCandidate(mr.gameObject))
                stats.StaticBatchCandidates.Add(mr.gameObject);

            if (tris > 0)
            {
                heavy.Add(new HeavyObject
                {
                    Target = mr.gameObject,
                    Name = mr.gameObject.name,
                    Triangles = tris,
                    MaterialCount = mr.sharedMaterials.Length,
                    IsStatic = isStatic,
                });
            }
        }

        foreach (SkinnedMeshRenderer smr in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (smr == null || !smr.enabled) continue;
            stats.SkinnedRendererCount++;
            int tris = smr.sharedMesh != null ? smr.sharedMesh.triangles.Length / 3 : 0;
            int verts = smr.sharedMesh != null ? smr.sharedMesh.vertexCount : 0;
            stats.TotalTriangles += tris;
            stats.TotalVertices += verts;
            if (tris > 0)
            {
                heavy.Add(new HeavyObject
                {
                    Target = smr.gameObject,
                    Name = smr.gameObject.name + " (Skinned)",
                    Triangles = tris,
                    MaterialCount = smr.sharedMaterials.Length,
                    IsStatic = false,
                });
            }
        }

        heavy.Sort((a, b) => b.Triangles.CompareTo(a.Triangles));
        for (int i = 0; i < Mathf.Min(15, heavy.Count); i++) stats.TopHeavyObjects.Add(heavy[i]);

        foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!l.enabled) continue;
            stats.ActiveLightCount++;
            if (l.shadows != LightShadows.None) stats.ShadowLightCount++;
        }

        Rigidbody[] rbs = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        stats.RigidbodyCount = rbs.Length;
        foreach (Rigidbody rb in rbs)
        {
            if (rb.isKinematic) continue;
            foreach (MeshCollider mc in rb.GetComponentsInChildren<MeshCollider>(false))
            {
                if (!mc.convex)
                {
                    stats.NonConvexDynamicColliders.Add(mc.gameObject);
                    break;
                }
            }
        }

        stats.ParticleSystemCount = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;
        return stats;
    }

    public static int MarkStaticBatching(IEnumerable<GameObject> candidates)
    {
        int count = 0;
        Undo.SetCurrentGroupName("Statik Batching İşaretle");
        int group = Undo.GetCurrentGroup();
        foreach (GameObject go in candidates)
        {
            if (go == null || !IsSafeStaticCandidate(go)) continue;
            Undo.RecordObject(go, "BatchingStatic işaretle");
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go) | StaticEditorFlags.BatchingStatic;
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            count++;
        }
        Undo.CollapseUndoOperations(group);
        if (count > 0) EditorSceneManager.MarkAllScenesDirty();
        return count;
    }

    public static string CategorizeExtension(string extension)
    {
        if (string.IsNullOrEmpty(extension)) return "Diğer";
        switch (extension.ToLowerInvariant())
        {
            case ".wav":
            case ".ogg":
            case ".mp3":
            case ".flac":
            case ".aif":
                return "Ses";
            case ".png":
            case ".jpg":
            case ".jpeg":
            case ".tga":
            case ".psd":
            case ".exr":
            case ".hdr":
                return "Doku";
            case ".fbx":
            case ".obj":
            case ".glb":
            case ".gltf":
            case ".blend":
            case ".dae":
                return "Model";
            case ".unity":
            case ".prefab":
                return "Sahne/Prefab";
            default:
                return "Diğer";
        }
    }

    public static BudgetReport AnalyzeDiskBudget(params string[] relativeAssetFolders)
    {
        var report = new BudgetReport();
        var entries = new List<AssetEntry>();
        string root = JamStudioStyle.ProjectRoot;

        foreach (string folder in relativeAssetFolders)
        {
            if (string.IsNullOrEmpty(folder)) continue;
            string fullFolder = Path.Combine(root, folder);
            if (!Directory.Exists(fullFolder)) continue;

            foreach (string file in Directory.EnumerateFiles(fullFolder, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                var info = new FileInfo(file);
                long size = info.Length;
                string cat = CategorizeExtension(info.Extension);
                report.FileCount++;

                switch (cat)
                {
                    case "Ses": report.AudioBytes += size; break;
                    case "Doku": report.TextureBytes += size; break;
                    case "Model": report.ModelBytes += size; break;
                    case "Sahne/Prefab": report.ScenePrefabBytes += size; break;
                    default: report.OtherBytes += size; break;
                }

                string rel = file.Substring(root.Length + 1).Replace('\\', '/');
                entries.Add(new AssetEntry { AssetPath = rel, Category = cat, Bytes = size });
            }
        }

        entries.Sort((a, b) => b.Bytes.CompareTo(a.Bytes));
        for (int i = 0; i < Mathf.Min(15, entries.Count); i++) report.TopFiles.Add(entries[i]);
        return report;
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024L) return $"{bytes / (1024.0 * 1024.0):0.00} MB";
        if (bytes >= 1024L) return $"{bytes / 1024.0:0.0} KB";
        return $"{bytes} B";
    }
}
