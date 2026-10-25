using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDReadabilityTests
{
    private static LDPiece Door(Vector3 c) => new LDPiece("Lento", LDRoleType.Kapi, new Bounds(c, new Vector3(2, 1.5f, 0.5f)));
    private static LDLightData Light(Vector3 p) => new LDLightData(p, "Isik");
    private static LDZoneData Exit(Vector3 c) => new LDZoneData(LDZoneType.Cikis, new Bounds(c, new Vector3(2, 3, 2)), "Cikis");

    private static List<LDFinding> Eval(List<LDPiece> pieces, List<LDLightData> lights, List<LDZoneData> zones = null)
        => LDRules.EvaluateLighting(pieces, zones ?? new List<LDZoneData>(), lights);

    [Test] public void Kural20_IsiksizKapiUyarir()
        => Assert.AreEqual(1, Eval(new List<LDPiece> { Door(new Vector3(0, 3.25f, 0)) }, new List<LDLightData> { Light(new Vector3(10, 3, 0)) }).Count(f => f.Rule == 20 && f.Severity == LDSeverity.Uyari));

    [Test] public void Kural20_YakinIsikYeter()
        => Assert.AreEqual(0, Eval(new List<LDPiece> { Door(new Vector3(0, 3.25f, 0)) }, new List<LDLightData> { Light(new Vector3(0, 3, 3.5f)) }).Count(f => f.Rule == 20));

    [Test] public void Kural20_HicIsikYoksaSessiz() // ışık dersine gelmeden önceki derslerde uyarı çıkmasın
        => Assert.AreEqual(0, Eval(new List<LDPiece> { Door(Vector3.zero) }, new List<LDLightData>()).Count);

    [Test] public void Kural21_KaranlikCikis()
        => Assert.AreEqual(1, Eval(new List<LDPiece>(), new List<LDLightData> { Light(new Vector3(20, 3, 0)) }, new List<LDZoneData> { Exit(Vector3.zero) }).Count(f => f.Rule == 21 && f.Severity == LDSeverity.Uyari));

    [Test] public void Kural21_AydinlikCikis()
        => Assert.AreEqual(0, Eval(new List<LDPiece>(), new List<LDLightData> { Light(new Vector3(0, 3, 4)) }, new List<LDZoneData> { Exit(Vector3.zero) }).Count(f => f.Rule == 21));
}

public sealed class LDReadabilitySceneTests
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

    [Test] public void Ders6_IsiklarVeYerIsaretiTamam()
    {
        LDScanResult scan = Build(Ders06Okunabilirlik.Table);
        Assert.GreaterOrEqual(scan.Lights.Count, 3);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Rule >= 20 && f.Rule <= 22 && f.Severity != LDSeverity.Bilgi).Select(f => f.Message));
        Assert.IsTrue(scan.Findings.Any(f => f.Rule == 22 && f.Severity == LDSeverity.Bilgi));
    }

    [Test] public void Kural22_GorunmeyenYerIsaretiUyarir()
    {
        LDTableRow[] hidden = Ders06Okunabilirlik.Table.Select(r => r.Role != LDRoleType.YerIsareti ? r
            : new LDTableRow { Name = r.Name, Role = r.Role, Position = new Vector3(0, 3, 0), Scale = r.Scale }).ToArray(); // orta bloğun içinde
        LDScanResult scan = Build(hidden);
        Assert.AreEqual(1, scan.Findings.Count(f => f.Rule == 22 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Ders6_AdimlarGecer()
    {
        LDScanResult scan = Build(Ders06Okunabilirlik.Table);
        foreach (LDStep step in Ders06Okunabilirlik.Create().Steps)
            Assert.IsTrue(step.IsPassed(scan, _ => true), step.Title + ": " + string.Join(" / ", step.Check?.Invoke(scan).Problems ?? new List<string>()));
    }

    [Test] public void Ders6_OncekiKurallarBozulmaz()
    {
        LDScanResult scan = Build(Ders06Okunabilirlik.Table);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Severity == LDSeverity.Hata || f.Rule == 4).Select(f => f.Message));
    }

    [Test] public void DersKaydi_Ders06AltinciSirada() => Assert.AreEqual(Ders06Okunabilirlik.Id, LDLessons.All[5].Id);
}
