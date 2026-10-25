using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDRouteTests
{
    private static void AssertDir(Vector3 expected, Vector3 actual)
    {
        Assert.AreEqual(expected.x, actual.x, 0.01f, "x");
        Assert.AreEqual(expected.z, actual.z, 0.01f, "z");
    }

    [Test] public void Yaklasma_SonYariCaptakiYon()
    {
        // Comes down from the north, turns east 3 m before the target: inside 8 m the approach is mostly from the north.
        var corners = new[] { new Vector3(0, 0, 30), new Vector3(0, 0, 3), new Vector3(3, 0, 0) };
        Vector3 dir = LDRoutes.ApproachDirection(corners, new Vector3(3, 0, 0));
        Assert.Less(dir.z, -0.5f);
    }

    [Test] public void Yaklasma_DuzYol()
        => AssertDir(Vector3.right, LDRoutes.ApproachDirection(new[] { new Vector3(-20, 0, 0), Vector3.zero }, Vector3.zero));

    [Test] public void Yaklasma_KisaYolBastanHedefe()
        => AssertDir(Vector3.back, LDRoutes.ApproachDirection(new[] { new Vector3(0, 0, 3), Vector3.zero }, Vector3.zero));

    [Test] public void Yaklasma_YukseklikYoksayilir()
        => AssertDir(Vector3.right, LDRoutes.ApproachDirection(new[] { new Vector3(-20, 5, 0), Vector3.zero }, Vector3.zero));

    [Test] public void FlankAcisi_EnBuyukCiftAcisi()
        => Assert.AreEqual(90f, LDRoutes.MaxSpread(new List<Vector3> { Vector3.right, Vector3.forward, new Vector3(1, 0, 1).normalized }), 0.1f);

    [Test] public void FlankAcisi_TekRotaSifir()
        => Assert.AreEqual(0f, LDRoutes.MaxSpread(new List<Vector3> { Vector3.right }), 0.001f);

    [Test] public void RotaUzunlugu()
        => Assert.AreEqual(7f, LDRoutes.Length(new[] { Vector3.zero, new Vector3(3, 0, 0), new Vector3(3, 0, 4) }), 1e-4f);
}

public sealed class LDRouteSceneTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private LDScanResult Scan(LDTableRow[] table)
    {
        scene.Track(LDExampleBuilder.BuildPieces(table));
        LDNavTools.BakeActiveScene(false);
        return LDSceneScanner.Scan();
    }

    private static string Describe(LDScanResult scan)
        => string.Join(" | ", scan.Routes.Select(r => r.Name + " " + r.Approach.ToString("0.00") + " " + string.Join(">", r.Corners.Select(c => $"({c.x:0.#},{c.z:0.#})"))));

    // Lesson 1's corridor enemy takes the corridor's north mouth, so both enemies arrive from the north (~38°).
    // Lesson 3 teaches exactly this; the warning is expected here.
    [Test] public void Ders1_KoridorKuzeyAgziFlankiZayiflatir()
    {
        LDScanResult scan = Scan(Ders01Arena.Table);
        Assert.AreEqual(2, scan.Routes.Count);
        Assert.Less(LDRoutes.MaxSpread(scan.Routes.Select(r => r.Approach).ToList()), LDRoutes.MinFlankAngle, Describe(scan));
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 15 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Ders3_KuzeyAgziKapaninciFlankOlur()
    {
        LDScanResult scan = Scan(Ders03Rotalar.Table);
        Assert.AreEqual(2, scan.Routes.Count);
        Assert.GreaterOrEqual(LDRoutes.MaxSpread(scan.Routes.Select(r => r.Approach).ToList()), LDRoutes.MinFlankAngle, Describe(scan));
        Assert.IsFalse(scan.Findings.Any(f => f.Rule == 15 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Ders3_OrnekleAdimlarGecer()
    {
        LDScanResult scan = Scan(Ders03Rotalar.Table);
        foreach (LDStep step in Ders03Rotalar.Create(null, null).Steps)
            Assert.IsTrue(step.IsPassed(scan, _ => true), step.Title + ": " + string.Join(" / ", step.Check?.Invoke(scan).Problems ?? new List<string>()));
    }

    [Test] public void DersKaydi_Ders03UcuncuSirada() => Assert.AreEqual(Ders03Rotalar.Id, LDLessons.All[2].Id);

    [Test] public void AyniKapidanGelenlerFlankUyarisiVerir()
    {
        LDTableRow[] table = Ders01Arena.Table.Select(r => r.Name != "Dusman_Koridor" ? r
            : new LDTableRow { Name = r.Name, Role = r.Role, Position = new Vector3(1, 0, 12.8f), Scale = r.Scale }).ToArray();
        LDScanResult scan = Scan(table);
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 15 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void BakeYoksaRotaYok()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        Assert.AreEqual(0, LDSceneScanner.Scan().Routes.Count);
    }
}
