using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDVerticalityTests
{
    private static LDPiece Stair(float rise, float run)
        => new LDPiece("Merdiven", LDRoleType.Merdiven, new Bounds(new Vector3(0, rise / 2f, 0), new Vector3(2, rise, run)));

    [Test] public void Egim_Hesap() => Assert.AreEqual(29.74f, LDRules.StairSlope(Stair(2, 3.5f).Bounds), 0.05f);

    [TestCase(2f, 3.5f, 0)] [TestCase(2f, 2.5f, 1)] [TestCase(3f, 2f, 2)]
    public void Kural18_Egim(float rise, float run, int level) // 0 temiz, 1 uyarı, 2 hata
    {
        List<LDFinding> f = LDRules.Evaluate(new List<LDPiece> { Stair(rise, run) }, new List<LDPiece>()).Where(x => x.Rule == 18).ToList();
        Assert.AreEqual(level == 1 ? 1 : 0, f.Count(x => x.Severity == LDSeverity.Uyari));
        Assert.AreEqual(level == 2 ? 1 : 0, f.Count(x => x.Severity == LDSeverity.Hata));
    }
}

public sealed class LDVerticalitySceneTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private LDScanResult Build(LDTableRow[] table)
    {
        scene.Track(LDExampleBuilder.BuildPieces(table));
        LDNavTools.BakeActiveScene(false);
        return LDSceneScanner.Scan();
    }

    [Test] public void Ders5_PlatformaMerdivenleCikilir()
    {
        LDScanResult scan = Build(Ders05Dikeylik.Table);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => (f.Rule == 18 || f.Rule == 19) && f.Severity != LDSeverity.Bilgi).Select(f => f.Message));
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 19 && f.Severity == LDSeverity.Bilgi));
    }

    [Test] public void MerdivensizPlatformaCikilamaz()
    {
        LDScanResult scan = Build(Ders05Dikeylik.Table.Where(r => r.Role != LDRoleType.Merdiven).ToArray());
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 19 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Ders5_AdimlarGecer()
    {
        LDScanResult scan = Build(Ders05Dikeylik.Table);
        foreach (LDStep step in Ders05Dikeylik.Create().Steps)
            Assert.IsTrue(step.IsPassed(scan, _ => true), step.Title + ": " + string.Join(" / ", step.Check?.Invoke(scan).Problems ?? new List<string>()));
    }

    [Test] public void Ders5_OncekiKurallarBozulmaz()
    {
        LDScanResult scan = Build(Ders05Dikeylik.Table);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Severity == LDSeverity.Hata || f.Rule == 4).Select(f => f.Message));
    }

    [Test] public void GenisMerdivenGercekEgimleOlculur() // 4 m geniş, 2 m derin, 2 m yüksek = 45°
    {
        GameObject stair = scene.Track(LDKit.Stairs("Genis", new Vector3(2, 2, 3.5f)));
        stair.transform.localScale = new Vector3(2f, 1f, 2f / 3.5f);
        Assert.AreEqual(1, LDSceneScanner.Scan().Findings.Count(f => f.Rule == 18 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void MerdivenRoluVerilmisKutuYanlisHataVermez() // 4 geniş, 2 yüksek, 1 derin kutu: yükseliş yönü belirsiz
    {
        GameObject box = scene.Track(LDKit.Box("Basamak", new Vector3(4, 2, 1), LDRoleType.Merdiven, LDMaterials.Gri));
        box.transform.position = new Vector3(0, 1, 0);
        Assert.IsFalse(LDSceneScanner.Scan().HasError(18));
    }

    [Test] public void DondurulmusMerdivenDogruOlculur() // Freeze Transform sonrası gibi: dönüş köşelere işlenmiş
    {
        GameObject stair = scene.Track(LDKit.Stairs("Donmus", new Vector3(2, 2, 3.5f)));
        Mesh mesh = stair.GetComponent<MeshFilter>().sharedMesh;
        var rotated = mesh.vertices.Select(v => Quaternion.Euler(0, 90, 0) * v).ToArray();
        var copy = Object.Instantiate(mesh);
        copy.vertices = rotated;
        copy.RecalculateBounds();
        stair.GetComponent<MeshFilter>().sharedMesh = copy;
        Assert.IsFalse(LDSceneScanner.Scan().Findings.Any(f => f.Rule == 18 && f.Severity != LDSeverity.Bilgi));
    }

    [Test] public void YuksekteKurulanLevelinZeminiPlatformSayilmaz() // altında başka zemin yoksa platform değildir
    {
        LDTableRow[] lifted = Ders01Arena.Table.Select(r => new LDTableRow { Name = r.Name, Role = r.Role, Position = r.Position + Vector3.up * 10f, Scale = r.Scale }).ToArray();
        LDScanResult scan = Build(lifted);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Rule == 19).Select(f => f.Message));
    }

    [Test] public void DersKaydi_Ders05BesinciSirada() => Assert.AreEqual(Ders05Dikeylik.Id, LDLessons.All[4].Id);
}
