using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDCoverPointSceneTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    // Ders 1: three x-long and two z-long low covers (4 points each) and a 5×6 block (14 points).
    private const int Ders1Points = 5 * 4 + 14;

    private GameObject Arena() => scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));

    [Test] public void Uretim_Ders1ArenasindaNoktaSayisi()
    {
        Arena();
        scene.Track(LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces));
        Assert.AreEqual(Ders1Points, Object.FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None).Length);
    }

    [Test] public void Uretim_TekrarUretmekYeniler()
    {
        Arena();
        LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces);
        scene.Track(LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces));
        Assert.AreEqual(Ders1Points, Object.FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None).Length);
    }

    [Test] public void Tarama_NoktalariVeKorumayiOkur()
    {
        Arena();
        scene.Track(LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces));
        LDScanResult scan = LDSceneScanner.Scan();
        Assert.AreEqual(Ders1Points, scan.CoverPoints.Count);
        // Only points with the cover between them and the player entrance are checked; the rest stay unknown.
        Assert.That(scan.CoverPoints.Count(p => p.Protected.HasValue), Is.InRange(1, Ders1Points - 1));
        Assert.That(scan.ProtectedShare, Is.InRange(0f, 1f));
        Assert.AreEqual(scan.ProtectedShare < LDSceneScanner.MinProtectedShare, scan.Findings.Any(f => f.Rule == 14 && f.Severity == LDSeverity.Uyari));
        Assert.IsFalse(scan.Findings.Any(f => f.Rule == 12));
    }

    [Test] public void Kural13_BakeSonrasiNoktalarNavMeshUstunde()
    {
        GameObject arena = Arena();
        scene.Track(LDExampleBuilder.BakeNavMesh(arena.scene, null));
        scene.Track(LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces));
        CollectionAssert.IsEmpty(LDSceneScanner.Scan().Findings.Where(f => f.Rule == 13).Select(f => f.Message));
    }

    [Test] public void Kural13_NavMeshDisindakiNoktaHata()
    {
        GameObject arena = Arena();
        scene.Track(LDExampleBuilder.BakeNavMesh(arena.scene, null));
        GameObject stray = scene.Track(new GameObject("SN_Disarida"));
        stray.transform.position = new Vector3(40, 0, 40);
        stray.AddComponent<LDCoverPoint>();
        Assert.AreEqual(1, LDSceneScanner.Scan().Findings.Count(f => f.Rule == 13 && f.Severity == LDSeverity.Hata));
    }
}

public sealed class LDCoverPointTests
{
    private static LDPiece P(LDRoleType r, Vector3 center, Vector3 size) => new LDPiece(r.ToString(), r, new Bounds(center, size));
    private static LDPiece Zemin() => P(LDRoleType.Zemin, new Vector3(0, -0.1f, 0), new Vector3(40, 0.2f, 40));

    [Test] public void AlcakSiper_HerUzunKenaraIkiNokta()
    {
        List<LDCoverPointData> points = LDCoverPointGenerator.PointsFor(P(LDRoleType.AlcakSiper, new Vector3(0, 0.5f, 0), new Vector3(3, 1, 0.5f)));
        Assert.AreEqual(4, points.Count);
        Assert.IsTrue(points.All(p => p.Height == LDCoverHeight.Alcak));
        Assert.AreEqual(2, points.Count(p => Mathf.Approximately(p.Position.z, 0.85f)));
        Assert.AreEqual(2, points.Count(p => Mathf.Approximately(p.Position.z, -0.85f)));
        Assert.IsTrue(points.All(p => Mathf.Approximately(p.Position.y, 0f)));
    }

    [Test] public void Noktalar_SipereBakar()
    {
        foreach (LDCoverPointData p in LDCoverPointGenerator.PointsFor(P(LDRoleType.AlcakSiper, new Vector3(0, 0.5f, 0), new Vector3(3, 1, 0.5f))))
            Assert.AreEqual(-Mathf.Sign(p.Position.z), p.Facing.z, 1e-4f);
    }

    [Test] public void ZdeUzananSiperXKenarlarinaNoktaAlir()
    {
        List<LDCoverPointData> points = LDCoverPointGenerator.PointsFor(P(LDRoleType.AlcakSiper, new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1, 3)));
        Assert.IsTrue(points.All(p => Mathf.Approximately(Mathf.Abs(p.Position.x), 0.85f)));
    }

    [Test] public void Blok_DortKenaraYuksekNokta()
    {
        List<LDCoverPointData> points = LDCoverPointGenerator.PointsFor(P(LDRoleType.Blok, new Vector3(0, 2, 0), new Vector3(5, 4, 6)));
        Assert.AreEqual(3 + 3 + 4 + 4, points.Count);
        Assert.IsTrue(points.All(p => p.Height == LDCoverHeight.Yuksek));
    }

    [Test] public void Duvar_NoktaAlmaz()
        => Assert.AreEqual(0, LDCoverPointGenerator.PointsFor(P(LDRoleType.Duvar, new Vector3(0, 2, 0), new Vector3(4, 4, 0.5f))).Count);

    [Test] public void Koruma_TehditOndeyse()
    {
        Assert.IsTrue(LDCoverPoint.FacesThreat(Vector3.zero, Vector3.forward, new Vector3(1, 0, 10)));
        Assert.IsFalse(LDCoverPoint.FacesThreat(Vector3.zero, Vector3.forward, new Vector3(0, 0, -10)));
        Assert.IsFalse(LDCoverPoint.FacesThreat(Vector3.zero, Vector3.forward, new Vector3(10, 0, 0)));
    }

    [Test] public void Kural12_NoktasizSiperUyarir()
    {
        LDPiece a = P(LDRoleType.AlcakSiper, new Vector3(0, 0.5f, 0), new Vector3(3, 1, 0.5f));
        LDPiece b = P(LDRoleType.AlcakSiper, new Vector3(10, 0.5f, 0), new Vector3(3, 1, 0.5f));
        var points = LDCoverPointGenerator.PointsFor(a);
        List<LDFinding> findings = LDRules.EvaluateCoverPoints(new List<LDPiece> { Zemin(), a, b }, points);
        Assert.AreEqual(1, findings.Count(f => f.Rule == 12 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Kural12_HicNoktaYoksaSessiz()
        => Assert.AreEqual(0, LDRules.EvaluateCoverPoints(new List<LDPiece> { P(LDRoleType.AlcakSiper, Vector3.zero, Vector3.one) }, new List<LDCoverPointData>()).Count);

    [Test] public void TaramaSonucu_NoktalariTasir()
    {
        LDPiece a = P(LDRoleType.AlcakSiper, new Vector3(0, 0.5f, 0), new Vector3(3, 1, 0.5f));
        LDScanResult scan = LDScanResult.FromPieces("", new List<LDPiece> { a }, new List<LDPiece>(), LDCoverPointGenerator.PointsFor(a));
        Assert.AreEqual(4, scan.CoverPoints.Count);
    }
}
