using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;

public sealed class LDExampleTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private static LDTableRow[] SiperSatirlari => Ders01Arena.Table.Where(r => r.Name.StartsWith("Siper_")).ToArray();

    [Test] public void Hayalet_SatirBasinaBirParca()
    {
        GameObject root = scene.Track(LDExampleBuilder.ShowGhosts(SiperSatirlari));
        Assert.AreEqual(5, root.transform.childCount);
        Assert.AreEqual("EditorOnly", root.tag);
    }

    [Test] public void Hayalet_TaramayaVeFizigeGirmez()
    {
        scene.Track(LDExampleBuilder.ShowGhosts(Ders01Arena.Table));
        Assert.AreEqual(0, LDSceneScanner.Scan().Pieces.Count);
        Assert.AreEqual(0, LDSceneScanner.Scan().Findings.Count(f => f.Rule == 11));
        Assert.IsFalse(Physics.Raycast(new Vector3(0, 10, 0), Vector3.down, 20f));
    }

    [Test] public void Hayalet_NavMeshBakeHaric()
    {
        GameObject root = scene.Track(LDExampleBuilder.ShowGhosts(SiperSatirlari));
        NavMeshModifier modifier = root.GetComponent<NavMeshModifier>();
        Assert.IsNotNull(modifier);
        Assert.IsTrue(modifier.ignoreFromBuild);
    }

    [Test] public void Hayalet_TekrarGostermeCiftlemez()
    {
        LDExampleBuilder.ShowGhosts(SiperSatirlari);
        GameObject root = scene.Track(LDExampleBuilder.ShowGhosts(SiperSatirlari));
        Assert.AreEqual(5, root.transform.childCount);
    }

    [Test] public void Hayalet_SonrakiDersteTasinanParcayiGunceller() // Ders 3 Duvar_D_3'ü uzatır
    {
        LDExampleBuilder.ShowGhosts(Ders01Arena.Table.Where(r => r.Name == "Duvar_D_3"));
        GameObject root = scene.Track(LDExampleBuilder.ShowGhosts(Ders03Rotalar.Table.Where(r => r.Name == "Duvar_D_3")));
        Transform ghost = root.transform.Find("Hayalet_Duvar_D_3");
        Assert.AreEqual(9.5f, ghost.position.z, 1e-4f);
        Assert.AreEqual(5f, ghost.localScale.z, 1e-4f);
    }

    [Test] public void Hayalet_Temizlenir()
    {
        LDExampleBuilder.ShowGhosts(SiperSatirlari);
        LDExampleBuilder.ClearGhosts();
        Assert.IsNull(GameObject.Find(LDExampleBuilder.GhostRootName));
    }

    [Test] public void Ornek_TablodanKurulanArenaKurallardanGecer()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        LDScanResult scan = LDSceneScanner.Scan();
        Assert.AreEqual(Ders01Arena.Table.Length, scan.Pieces.Count);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Rule <= 8 && f.Severity != LDSeverity.Bilgi).Select(f => f.Message));
    }

    [Test] public void Ornek_BakeSonrasiDusmanlarOyuncuyaYurur()
    {
        GameObject arena = scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        scene.Track(LDExampleBuilder.BakeNavMesh(arena.scene, null));
        LDScanResult scan = LDSceneScanner.Scan();
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Rule == 10).Select(f => f.Message));
    }

    [Test] public void Ornek_Ders1GorusHattiUyarisiVerir() // tasarım belgesinin öngördüğü bilinçli uyarı
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        LDScanResult scan = LDSceneScanner.Scan();
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 9 && f.Message.Contains("Dusman_Kapi")));
    }

    [Test] public void Ornek_MerdivenSatiriGercekBasamakKurar() // bir kutu kurulursa platforma çıkılamıyordu
    {
        var row = new LDTableRow { Name = "M", Role = LDRoleType.Merdiven, Position = new Vector3(0, 1, 0), Scale = new Vector3(2, 2, 3.5f) };
        GameObject arena = scene.Track(LDExampleBuilder.BuildPieces(new[] { row }));
        Mesh mesh = arena.GetComponentInChildren<MeshFilter>().sharedMesh;
        Assert.Greater(mesh.normals.Count(n => n.y > 0.5f), 10);
        Assert.AreEqual(LDRoleType.Merdiven, arena.GetComponentInChildren<LDRole>().role);
    }

    [Test] public void Ornek_OyuncuGirisiBakeHaric()
    {
        GameObject arena = scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        GameObject scaleRef = arena.GetComponentsInChildren<LDRole>().Single(r => r.role == LDRoleType.OyuncuGirisi).gameObject;
        Assert.IsTrue(scaleRef.GetComponent<NavMeshModifier>().ignoreFromBuild);
    }
}
