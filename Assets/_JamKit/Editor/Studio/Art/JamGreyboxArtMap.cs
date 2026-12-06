using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Greybox-to-Art mapping asset (A3): pairs greybox library prefabs or material keywords with
/// palette Jam/Matte materials or final art prefabs so artists can theme a whole level in one click.
/// </summary>
[CreateAssetMenu(fileName = "MAP_GreyboxSanat", menuName = "Hadebameyi/Greybox-Sanat Eşlemesi")]
public sealed class JamGreyboxArtMap : ScriptableObject
{
    [Serializable]
    public sealed class MaterialRule
    {
        [Tooltip("Kaynak malzeme adında geçen kelime (ör. Duvar, Zemin, Metal, Siper).")]
        public string materialKeyword = "Duvar";
        [Tooltip("Etkin paletteki hedef rol (ör. Duvar, Zemin, Siper, Metal, Vurgu).")]
        public string paletteRole = "Duvar";
        [Tooltip("Doluysa palet malzemesi yerine doğrudan bu malzeme atanır.")]
        public Material overrideMaterial;
    }

    [Serializable]
    public sealed class PrefabRule
    {
        public GameObject greyboxPrefab;
        public GameObject artPrefab;
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
    }

    public MaterialRule[] materialRules = DefaultRules();
    public PrefabRule[] prefabRules = new PrefabRule[0];

    public static MaterialRule[] DefaultRules() => new[]
    {
        new MaterialRule { materialKeyword = "Zemin", paletteRole = "Zemin" },
        new MaterialRule { materialKeyword = "Duvar", paletteRole = "Duvar" },
        new MaterialRule { materialKeyword = "Tavan", paletteRole = "Ikincil_Duvar" },
        new MaterialRule { materialKeyword = "Siper", paletteRole = "Siper" },
        new MaterialRule { materialKeyword = "Bariyer", paletteRole = "Siper" },
        new MaterialRule { materialKeyword = "Metal", paletteRole = "Metal" },
        new MaterialRule { materialKeyword = "Kasa", paletteRole = "Esya" },
        new MaterialRule { materialKeyword = "Ahsap", paletteRole = "Esya" },
        new MaterialRule { materialKeyword = "Varil", paletteRole = "Tehlike" },
        new MaterialRule { materialKeyword = "Kirmizi", paletteRole = "Tehlike" },
        new MaterialRule { materialKeyword = "Vurgu", paletteRole = "Vurgu" },
        new MaterialRule { materialKeyword = "Koyu", paletteRole = "Koyu" },
        new MaterialRule { materialKeyword = "Merdiven", paletteRole = "Ikincil_Duvar" },
        new MaterialRule { materialKeyword = "Kapi", paletteRole = "Metal" },
    };

    /// <summary>Matches a greybox material name to the best palette role.</summary>
    public static string InferPaletteRole(string materialName, string objectName, MaterialRule[] rules = null)
    {
        MaterialRule[] activeRules = rules != null && rules.Length > 0 ? rules : DefaultRules();
        string combined = $"{materialName} {objectName}".ToLowerInvariant();
        foreach (MaterialRule rule in activeRules)
        {
            if (rule == null || string.IsNullOrWhiteSpace(rule.materialKeyword)) continue;
            if (combined.Contains(rule.materialKeyword.Trim().ToLowerInvariant()))
                return rule.paletteRole;
        }
        return "Duvar";
    }

