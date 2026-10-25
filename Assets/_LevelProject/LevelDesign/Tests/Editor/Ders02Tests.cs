using System.Linq;
using NUnit.Framework;

public sealed class Ders02Tests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private LDScanResult Build(bool generate)
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders02SiperNoktalari.Table));
        LDNavTools.BakeActiveScene(false);
        if (generate) scene.Track(LDCoverPointGenerator.Generate(LDSceneScanner.Scan().Pieces));
        return LDSceneScanner.Scan();
    }

    [Test] public void Ornek_AdimlarinHepsiGecer()
    {
        LDLesson lesson = Ders02SiperNoktalari.Create(null, null, null);
        LDScanResult scan = Build(true);
        foreach (LDStep step in lesson.Steps)
            Assert.IsTrue(step.IsPassed(scan, _ => true), step.Title + ": " + string.Join(" / ", step.Check?.Invoke(scan).Problems ?? new System.Collections.Generic.List<string>()));
    }

    [Test] public void NoktaUretmedenAdim3Gecmez()
        => Assert.IsFalse(Ders02SiperNoktalari.Create(null, null, null).Steps[3].IsPassed(Build(false), _ => true));

    [Test] public void Ornek_YeniSiperlerinNoktasiVar()
        => Assert.IsFalse(Build(true).Findings.Any(f => f.Rule == 12));

    [Test] public void OrnekSahneler_Ders2denItibarenSiperNoktasiUretir() // test düşmanları örnek sahnelerde siper bulsun
        => CollectionAssert.IsEmpty(LDLessons.All.Skip(1).Where(l => l.AfterExampleBuilt == null).Select(l => l.Title));

    [Test] public void DersKaydi_Ders02IkinciSirada() => Assert.AreEqual(Ders02SiperNoktalari.Id, LDLessons.All[1].Id);
}
