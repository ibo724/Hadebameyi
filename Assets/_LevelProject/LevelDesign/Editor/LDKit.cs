using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.SceneManagement;

public enum LDKitShape { Kutu, KapiliDuvar, Merdiven, OyuncuGirisi, DusmanGirisi, Bolge, Isik }

/// <summary>A ready-made greybox piece at lesson metrics.</summary>
public sealed class LDKitPart
{
    public string Id, Label, Description;
    public LDKitShape Shape;
    public Vector3 Size;
    public LDRoleType Role;
    public string Material = LDMaterials.Gri;
    /// <summary>Floors sit with their top at floor level; everything else stands on it.</summary>
    public bool TopAtFloor;
    /// <summary>For pacing zones: the LDZone type created instead of a role-tagged piece.</summary>
    public LDZoneType? Zone;
}

/// <summary>Creates metric-correct, role-tagged ProBuilder pieces where the Scene view is looking.</summary>
public static class LDKit
{
    public const float Grid = 0.5f;
    public const float DoorWidth = 2f, DoorHeight = 2.5f;

    public static readonly LDKitPart[] Parts =
    {
        new LDKitPart { Id = "zemin", Label = "Zemin 10×10", Description = "Üst yüzeyi bulunduğun zemin seviyesine oturur.", Shape = LDKitShape.Kutu, Size = new Vector3(10, 0.2f, 10), Role = LDRoleType.Zemin, TopAtFloor = true },
        new LDKitPart { Id = "duvar", Label = "Duvar 4 m", Description = "4 m uzun, 4 m yüksek, 0,5 m kalın.", Shape = LDKitShape.Kutu, Size = new Vector3(4, 4, 0.5f), Role = LDRoleType.Duvar },
        new LDKitPart { Id = "kisa-duvar", Label = "Duvar 2 m", Description = "Köşeleri ve boşlukları kapatmak için.", Shape = LDKitShape.Kutu, Size = new Vector3(2, 4, 0.5f), Role = LDRoleType.Duvar },
        new LDKitPart { Id = "kapili-duvar", Label = "Kapılı duvar", Description = "4 m duvar, ortasında 2 × 2,5 m kapı ve lento.", Shape = LDKitShape.KapiliDuvar, Size = new Vector3(4, 4, 0.5f), Role = LDRoleType.Duvar },
        new LDKitPart { Id = "alcak-siper", Label = "Alçak siper", Description = "Bel hizası (1 m): iki taraf da üstünden ateş eder.", Shape = LDKitShape.Kutu, Size = new Vector3(3, 1, 0.5f), Role = LDRoleType.AlcakSiper, Material = LDMaterials.Sari },
        new LDKitPart { Id = "yuksek-siper", Label = "Yüksek siper", Description = "2 m: arkasındakini tamamen saklar, yanından bakılır.", Shape = LDKitShape.Kutu, Size = new Vector3(2, 2, 0.5f), Role = LDRoleType.YuksekSiper, Material = LDMaterials.Sari },
        new LDKitPart { Id = "kolon", Label = "Kolon", Description = "1 × 1 m, tavana kadar. Küçük döngüler ve yan siper için.", Shape = LDKitShape.Kutu, Size = new Vector3(1, 4, 1), Role = LDRoleType.Blok },
        new LDKitPart { Id = "orta-blok", Label = "Orta blok", Description = "5 × 6 m: etrafında döngü kurulan arena kalbi.", Shape = LDKitShape.Kutu, Size = new Vector3(5, 4, 6), Role = LDRoleType.Blok },
        new LDKitPart { Id = "platform", Label = "Platform 1 m", Description = "4 × 4 m, 1 m yüksek. Yükseklik avantajı için.", Shape = LDKitShape.Kutu, Size = new Vector3(4, 1, 4), Role = LDRoleType.Zemin },
        new LDKitPart { Id = "platform-2m", Label = "Platform 2 m", Description = "3,5 × 4 m balkon; 2 m merdivenle çıkılır (Ders 5).", Shape = LDKitShape.Kutu, Size = new Vector3(3.5f, 2, 4), Role = LDRoleType.Zemin },
        new LDKitPart { Id = "merdiven",Label = "Merdiven 2 m", Description = "2 m genişlik, 2 m çıkış, 3,5 m derinlik (~30°).", Shape = LDKitShape.Merdiven, Size = new Vector3(2, 2, 3.5f), Role = LDRoleType.Merdiven },
        new LDKitPart { Id = "oyuncu-girisi", Label = "Oyuncu girişi", Description = "ScaleRef kapsülü. Play'de oyuncu burada başlar; sahnede tek olur.", Shape = LDKitShape.OyuncuGirisi, Size = new Vector3(1, 2, 1), Role = LDRoleType.OyuncuGirisi, Material = LDMaterials.Kirmizi },
        new LDKitPart { Id = "dusman-girisi", Label = "Düşman girişi", Description = "Düşmanın geleceği boş işaret.", Shape = LDKitShape.DusmanGirisi, Size = Vector3.zero, Role = LDRoleType.DusmanGirisi },
        new LDKitPart { Id = "isik", Label = "Işık", Description = "3 m yükseklikte nokta ışık (8 m menzil). Kapıların ve çıkışın yanına koy.", Shape = LDKitShape.Isik, Size = new Vector3(0, 6, 0) },
        new LDKitPart { Id = "yer-isareti", Label = "Yer işareti (kule)", Description = "1 × 6 × 1 m kırmızı kule: duvarların üstünden görünür, oyuncu yönünü bulur.", Shape = LDKitShape.Kutu, Size = new Vector3(1, 6, 1), Role = LDRoleType.YerIsareti, Material = LDMaterials.Kirmizi },
        new LDKitPart { Id = "bolge-baslangic",Label = "Bölge: Başlangıç", Description = "Kritik yolun başladığı yer (Ders 4).", Shape = LDKitShape.Bolge, Size = new Vector3(2, 3, 2), Zone = LDZoneType.Baslangic },
        new LDKitPart { Id = "bolge-gerilim", Label = "Bölge: Gerilim", Description = "Koridor, sesler, ipuçları: çatışmadan önceki gerginlik.", Shape = LDKitShape.Bolge, Size = new Vector3(2, 3, 8), Zone = LDZoneType.Gerilim },
        new LDKitPart { Id = "bolge-catisma", Label = "Bölge: Çatışma", Description = "Arena. Kutuyu Inspector'da (LD Bölge → Size) arenaya göre büyüt.", Shape = LDKitShape.Bolge, Size = new Vector3(12, 4, 12), Zone = LDZoneType.Catisma },
        new LDKitPart { Id = "bolge-dinlenme", Label = "Bölge: Dinlenme", Description = "Nefes, ödül ve hikâye alanı.", Shape = LDKitShape.Bolge, Size = new Vector3(6, 3, 6), Zone = LDZoneType.Dinlenme },
        new LDKitPart { Id = "bolge-cikis", Label = "Bölge: Çıkış", Description = "Kritik yolun bittiği yer.", Shape = LDKitShape.Bolge, Size = new Vector3(2, 3, 2), Zone = LDZoneType.Cikis }
    };

