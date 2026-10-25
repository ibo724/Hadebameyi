using System.Collections.Generic;

/// <summary>Every lesson the window offers, in teaching order.</summary>
public static class LDLessons
{
    public static IReadOnlyList<LDLesson> All { get; } = new[]
    {
        Ders01Arena.Create(LDLessonSceneSetup.CreateOrOpen),
        Ders02SiperNoktalari.Create(LDLessonSceneSetup.CreateOrOpen, () => LDNavTools.BakeActiveScene(), GenerateCoverPoints),
        Ders03Rotalar.Create(LDLessonSceneSetup.CreateOrOpen, () => LDNavTools.BakeActiveScene()),
        Ders04Tempo.Create(() => LDNavTools.BakeActiveScene()),
        Ders05Dikeylik.Create(() => LDNavTools.BakeActiveScene()),
        Ders06Okunabilirlik.Create()
    };

    private static void GenerateCoverPoints()
    {
        LDScanService.ScanNow();
        LDCoverPointGenerator.Generate(LDScanService.Last.Pieces);
        LDScanService.ScanNow();
    }
}
