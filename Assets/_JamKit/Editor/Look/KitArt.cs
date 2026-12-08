using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The kit's generated scenes (Vitrin, example scenes) wear Antigravity's "Maket-Çizgi" AssetPack style:
/// greybox materials become the M_AP_* materials, prefab-library pieces become their AssetPack twins
/// (the art map, then fallbacks for pieces it lacks), and pickups, buttons and doors get AssetPack models.
/// Turn Styled off to build the plain greybox again.
/// </summary>
public static class KitArt
{
    public const string Pack = "Assets/_JamKit/AssetPack/";
    private const string ArtMapPath = Pack + "MAP_KutuphaneToAssetPack.asset";

    /// <summary>Build scenes in the AssetPack style (false: plain greybox).</summary>
    public static bool Styled = true;

    private static readonly Dictionary<string, string> MaterialFor = new Dictionary<string, string>
    {
        { "M_LVL_Zemin", "M_AP_Zemin" }, { "M_LVL_Duvar", "M_AP_Duvar" }, { "M_LVL_Metal", "M_AP_Metal" },
        { "M_LVL_Tehlike", "M_AP_Tehlike" }, { "M_LVL_Esya", "M_AP_Esya" }, { "M_LVL_SiperYuksek", "M_AP_Siper" },
        { "M_LVL_SiperAlcak", "M_AP_Siper" }, { "M_LVL_Tirmanma", "M_AP_Vurgu" }, { "M_LVL_Pervaz", "M_AP_Koyu" },
    };

    /// <summary>
    /// Library pieces the art map does not cover yet, and the AssetPack piece standing in for them (scaled).
    /// Antigravity is asked for exact-size pieces; until then these are close in size and role.
    /// </summary>
    private static readonly Dictionary<string, (string art, Vector3 scale)> Fallbacks = new Dictionary<string, (string, Vector3)>
    {
        { "SPR_AlcakInce_2m", ("Prefabs/02_Siper_Endustriyel/AP_SPR_TaktikSiper_2m", Vector3.one) },
        { "SPR_AlcakInce_4m", ("Prefabs/02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", new Vector3(1.31f, 1f, 1f)) },
        { "SPR_Alcak_1m", ("Prefabs/02_Siper_Endustriyel/AP_KSA_Kasa_1m", Vector3.one) },
        { "KSA_Kasa_1.5", ("Prefabs/02_Siper_Endustriyel/AP_KSA_Kasa_1m", Vector3.one * 1.5f) },
        { "KSA_Kasa_2", ("Prefabs/02_Siper_Endustriyel/AP_KSA_Kasa_1m", Vector3.one * 2f) },
        { "KSA_Yigin_2Kat", ("Prefabs/02_Siper_Endustriyel/AP_KSA_Kasa_1m", new Vector3(1f, 2f, 1f)) },
        { "VRL_Grup_3", ("Prefabs/02_Siper_Endustriyel/AP_VRL_Varil", new Vector3(1.6f, 1f, 1.6f)) },
    };

    private static JamGreyboxArtMap map;

    /// <summary>The AssetPack material for a greybox material name, or null.</summary>
    public static Material Material(string greyboxName)
    {
        if (!Styled || !MaterialFor.TryGetValue(greyboxName, out string art)) return null;
        return AssetDatabase.LoadAssetAtPath<Material>($"{Pack}Materials/{art}.mat");
    }