    /// <summary>
    /// Applies active palette Jam/Matte materials to M_LVL_* / Default-Material renderers in the
    /// scene or selection. Supports full Unity Undo.
    /// </summary>
    public static int ApplyPaletteTheme(Palette palette, bool selectionOnly, bool includeDefaultMaterial, JamGreyboxArtMap map = null)
    {
        if (palette == null) return 0;
        PaletteTools.Generate(palette);

        Renderer[] targets = selectionOnly
            ? CollectSelectedRenderers()
            : UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

        MaterialRule[] rules = map != null && map.materialRules != null && map.materialRules.Length > 0
            ? map.materialRules
            : DefaultRules();

        int changedRenderers = 0;
        Undo.SetCurrentGroupName("Greybox'a Palet Teması Uygula");
        int group = Undo.GetCurrentGroup();

        foreach (Renderer r in targets)
        {
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            if (r.GetComponent<TextMesh>() != null || r.GetComponent<WorldText>() != null) continue;

            Material[] mats = r.sharedMaterials;
            bool modified = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material src = mats[i];
                bool isDefault = src == null || src.name.StartsWith("Default-Material") || src.name == "Lit";
                bool isLibrary = src != null && (src.name.StartsWith("M_LVL_") || src.name.StartsWith("LD_"));
                bool alreadyMapped = selectionOnly && src != null && src.shader != null && src.shader.name == "Jam/Matte";
                if (!isLibrary && !(includeDefaultMaterial && isDefault) && !alreadyMapped) continue;

                Material replacement = ResolveMaterial(palette, src != null ? src.name : "", r.gameObject.name, rules);
                if (replacement != null && replacement != src)
                {
                    mats[i] = replacement;
                    modified = true;
                }
            }

            if (modified)
            {
                Undo.RecordObject(r, "Palet malzemesi ata");
                r.sharedMaterials = mats;
                changedRenderers++;
            }
        }

        Undo.CollapseUndoOperations(group);
        if (changedRenderers > 0) EditorSceneManager.MarkAllScenesDirty();
        return changedRenderers;
    }

    private static Material ResolveMaterial(Palette palette, string matName, string objName, MaterialRule[] rules)
    {
        string combined = $"{matName} {objName}".ToLowerInvariant();
        foreach (MaterialRule rule in rules)
        {
            if (rule == null || string.IsNullOrWhiteSpace(rule.materialKeyword)) continue;
            if (!combined.Contains(rule.materialKeyword.Trim().ToLowerInvariant())) continue;
            if (rule.overrideMaterial != null) return rule.overrideMaterial;
            Material m = PaletteTools.MaterialFor(palette, rule.paletteRole);
            if (m != null) return m;
        }
        return PaletteTools.MaterialFor(palette, "Duvar") ?? PaletteTools.MaterialFor(palette, "Zemin");
    }

    /// <summary>Replaces greybox prefab instances matching this map with their final art prefabs.</summary>
    public static int SwapPrefabs(JamGreyboxArtMap map, bool selectionOnly)
    {
        if (map == null || map.prefabRules == null || map.prefabRules.Length == 0) return 0;
        var lookup = new Dictionary<GameObject, PrefabRule>();
        foreach (PrefabRule rule in map.prefabRules)
            if (rule != null && rule.greyboxPrefab != null && rule.artPrefab != null)
                lookup[rule.greyboxPrefab] = rule;
        if (lookup.Count == 0) return 0;

        GameObject[] candidates = selectionOnly
            ? Selection.gameObjects
            : UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);

        int swapped = 0;
        Undo.SetCurrentGroupName("Greybox Prefab Değiştir");
        int group = Undo.GetCurrentGroup();

        foreach (GameObject go in candidates)
        {
            if (go == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (source == null || !lookup.TryGetValue(source, out PrefabRule rule)) continue;

            Transform parent = go.transform.parent;
            Vector3 pos = go.transform.position + go.transform.rotation * rule.positionOffset;
            Quaternion rot = go.transform.rotation * Quaternion.Euler(rule.rotationOffset);
            Vector3 scale = go.transform.localScale;
            int sibling = go.transform.GetSiblingIndex();

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(rule.artPrefab, parent);
            if (instance == null) continue;
            Undo.RegisterCreatedObjectUndo(instance, "Sanat prefabı oluştur");
            instance.transform.SetPositionAndRotation(pos, rot);
            instance.transform.localScale = scale;
            instance.transform.SetSiblingIndex(sibling);

            // Preserve LDRole if present on greybox
            LDRole oldRole = go.GetComponent<LDRole>();
            if (oldRole != null && instance.GetComponent<LDRole>() == null)
            {
                LDRole newRole = Undo.AddComponent<LDRole>(instance);
                newRole.role = oldRole.role;
            }

            Undo.DestroyObjectImmediate(go);
            swapped++;
        }

        Undo.CollapseUndoOperations(group);
        if (swapped > 0) EditorSceneManager.MarkAllScenesDirty();
        return swapped;
    }

    private static Renderer[] CollectSelectedRenderers()
    {
        var set = new HashSet<Renderer>();
        foreach (GameObject go in Selection.gameObjects)
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                set.Add(r);
        var arr = new Renderer[set.Count];
        set.CopyTo(arr);
        return arr;
    }
}
