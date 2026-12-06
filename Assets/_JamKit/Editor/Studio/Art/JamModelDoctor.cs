using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Model & Prop fixer (A10): inspects bounds vs player height (1.8 m), pivot offset and triangles,
/// and produces a clean bottom-centred SM_*.prefab with palette Jam/Matte materials, collider,
/// surface tag and optional Carryable physics.
/// </summary>
public static class JamModelDoctor
{
    public enum ColliderKind
    {
        [InspectorName("Kutu (BoxCollider)")] Box,
        [InspectorName("Kapsül (CapsuleCollider)")] Capsule,
        [InspectorName("Dışbükey Mesh (Convex)")] ConvexMesh,
        [InspectorName("Statik Mesh (Non-Convex)")] StaticMesh,
        [InspectorName("Yok")] None,
    }

    public struct Inspection
    {
        public int MeshCount;
        public int TriangleCount;
        public int MaterialSlots;
        public Vector3 Size;
        public float BottomOffsetY;
        public bool HasCollider;
        public bool PivotAtBottom;
        public float PlayerHeightRatio;
    }

    public struct BuildSettings
    {
        public string PropName;
        public string OutputFolder;
        public bool OverrideHeight;
        public float TargetHeight;
        public bool CenterBottomPivot;
        public bool ApplyPaletteMaterial;
        public string PaletteRole;
        public ColliderKind Collider;
        public bool AddSurface;
        public SurfaceType SurfaceType;
        public bool MakeCarryable;
        public float CarryMass;
        public string CarryKey;
    }

    public static Inspection Inspect(GameObject source)
    {
        var report = new Inspection();
        if (source == null) return report;

        bool temporary = !source.scene.IsValid();
        GameObject root = temporary ? Object.Instantiate(source) : source;
        try
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            SkinnedMeshRenderer[] skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);

            report.MeshCount = filters.Length + skinned.Length;
            report.HasCollider = colliders.Length > 0;

            int tris = 0;
            foreach (MeshFilter mf in filters)
                if (mf.sharedMesh != null) tris += mf.sharedMesh.triangles.Length / 3;
            foreach (SkinnedMeshRenderer smr in skinned)
                if (smr.sharedMesh != null) tris += smr.sharedMesh.triangles.Length / 3;
            report.TriangleCount = tris;

            var uniqueMats = new HashSet<Material>();
            bool hasBounds = false;
            Bounds bounds = default;
            foreach (Renderer r in renderers)
            {
                foreach (Material m in r.sharedMaterials)
                    if (m != null) uniqueMats.Add(m);
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else bounds.Encapsulate(r.bounds);
            }
            report.MaterialSlots = uniqueMats.Count;

            if (hasBounds)
            {
                report.Size = bounds.size;
                report.BottomOffsetY = bounds.min.y - root.transform.position.y;
                report.PivotAtBottom = Mathf.Abs(report.BottomOffsetY) <= 0.05f;
                report.PlayerHeightRatio = bounds.size.y / 1.8f;
            }
        }
        finally
        {
            if (temporary) Object.DestroyImmediate(root);
        }
        return report;
    }

    /// <summary>Creates a normalized SM_&lt;Name&gt;.prefab with bottom pivot, palette materials and collider.</summary>
    public static GameObject CreateCleanPropPrefab(GameObject source, BuildSettings settings)
    {
        if (source == null) return null;
        string safe = JamStudioStyle.SanitizeAscii(settings.PropName, source.name);
        if (!safe.StartsWith("SM_")) safe = "SM_" + safe;
        string folder = string.IsNullOrWhiteSpace(settings.OutputFolder) ? "Assets/_Game/Art/Models" : settings.OutputFolder.TrimEnd('/');
        JamKitEditorUtil.EnsureFolder(folder);
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safe}.prefab");

        var root = new GameObject(safe);
        try
        {
            GameObject visual = Object.Instantiate(source, root.transform);
            visual.name = "Model";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            // Remove pre-existing colliders so the normalized root owns physics cleanly.
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            Bounds b = CalculateBounds(visual);
            if (settings.OverrideHeight && settings.TargetHeight > 0.01f && b.size.y > 0.0001f)
            {
                float factor = settings.TargetHeight / b.size.y;
                visual.transform.localScale *= factor;
                b = CalculateBounds(visual);
            }

            if (settings.CenterBottomPivot && b.size.sqrMagnitude > 0f)
            {
                Vector3 shift = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                visual.transform.localPosition += shift;
                b = CalculateBounds(visual);
            }

            if (settings.ApplyPaletteMaterial)
            {
                Material mat = JamStudioStyle.PaletteMaterialOrFallback(settings.PaletteRole);
                if (mat != null)
                {
                    foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                        for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                        r.sharedMaterials = arr;
                    }
                }
            }

            AddCollider(root, visual, b, settings.Collider);

            if (settings.AddSurface)
                root.AddComponent<Surface>().type = settings.SurfaceType;

            if (settings.MakeCarryable)
            {
                var rb = root.AddComponent<Rigidbody>();
                rb.mass = Mathf.Max(0.5f, settings.CarryMass);
                var carry = root.AddComponent<Carryable>();
                carry.key = settings.CarryKey ?? "";
                root.layer = GameLayers.Interactable;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Selection.activeObject = saved;
            EditorGUIUtility.PingObject(saved);
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Bounds CalculateBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static void AddCollider(GameObject root, GameObject visual, Bounds worldBounds, ColliderKind kind)
    {
        Vector3 localCenter = root.transform.InverseTransformPoint(worldBounds.center);
        Vector3 size = worldBounds.size;
        switch (kind)
        {
            case ColliderKind.Box:
                var box = root.AddComponent<BoxCollider>();
                box.center = localCenter;
                box.size = size;
                break;
            case ColliderKind.Capsule:
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = localCenter;
                cap.height = Mathf.Max(size.y, 0.1f);
                cap.radius = Mathf.Max(0.05f, Mathf.Max(size.x, size.z) * 0.5f);
                break;
            case ColliderKind.ConvexMesh:
            case ColliderKind.StaticMesh:
                foreach (MeshFilter mf in visual.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = kind == ColliderKind.ConvexMesh;
                }
                break;
        }
    }
}