    public static float Snap(float v) => Mathf.Round(v / Grid) * Grid;

    /// <summary>Where the piece's centre goes: snapped to the grid, standing on (or flush with) the floor.</summary>
    public static Vector3 PlacementCenter(LDKitPart part, Vector3 pivot, float floorTop)
    {
        float y = part.TopAtFloor ? floorTop - part.Size.y / 2f : floorTop + part.Size.y / 2f;
        return new Vector3(Snap(pivot.x), y, Snap(pivot.z));
    }

    /// <summary>Top of whatever collider lies below the point; 0 when nothing does.</summary>
    public static float FloorTopAt(Vector3 point)
    {
        Physics.SyncTransforms();
        return Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? hit.point.y : 0f;
    }

    /// <summary>Builds the piece, puts it under the scene's Arena object when there is one, and registers Undo.</summary>
    public static GameObject Create(LDKitPart part, Vector3 pivot, float floorTop)
    {
        Vector3 center = PlacementCenter(part, pivot, floorTop);
        GameObject go;
        switch (part.Shape)
        {
            case LDKitShape.KapiliDuvar: go = DoorWall(part); break;
            case LDKitShape.Merdiven: go = Stair(part); break;
            case LDKitShape.OyuncuGirisi: return PlayerStart(part, center);
            case LDKitShape.DusmanGirisi:
                go = new GameObject("Dusman_Girisi");
                go.AddComponent<LDRole>().role = part.Role;
                break;
            case LDKitShape.Isik: go = PointLight(part.Id); break;
            case LDKitShape.Bolge:
                go = new GameObject(part.Id);
                var zone = go.AddComponent<LDZone>();
                zone.type = part.Zone ?? LDZoneType.Gerilim;
                zone.size = part.Size;
                break;
            default: go = Box(part.Id, part.Size, part.Role, part.Material); break;
        }
        go.name = part.Label;
        go.transform.position = center;
        Transform arena = ArenaRoot();
        if (arena != null) go.transform.SetParent(arena, true);
        Undo.RegisterCreatedObjectUndo(go, "LD parça ekle");
        return go;
    }

