using UnityEditor;
using UnityEngine;

/// <summary>What a showcase room builder gets: its root (room centre at local 0,0,0) and placement helpers.</summary>
public sealed class VitrinContext
{
    public const string LibraryRoot = "Assets/_LevelProject/PrefabKutuphanesi/Prefablar/";
    private const string MaterialRoot = "Assets/_LevelProject/PrefabKutuphanesi/Materyaller/";

    public readonly Transform Root;
    public readonly string Title;
    private readonly bool first, last;

    public VitrinContext(Transform root, string title, bool first, bool last)
    {
        Root = root;
        Title = title;
        this.first = first;
        this.last = last;
    }

    public float Half => VitrinBuilder.RoomSize * 0.5f;

    /// <summary>Greybox material name → palette role, so the showcase wears the active palette.</summary>
    private static readonly (string library, string role)[] RoleOf =
    {
        ("M_LVL_Zemin", "Zemin"), ("M_LVL_Duvar", "Duvar"), ("M_LVL_Metal", "Metal"), ("M_LVL_Tehlike", "Tehlike"),
        ("M_LVL_Esya", "Esya"), ("M_LVL_SiperYuksek", "Siper"), ("M_LVL_SiperAlcak", "Siper"),
        ("M_LVL_Tirmanma", "Vurgu"), ("M_LVL_Pervaz", "Koyu")
    };

    /// <summary>The active palette's material for a greybox material name, else the library material.</summary>
    public static Material Mat(string name)
    {
        Material art = KitArt.Material(name); // AssetPack "Maket-Çizgi" look first
        if (art != null) return art;
        Palette palette = Palette.Active;
        if (palette != null)
            foreach ((string library, string role) in RoleOf)
                if (library == name && PaletteTools.MaterialFor(palette, role) is Material m && m != null) return m;
        return AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + name + ".mat");
    }

    /// <summary>A static box with a collider; position is the box centre in room space.</summary>
    public GameObject Box(string name, Vector3 center, Vector3 size, string material = "M_LVL_Duvar", Transform parent = null)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent != null ? parent : Root, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = Mat(material);
        KitArt.Tile(box.GetComponent<Renderer>(), size);
        GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
        return box;
    }

    /// <summary>Instantiates a prefab-library piece (path relative to Prefablar/, without .prefab).</summary>
    /// <summary>A prefab-library piece; with art (default) its AssetPack twin when one exists.</summary>
    public GameObject Library(string relativePath, Vector3 position, float yaw = 0f, bool art = true)
    {
        if (art)
        {
            GameObject twin = KitArt.LibraryTwin(Root, System.IO.Path.GetFileName(relativePath), position, yaw);
            if (twin != null) return twin;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LibraryRoot + relativePath + ".prefab");
        if (prefab == null)
        {
            Debug.LogWarning("Vitrin: kütüphane parçası yok: " + relativePath);
            return null;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Root);
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return instance;
    }

    /// <summary>Instantiates any prefab asset by full path.</summary>
    public GameObject Prefab(string path, Vector3 position, float yaw = 0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("Vitrin: prefab yok: " + path);
            return null;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Root);
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return instance;
    }

    /// <summary>World-space sign (legacy TextMesh until the UI kit adds a styled font).</summary>
    public GameObject Label(string text, Vector3 position, float yaw = 0f, float size = 0.06f)
    {
        var go = new GameObject("Tabela");
        go.transform.SetParent(Root, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 64;
        mesh.characterSize = size;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = new Color(0.15f, 0.2f, 0.24f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        go.AddComponent<WorldText>(); // hidden behind walls in Play
        return go;
    }

    /// <summary>Floor, walls with 4 m doorways front and back, and the title sign.</summary>
    public void BuildShell()
    {
        float h = Half, wall = 3.5f, t = 0.25f, door = 4f;
        Box("Zemin", new Vector3(0f, -0.1f, 0f), new Vector3(h * 2f, 0.2f, h * 2f), "M_LVL_Zemin");
        Box("Duvar_Sol", new Vector3(-h, wall * 0.5f, 0f), new Vector3(t, wall, h * 2f));
        Box("Duvar_Sag", new Vector3(h, wall * 0.5f, 0f), new Vector3(t, wall, h * 2f));
        float side = (h * 2f - door) * 0.5f;
        foreach (float z in new[] { -h, h })
        {
            bool closed = (z < 0f && first) || (z > 0f && last);
            if (closed)
            {
                Box(z < 0f ? "Duvar_Arka" : "Duvar_On", new Vector3(0f, wall * 0.5f, z), new Vector3(h * 2f, wall, t));
                continue;
            }
            Box("Duvar_" + (z < 0f ? "Arka" : "On") + "_Sol", new Vector3(-h + side * 0.5f, wall * 0.5f, z), new Vector3(side, wall, t));
            Box("Duvar_" + (z < 0f ? "Arka" : "On") + "_Sag", new Vector3(h - side * 0.5f, wall * 0.5f, z), new Vector3(side, wall, t));
        }
        // Other rooms are read through the previous doorway; the first room's sign would be behind
        // the spawn, so it hangs in front of the player instead.
        if (first) Label(Title, new Vector3(0f, 3.05f, -h + 5.5f), 0f, 0.065f);
        else Label(Title, new Vector3(0f, 2.9f, -h + 0.2f), 0f, 0.09f);
    }

    public void BuildCorridor(float length)
    {
        float h = Half, wall = 3.5f, t = 0.25f;
        var z = h + length * 0.5f;
        Box("Koridor_Zemin", new Vector3(0f, -0.1f, z), new Vector3(4f, 0.2f, length), "M_LVL_Zemin");
        Box("Koridor_Sol", new Vector3(-2f, wall * 0.5f, z), new Vector3(t, wall, length));
        Box("Koridor_Sag", new Vector3(2f, wall * 0.5f, z), new Vector3(t, wall, length));
    }
}
