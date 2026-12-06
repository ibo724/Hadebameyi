using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class JamStudioCoreAndHubTests
{
    [Test]
    public void WcagContrast_BlackOnWhiteIs21_SameColorIs1()
    {
        Assert.AreEqual(21f, JamStudioStyle.ContrastRatio(Color.white, Color.black), 0.05f);
        Assert.AreEqual(1f, JamStudioStyle.ContrastRatio(Color.gray, Color.gray), 0.001f);
    }

    [Test]
    public void AsciiValidationAndSanitization_HandlesTurkishCharacters()
    {
        Assert.IsTrue(JamStudioStyle.IsValidAsciiName("SFX_Kapi_Acilis-01"));
        Assert.IsFalse(JamStudioStyle.IsValidAsciiName("Kapı Açılış"));
        Assert.IsFalse(JamStudioStyle.IsValidAsciiName(""));
        Assert.AreEqual("Kapi_Acilis_01", JamStudioStyle.SanitizeAscii("Kapı Açılış 01"));
    }

    [Test]
    public void BugBoard_ParsesSerializesAndExtractsCoordinates()
    {
        string md =
            "# Hata listesi\n\n" +
            "| # | Tarih | Bulan | Sahne / yer | Ne oldu | Nasıl tekrar edilir | Önem (Yüksek / Orta / Düşük) | Sorumlu | Durum |\n" +
            "|---|---|---|---|---|---|---|---|---|\n" +
            "| 2 | 2026-12-11 14:20 | halil | Level01 (12.5; 1.5; -4) | Kapı açılmadı <br>[ekran görüntüsü](Hatalar/hata_01.png) | E bas | Yüksek | Ayşe | Açık |\n";

        List<JamBugBoard.BugRow> rows = JamBugBoard.Parse(md);
        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual(2, rows[0].Number);
        Assert.AreEqual("Yüksek", rows[0].Severity);
        Assert.AreEqual("Hatalar/hata_01.png", rows[0].ExtractScreenshotRelativePath());

        Assert.IsTrue(JamBugBoard.TryParsePlace(rows[0].Place, out string scene, out Vector3 pos));
        Assert.AreEqual("Level01", scene);
        Assert.AreEqual(12.5f, pos.x, 0.01f);
        Assert.AreEqual(1.5f, pos.y, 0.01f);
        Assert.AreEqual(-4f, pos.z, 0.01f);

        // Round-trip serialization preserves row and escapes pipe
        rows[0].Description = "A | B";
        string serialized = JamBugBoard.Serialize(rows);
        List<JamBugBoard.BugRow> reparsed = JamBugBoard.Parse(serialized);
        Assert.AreEqual(1, reparsed.Count);
        Assert.AreEqual("A / B", reparsed[0].Description);
    }

    [Test]
    public void SlopAuditor_AiLogRow_RoundTripsCleanly()
    {
        var row = new JamSlopAuditor.AiAssetRow
        {
            Number = 1,
            Date = "2026-12-11 10:00",
            AssetPath = "Assets/_Game/Art/Textures/T_Beton.png",
            Tool = "Flux",
            PromptNote = "concrete | rough",
            License = "CC0",
            Reviewer = "Halil",
            Status = "Paletten geçti / Onaylı",
        };
        string md = JamSlopAuditor.AiLogHeader + JamSlopAuditor.FormatAiLogRow(row) + "\n";
        List<JamSlopAuditor.AiAssetRow> parsed = JamSlopAuditor.ParseAiLog(md);
        Assert.AreEqual(1, parsed.Count);
        Assert.AreEqual(row.AssetPath, parsed[0].AssetPath);
        Assert.AreEqual("concrete / rough", parsed[0].PromptNote);
        Assert.AreEqual(row.Status, parsed[0].Status);
    }

    [Test]
    public void MediaCapture_BuildsItchDescriptionWithKitDisclosure()
    {
        string text = JamMediaCapture.BuildItchDescription("Hadebameyi", "Karanlık tesisten kaç.", "6 Kişilik Ekip");
        StringAssert.Contains("# Hadebameyi", text);
        StringAssert.Contains("Assets/_JamKit", text);
        StringAssert.Contains("WASD", text);
    }
}
