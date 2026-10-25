using System.Collections.Generic;

/// <summary>Every lesson the window offers, in teaching order.</summary>
public static class LDLessons
{
    public static IReadOnlyList<LDLesson> All { get; } = Build();

    private static LDLesson[] Build()
    {
        var lessons = new[]
        {
            Ders01Arena.Create(LDLessonSceneSetup.CreateOrOpen),
            Ders02SiperNoktalari.Create(LDLessonSceneSetup.CreateOrOpen, () => LDNavTools.BakeActiveScene(), GenerateCoverPoints),
            Ders03Rotalar.Create(LDLessonSceneSetup.CreateOrOpen, () => LDNavTools.BakeActiveScene()),
            Ders04Tempo.Create(() => LDNavTools.BakeActiveScene()),
            Ders05Dikeylik.Create(() => LDNavTools.BakeActiveScene()),
            Ders06Okunabilirlik.Create()
        };
        // From lesson 2 on the worked examples carry cover points, so the test enemies have somewhere to hide.
        for (int i = 1; i < lessons.Length; i++) lessons[i].AfterExampleBuilt = GenerateCoverPoints;
        return lessons;
    }

    private static void GenerateCoverPoints()
    {
        LDScanService.ScanNow();
        LDCoverPointGenerator.Generate(LDScanService.Last.Pieces);
        LDScanService.ScanNow();
    }
}
