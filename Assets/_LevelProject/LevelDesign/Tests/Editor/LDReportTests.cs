using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDReportTests
{
    private static LDScanResult Ders1()
    {
        var pieces = Ders01Arena.Table.Select(r => new LDPiece(r.Name, r.Role, new Bounds(r.Position, r.Name == "ScaleRef" ? new Vector3(1, 2, 1) : r.Scale))).ToList();
        return LDScanResult.FromPieces("Assets/LD_Ders01_Arena.unity", pieces, new List<LDPiece>());
    }

    private static readonly DateTime When = new DateTime(2026, 10, 25, 23, 45, 0);

    [Test] public void Karne_BaslikVeBolumler()
    {
        string md = LDReport.Build(Ders1(), When);
        StringAssert.StartsWith("# Level karnesi: LD_Ders01_Arena", md);
        foreach (string section in new[] { "## Özet", "## Yapı", "## Siper", "## Düşman rotaları", "## Tempo", "## Okunabilirlik", "## Bulgular" })
            StringAssert.Contains(section, md);
        StringAssert.Contains("25.10.2026 23:45", md);
    }

    [Test] public void Karne_SayilariYazar()
    {
        string md = LDReport.Build(Ders1(), When);
        StringAssert.Contains("| Alçak siper | 5 |", md);
        StringAssert.Contains("| Düşman girişi | 2 |", md);
    }

    [Test] public void Karne_HerBulguListelenir()
    {
        LDScanResult scan = Ders1();
        string md = LDReport.Build(scan, When);
        foreach (LDFinding f in scan.Findings) StringAssert.Contains(f.Message, md);
    }

    [Test] public void Karne_DosyaAdiSahnedenGelir()
        => Assert.AreEqual("Karne_LD_Ders01_Arena_2026-10-25_234500.md", LDReport.FileName(Ders1(), When)); // saniyeli: aynı dakikadaki kayıtlar çakışmasın

    [Test] public void Karne_KaydedilmemisSahne()
        => StringAssert.StartsWith("Karne_Adsiz_", LDReport.FileName(LDScanResult.FromPieces("", new List<LDPiece>(), new List<LDPiece>()), When));
}