    public static void SnapToGrid(GameObject[] targets)
    {
        foreach (GameObject go in targets)
        {
            Undo.RecordObject(go.transform, "LD grid'e oturt");
            Vector3 p = go.transform.position;
            go.transform.position = new Vector3(Snap(p.x), p.y, Snap(p.z));
        }
    }

    public static void Rotate90(GameObject[] targets)
    {
        foreach (GameObject go in targets)
        {
            Undo.RecordObject(go.transform, "LD 90° döndür");
            go.transform.Rotate(0f, 90f, 0f, Space.World);
        }
    }

    public static GameObject Box(string name, Vector3 size, LDRoleType role, string material)
    {
        ProBuilderMesh pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        return Finish(pb, name, role, material);
    }

    private static GameObject Stair(LDKitPart part) => Stairs(part.Id, part.Size, part.Material);

    /// <summary>A warm point light for doors and exits.</summary>
    public static GameObject PointLight(string name)
    {
        var go = new GameObject(name);
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 8f;
        light.intensity = 2f;
        light.color = new Color(1f, 0.85f, 0.6f);
        return go;
    }

    /// <summary>ProBuilder stairs with 0.2 m steps, rising towards +Z.</summary>
    public static GameObject Stairs(string name, Vector3 size, string material = LDMaterials.Gri)
    {
        int steps = Mathf.Max(1, Mathf.RoundToInt(size.y / 0.2f));
        ProBuilderMesh pb = ShapeGenerator.GenerateStair(PivotLocation.Center, size, steps, true);
        return Finish(pb, name, LDRoleType.Merdiven, material);
    }

    private static GameObject Finish(ProBuilderMesh pb, string name, LDRoleType role, string material)
    {
        GameObject go = pb.gameObject;
        go.name = name;
        pb.ToMesh();
        pb.Refresh();
        go.GetComponent<MeshRenderer>().sharedMaterial = LDMaterials.Get(material);
        go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        go.AddComponent<LDRole>().role = role;
        return go;
    }

    // Two wall halves and a lintel; the lintel carries the door role.
    private static GameObject DoorWall(LDKitPart part)
    {
        var root = new GameObject(part.Label);
        float side = (part.Size.x - DoorWidth) / 2f;
        float sideOffset = (DoorWidth + side) / 2f;
        float lintelHeight = part.Size.y - DoorHeight;
        Child(Box("Duvar_Sol", new Vector3(side, part.Size.y, part.Size.z), LDRoleType.Duvar, LDMaterials.Gri), root, new Vector3(-sideOffset, 0, 0));
        Child(Box("Duvar_Sag", new Vector3(side, part.Size.y, part.Size.z), LDRoleType.Duvar, LDMaterials.Gri), root, new Vector3(sideOffset, 0, 0));
        Child(Box("Lento", new Vector3(DoorWidth, lintelHeight, part.Size.z), LDRoleType.Kapi, LDMaterials.Gri), root,
            new Vector3(0, part.Size.y / 2f - lintelHeight / 2f, 0));
        return root;
    }

    private static void Child(GameObject child, GameObject root, Vector3 localPosition)
    {
        child.transform.SetParent(root.transform, false);
        child.transform.localPosition = localPosition;
    }

    // The playtest bootstrap spawns the player at the object named ScaleRef, so there is only ever one.
    private static GameObject PlayerStart(LDKitPart part, Vector3 center)
    {
        GameObject existing = FindInActiveScene("ScaleRef");
        if (existing != null)
        {
            Undo.RecordObject(existing.transform, "LD oyuncu girişi taşı");
            existing.transform.position = center;
            if (existing.GetComponent<LDRole>() == null) Undo.AddComponent<LDRole>(existing).role = part.Role;
            return existing;
        }
        GameObject go = PlayerCapsule(center);
        Transform arena = ArenaRoot();
        if (arena != null) go.transform.SetParent(arena, true);
        Undo.RegisterCreatedObjectUndo(go, "LD oyuncu girişi");
        return go;
    }

    /// <summary>The ScaleRef capsule, left out of NavMesh bakes so it doesn't punch a hole at the spawn.</summary>
    public static GameObject PlayerCapsule(Vector3 center)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "ScaleRef";
        go.transform.position = center;
        go.GetComponent<MeshRenderer>().sharedMaterial = LDMaterials.Get(LDMaterials.Kirmizi);
        go.AddComponent<LDRole>().role = LDRoleType.OyuncuGirisi;
        go.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
        return go;
    }

    private static Transform ArenaRoot()
    {
        GameObject arena = FindInActiveScene("Arena");
        return arena != null ? arena.transform : null;
    }

    private static GameObject FindInActiveScene(string name)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name == name) return root;
            Transform found = FindDeep(root.transform, name);
            if (found != null) return found.gameObject;
        }
        return null;
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }
}
