using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDPacingTests
{
    private static readonly Vector3[] LPath = { Vector3.zero, new Vector3(10, 0, 0), new Vector3(10, 0, 10) };

    [Test] public void YolBoyunca_KoseSonrasi() => Assert.AreEqual(15f, LDPacing.AlongPath(LPath, new Vector3(10, 0, 5)), 1e-3f);
    [Test] public void YolBoyunca_IlkParcaYaninda() => Assert.AreEqual(5f, LDPacing.AlongPath(LPath, new Vector3(5, 0, 1)), 1e-3f);
    [Test] public void YolaUzaklik() => Assert.AreEqual(3f, LDPacing.DistanceToPath(LPath, new Vector3(5, 0, 3)), 1e-3f);

    private static List<LDFinding> Eval(params LDZoneType[] order) => LDPacing.EvaluateOrder(order.ToList());

    [Test] public void Tempo_IyiSiraUyarisiz()
        => Assert.IsFalse(Eval(LDZoneType.Baslangic, LDZoneType.Gerilim, LDZoneType.Catisma, LDZoneType.Dinlenme, LDZoneType.Cikis).Any(f => f.Severity != LDSeverity.Bilgi));

    [Test] public void Tempo_IsinmadanCatisma()
        => Assert.AreEqual(1, Eval(LDZoneType.Baslangic, LDZoneType.Catisma, LDZoneType.Dinlenme, LDZoneType.Cikis).Count(f => f.Rule == 17 && f.Severity == LDSeverity.Uyari));

    [Test] public void Tempo_ArkaArkayaCatisma()
        => Assert.AreEqual(1, Eval(LDZoneType.Baslangic, LDZoneType.Gerilim, LDZoneType.Catisma, LDZoneType.Catisma, LDZoneType.Dinlenme, LDZoneType.Cikis).Count(f => f.Rule == 17 && f.Severity == LDSeverity.Uyari));

    [Test] public void Tempo_HicDinlenmeYok()
        => Assert.AreEqual(1, Eval(LDZoneType.Baslangic, LDZoneType.Gerilim, LDZoneType.Catisma, LDZoneType.Cikis).Count(f => f.Rule == 17 && f.Severity == LDSeverity.Uyari));

    [Test] public void Tempo_SiraBilgisiYazilir()
        => StringAssert.Contains("Başlangıç → Gerilim → Çatışma", Eval(LDZoneType.Baslangic, LDZoneType.Gerilim, LDZoneType.Catisma, LDZoneType.Dinlenme, LDZoneType.Cikis).Single(f => f.Severity == LDSeverity.Bilgi).Message);

    [Test] public void Kural16_BaslangicVeCikisGerekli()
    {
        var zones = new List<LDZoneData> { new LDZoneData(LDZoneType.Gerilim, new Bounds(Vector3.zero, Vector3.one), "g") };
        Assert.AreEqual(2, LDPacing.EvaluateZones(zones).Count(f => f.Rule == 16 && f.Severity == LDSeverity.Hata));
    }

    // A learner whose own arena uses fewer, longer wall pieces must still pass the corridor and room steps.
    [Test] public void Ders4_DahaAzDuvarParcasiylaDaGecer()
    {
        string[] merged = { "Duvar_D_1", "Duvar_D_3", "Koridor_Kapak_G", "Koridor_Dis" };
        var pieces = Ders04Tempo.Table.Where(r => !r.Zone.HasValue && !merged.Contains(r.Name))
            .Select(r => new LDPiece(r.Name, r.Role, new Bounds(r.Position, r.Name == "ScaleRef" ? new Vector3(1, 2, 1) : r.Scale))).ToList();
        LDScanResult scan = LDScanResult.FromPieces("x.unity", pieces, new List<LDPiece>());
        LDLesson lesson = Ders04Tempo.Create();
        Assert.IsTrue(lesson.Steps[2].Check(scan).Passed, string.Join(" / ", lesson.Steps[2].Check(scan).Problems));
        Assert.IsTrue(lesson.Steps[3].Check(scan).Passed, string.Join(" / ", lesson.Steps[3].Check(scan).Problems));
    }

    [Test] public void Kural16_BolgeYoksaSessiz() => Assert.AreEqual(0, LDPacing.EvaluateZones(new List<LDZoneData>()).Count);
}

public sealed class LDPacingSceneTests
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

    [Test] public void Ders4_KritikYolVeTempoSirasi()
    {
        LDScanResult scan = Build(Ders04Tempo.Table);
        Assert.IsFalse(scan.HasError(16),string.Join("\n", scan.Findings.Where(f => f.Rule == 16).Select(f => f.Message)));
        CollectionAssert.AreEqual(new[] { LDZoneType.Baslangic, LDZoneType.Gerilim, LDZoneType.Catisma, LDZoneType.Dinlenme, LDZoneType.Cikis }, scan.ZoneOrder);
        Assert.Greater(scan.CriticalPath.Length, 1);
        Assert.IsFalse(scan.Findings.Any(f => f.Rule == 17 && f.Severity == LDSeverity.Uyari));
    }

    [Test] public void Ders4_YeniParcalarKurallardanGecer()
    {
        LDScanResult scan = Build(Ders04Tempo.Table);
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Severity == LDSeverity.Hata).Select(f => f.Message));
        CollectionAssert.IsEmpty(scan.Findings.Where(f => f.Rule == 4).Select(f => f.Message));
    }

    [Test] public void Ders4_AdimlarGecer()
    {
        LDScanResult scan = Build(Ders04Tempo.Table);
        foreach (LDStep step in Ders04Tempo.Create().Steps)
            Assert.IsTrue(step.IsPassed(scan, _ => true), step.Title + ": " + string.Join(" / ", step.Check?.Invoke(scan).Problems ?? new List<string>()));
    }

    [Test] public void DersKaydi_Ders04DorduncuSirada() => Assert.AreEqual(Ders04Tempo.Id, LDLessons.All[3].Id);
}