    /// <summary>Tiles an AssetPack material's texture on a scaled box (about one repeat per 2 m on its big faces).</summary>
    public static void Tile(Renderer r, Vector3 size)
    {
        if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty("_BaseMap") || r.sharedMaterial.GetTexture("_BaseMap") == null) return;
        float a = Mathf.Max(size.x, size.z), b = size.y < Mathf.Min(size.x, size.z) ? Mathf.Min(size.x, size.z) : size.y;
        var block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetVector("_BaseMap_ST", new Vector4(Mathf.Max(1f, a * 0.5f), Mathf.Max(1f, b * 0.5f), 0f, 0f));
        r.SetPropertyBlock(block);
    }

    /// <summary>The AssetPack twin of a prefab-library piece (art map, then fallbacks), placed like it. Null when there is none.</summary>
    public static GameObject LibraryTwin(Transform parent, string libraryPrefabName, Vector3 position, float yaw)
    {
        if (!Styled) return null;
        if (map == null) map = AssetDatabase.LoadAssetAtPath<JamGreyboxArtMap>(ArtMapPath);
        GameObject art = null;
        Vector3 offset = Vector3.zero, turn = Vector3.zero, scale = Vector3.one;
        if (map != null)
            foreach (JamGreyboxArtMap.PrefabRule rule in map.prefabRules)
                if (rule.greyboxPrefab != null && rule.artPrefab != null && rule.greyboxPrefab.name == libraryPrefabName)
                {
                    art = rule.artPrefab;
                    offset = rule.positionOffset;
                    turn = rule.rotationOffset;
                    break;
                }
        if (art == null && Fallbacks.TryGetValue(libraryPrefabName, out (string path, Vector3 scale) fallback))
        {
            art = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}{fallback.path}.prefab");
            scale = fallback.scale;
        }
        if (art == null) return null;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(art, parent);
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        instance.transform.localPosition = position + rotation * offset;
        instance.transform.localRotation = rotation * Quaternion.Euler(turn);
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale, scale);
        return instance;
    }

    /// <summary>
    /// An AssetPack model as a dumb look under parent (no colliders, no scripts), scaled so its longest side is
    /// size metres (0 keeps its own size) and standing on parent's origin. Null when the model is missing.
    /// </summary>
    public static GameObject Look(Transform parent, string packPath, float size = 0f, bool sitOnOrigin = true)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}{packPath}.prefab");
        if (!Styled || prefab == null) return null;
        var look = (GameObject)Object.Instantiate(prefab, parent, false);
        look.name = "Gorunum_" + prefab.name;
        foreach (Collider c in look.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (MonoBehaviour m in look.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
        foreach (Animator a in look.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        Bounds b = BoundsOf(look);
        if (size > 0f)
        {
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (longest > 0.001f) look.transform.localScale *= size / longest;
            b = BoundsOf(look);
        }
        if (sitOnOrigin) look.transform.position += parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        return look;
    }

    // ---- Dressing pass: after a generated scene is built ----

    /// <summary>Dresses the greybox pickups, buttons and doors under root in AssetPack models (names tell them apart).</summary>
    public static void Dress(Transform root)
    {
        if (!Styled || root == null) return;
        foreach (Pickup p in root.GetComponentsInChildren<Pickup>(true)) DressPickup(p);
        foreach (Interactable i in root.GetComponentsInChildren<Interactable>(true)) DressButton(i);
        foreach (Door d in root.GetComponentsInChildren<Door>(true)) DressDoor(d);
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Masa_") && t.GetComponent<Renderer>() != null) DressTable(t);
    }

    /// <summary>A greybox table box ("Masa_...") wears the AssetPack office desk, stretched to it.</summary>
    private static void DressTable(Transform table)
    {
        GameObject look = Look(table, "Prefabs/03_Ofis_Etkilesim/AP_OFIS_Masa", 0f, false);
        if (look == null) return;
        FitInto(look, table);
        HideBox(table.gameObject);
    }

    private static void DressPickup(Pickup p)
    {
        Transform box = p.transform.Find("Gorsel");
        if (box == null) return;
        GameObject look = null;
        switch (p.kind)
        {
            case PickupKind.Ammo: look = Look(p.transform, "Prefabs/03_Ofis_Etkilesim/AP_EQP_CephaneSandigi", 0.55f, false); break;
            case PickupKind.Health: look = Look(p.transform, "Prefabs/03_Ofis_Etkilesim/AP_EQP_IlkyardimCantasi", 0.5f, false); break;
            case PickupKind.Battery: look = Look(p.transform, "Prefabs/03_Ofis_Etkilesim/AP_ETK_EnerjiPili", 0.4f, false); break;
            case PickupKind.Item:
                if (p.item != null && p.item.name.Contains("Kart")) look = Look(p.transform, "Prefabs/03_Ofis_Etkilesim/AP_EQP_AnahtarKarti", 0.35f, false);
                break;
            case PickupKind.Weapon:
                if (p.weapon != null && p.weapon.model != null) look = Look(p.transform, p.weapon.model, 0f, false);
                break;
        }
        if (look == null) return;
        Center(look, p.transform.position);
        HideBox(box.gameObject);
    }

    /// <summary>A pressable button on a greybox stand ("Kaide_" + name): the stand becomes a small control terminal.</summary>
    private static void DressButton(Interactable button)
    {
        Transform parent = button.transform.parent;
        Transform stand = parent != null ? parent.Find("Kaide_" + button.name) : null;
        if (stand == null) return;
        var anchor = new GameObject("Terminal").transform;
        anchor.SetParent(parent, false);
        anchor.position = new Vector3(stand.position.x, stand.position.y - stand.lossyScale.y * 0.5f, stand.position.z);
        anchor.rotation = Quaternion.Euler(0f, 180f, 0f) * parent.rotation;
        if (Look(anchor, "Prefabs/03_Ofis_Etkilesim/AP_ETK_KontrolTerminali", 1.05f) != null) HideBox(stand.gameObject);
    }

    /// <summary>A greybox door panel ("Kanat") wears the AssetPack sliding or hinged door, stretched to the panel.</summary>
    private static void DressDoor(Door door)
    {
        if (door.panel == null || door.panel.name != "Kanat" || door.panel.GetComponent<Renderer>() == null) return;
        string model = door.motion == DoorMotion.Sliding ? "Prefabs/01_Mimari/AP_KPI_Surgulu_1.5x2.5" : "Prefabs/01_Mimari/AP_KPI_Kanat_Tek_1.5x2.5";
        GameObject look = Look(door.panel, model, 0f, false);
        if (look == null) return;
        FitInto(look, door.panel);
        HideBox(door.panel.gameObject);
    }

    public static GameObject Look(Transform parent, GameObject prefab, float size, bool sitOnOrigin)
    {
        if (prefab == null) return null;
        string path = AssetDatabase.GetAssetPath(prefab);
        return path.StartsWith(Pack) ? Look(parent, path.Substring(Pack.Length).Replace(".prefab", ""), size, sitOnOrigin) : null;
    }

    private static void Center(GameObject look, Vector3 at)
    {
        Bounds b = BoundsOf(look);
        look.transform.position += at - b.center;
    }

    /// <summary>Stretches a look to fill a unit box's volume (the box's own scale gives the size).</summary>
    private static void FitInto(GameObject look, Transform box)
    {
        look.transform.localRotation = Quaternion.identity;
        look.transform.localScale = Vector3.one;
        look.transform.localPosition = Vector3.zero;
        Bounds b = BoundsOf(look);
        Vector3 size = box.InverseTransformVector(b.size);
        size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        look.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, size.x), 1f / Mathf.Max(0.001f, size.y), 1f / Mathf.Max(0.001f, size.z));
        b = BoundsOf(look);
        look.transform.position += box.position - b.center;
    }

    /// <summary>Hides a greybox look (its collider keeps working).</summary>
    public static void HideBox(GameObject box)
    {
        if (box != null && box.TryGetComponent(out Renderer r)) r.enabled = false;
    }

    private static Bounds BoundsOf(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
