using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

public sealed class LDGlossaryQuizTests
{
    [Test] public void Sozluk_TerimlerBenzersiz()
    {
        var duplicates = LDGlossary.Entries.GroupBy(e => e.Term.ToLowerInvariant()).Where(g => g.Count() > 1).Select(g => g.Key);
        CollectionAssert.IsEmpty(duplicates);
    }

    [Test] public void Sozluk_DerslerdekiHerTerimiIcerir()
    {
        var missing = LDLessons.All.SelectMany(l => l.Steps).SelectMany(s => s.Terms).Select(t => t.Term)
            .Where(t => !LDGlossary.Entries.Any(e => string.Equals(e.Term, t, StringComparison.OrdinalIgnoreCase)));
        CollectionAssert.IsEmpty(missing);
    }

    [Test] public void Sozluk_AramaAnlamdaDaArar()
        => Assert.IsTrue(LDGlossary.Search("kuşat").Any(e => e.Term == "Flank"));

    [Test] public void Sozluk_BosAramaHepsiniVerir()
        => Assert.AreEqual(LDGlossary.Entries.Length, LDGlossary.Search("  ").Count());

    [Test] public void Testler_HerDersteSoruVar()
    {
        foreach (LDLesson lesson in LDLessons.All)
            Assert.GreaterOrEqual(lesson.Quiz.Length, 5, lesson.Title);
    }

    [Test] public void Testler_SorularGecerli()
    {
        foreach (LDLesson lesson in LDLessons.All)
        foreach (LDQuestion q in lesson.Quiz)
        {
            Assert.GreaterOrEqual(q.Options.Length, 3, q.Text);
            Assert.That(q.Correct, Is.InRange(0, q.Options.Length - 1), q.Text);
            Assert.IsFalse(string.IsNullOrWhiteSpace(q.Explanation), q.Text);
        }
    }

    [Test] public void TabloSatiri_TuruneGoreEtiketlenir() // bölge ve ışık satırları "Zemin" görünmesin
    {
        Assert.AreEqual("Işık", Ders06Okunabilirlik.Additions.First(r => r.Light).KindLabel);
        Assert.AreEqual("Bölge: Gerilim", Ders04Tempo.Zones.First(r => r.Zone == LDZoneType.Gerilim).KindLabel);
        Assert.AreEqual("Alçak siper", Ders01Arena.Table.First(r => r.Name == "Siper_A").KindLabel);
    }

    [Test] public void Testler_CevapKaydedilir()
    {
        string id = "test-" + Guid.NewGuid();
        try
        {
            Assert.AreEqual(-1, LDProgress.GetAnswer(id, 2));
            LDProgress.SetAnswer(id, 2, 1);
            Assert.AreEqual(1, LDProgress.GetAnswer(id, 2));
        }
        finally { EditorPrefs.DeleteKey(LDProgress.Key($"{id}.quiz.2")); }
    }
}
