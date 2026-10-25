using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.ProBuilder;

public sealed class LDKitTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private static LDKitPart Part(string id) => LDKit.Parts.Single(p => p.Id == id);

    private static Bounds RenderBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private static void AssertVector(Vector3 expected, Vector3 actual)
    {
        Assert.AreEqual(expected.x, actual.x, 0.01f, "x");
        Assert.AreEqual(expected.y, actual.y, 0.01f, "y");
        Assert.AreEqual(expected.z, actual.z, 0.01f, "z");
    }

    [Test] public void Parcalar_IdlerBenzersiz()
        => Assert.AreEqual(LDKit.Parts.Length, LDKit.Parts.Select(p => p.Id).Distinct().Count());

    [Test] public void Yerlesim_GrideOturur()
        => AssertVector(new Vector3(1.5f, 0.5f, 2.5f), LDKit.PlacementCenter(Part("alcak-siper"), new Vector3(1.26f, 5f, 2.74f), 0f));

    [Test] public void Yerlesim_ZeminUstYuzeyiZemineGelir()
        => Assert.AreEqual(-0.1f, LDKit.PlacementCenter(Part("zemin"), Vector3.zero, 0f).y, 1e-4f);

    [Test] public void Yerlesim_YuksekZemineOturur()
        => Assert.AreEqual(2.5f, LDKit.PlacementCenter(Part("alcak-siper"), Vector3.zero, 2f).y, 1e-4f);

    [Test] public void Olustur_AlcakSiperOlcuVeRol()
    {
        GameObject go = scene.Track(LDKit.Create(Part("alcak-siper"), new Vector3(3, 0, 3), 0f));
        Assert.AreEqual(LDRoleType.AlcakSiper, go.GetComponent<LDRole>().role);
        Assert.IsNotNull(go.GetComponent<ProBuilderMesh>());
        Assert.IsNotNull(go.GetComponent<Collider>());
        Bounds b = RenderBounds(go);
        AssertVector(new Vector3(3, 1, 0.5f), b.size);
        AssertVector(new Vector3(3, 0.5f, 3), b.center);
    }

    [Test] public void Olustur_KapiliDuvarKurallardanGecer()
    {
        GameObject go = scene.Track(LDKit.Create(Part("kapili-duvar"), Vector3.zero, 0f));
        LDRole[] roles = go.GetComponentsInChildren<LDRole>();
        Assert.AreEqual(2, roles.Count(r => r.role == LDRoleType.Duvar));
        Assert.AreEqual(1, roles.Count(r => r.role == LDRoleType.Kapi));
        LDScanResult scan = LDSceneScanner.Scan();
        Assert.IsFalse(scan.Findings.Any(f => f.Rule == 3 || f.Rule == 4), string.Join("\n", scan.Findings.Select(f => f.Message)));
    }

    [Test] public void Olustur_MerdivenOlcusu()
    {
        GameObject go = scene.Track(LDKit.Create(Part("merdiven"), Vector3.zero, 0f));
        Assert.AreEqual(LDRoleType.Merdiven, go.GetComponent<LDRole>().role);
        AssertVector(Part("merdiven").Size, RenderBounds(go).size);
        Assert.AreEqual(0f, RenderBounds(go).min.y, 0.01f);
    }

    [Test] public void Olustur_OyuncuGirisiTekScaleRef()
    {
        scene.Track(LDKit.Create(Part("oyuncu-girisi"), Vector3.zero, 0f));
        GameObject second = scene.Track(LDKit.Create(Part("oyuncu-girisi"), new Vector3(5, 0, 5), 0f));
        Assert.AreEqual(1, Object.FindObjectsByType<LDRole>(FindObjectsSortMode.None).Count(r => r.name == "ScaleRef"));
        AssertVector(new Vector3(5, 1, 5), second.transform.position);
    }

    [Test] public void Olustur_ArenaAltinaGirer()
    {
        GameObject arena = scene.Track(new GameObject("Arena"));
        GameObject go = scene.Track(LDKit.Create(Part("kolon"), Vector3.zero, 0f));
        Assert.AreEqual(arena.transform, go.transform.parent);
    }

    [Test] public void Olustur_BolgeTurVeBoyut()
    {
        GameObject go = scene.Track(LDKit.Create(Part("bolge-gerilim"), new Vector3(2, 0, 2), 0f));
        LDZone zone = go.GetComponent<LDZone>();
        Assert.AreEqual(LDZoneType.Gerilim, zone.type);
        AssertVector(Part("bolge-gerilim").Size, zone.size);
        Assert.AreEqual(Part("bolge-gerilim").Size.y / 2f, go.transform.position.y, 1e-4f);
        Assert.IsNull(go.GetComponent<LDRole>());
    }

    [Test] public void Kit_BesBolgeTuruVar()
        => Assert.AreEqual(5, LDKit.Parts.Where(p => p.Zone.HasValue).Select(p => p.Zone.Value).Distinct().Count());

    [Test] public void Secilen_GrideOturur()
    {
        GameObject go = scene.Track(new GameObject("x"));
        go.transform.position = new Vector3(1.3f, 0.77f, -2.2f);
        LDKit.SnapToGrid(new[] { go });
        AssertVector(new Vector3(1.5f, 0.77f, -2f), go.transform.position);
    }

    [Test] public void Secilen_DoksanDerecDoner()
    {
        GameObject go = scene.Track(LDKit.Create(Part("duvar"), Vector3.zero, 0f));
        LDKit.Rotate90(new[] { go });
        AssertVector(new Vector3(0.5f, 4, 4), RenderBounds(go).size);
    }

    [Test] public void ZeminYuksekligi_ColliderUstunuBulur()
    {
        scene.Track(LDKit.Create(Part("platform"), Vector3.zero, 0f));
        Assert.AreEqual(1f, LDKit.FloorTopAt(new Vector3(0, 10, 0)), 0.01f);
        Assert.AreEqual(0f, LDKit.FloorTopAt(new Vector3(20, 10, 0)), 0.01f);
    }
}
