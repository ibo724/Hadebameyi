using NUnit.Framework;

public sealed class ToolTests
{
    [Test]
    public void BugRow_HasNineColumns_AndEscapesPipes()
    {
        string row = BugReporter.BuildRow(3, new System.DateTime(2026, 12, 11, 20, 5, 0), "ayse", "Level01 (1, 0, 2)",
            "kapı | açılmadı", "NullReference", "Hatalar/x.png", "0.1.0+abc");
        Assert.AreEqual(11, row.Split('|').Length); // 9 columns = 10 pipes = 11 parts
        StringAssert.StartsWith("| 3 | 2026-12-11 20:05 | ayse |", row);
        StringAssert.Contains("kapı / açılmadı", row);
        StringAssert.EndsWith("| Açık |", row);
    }

    [Test]
    public void Build_SkipsDoNotShipFolders()
    {
        Assert.IsTrue(JamKitBuild.ShouldSkip("Hadebameyi_BurstDebugInformation_DoNotShip/a.txt"));
        Assert.IsTrue(JamKitBuild.ShouldSkip("Hadebameyi_BackUpThisFolder_ButDontShipItWithYourGame/x"));
        Assert.IsFalse(JamKitBuild.ShouldSkip("Hadebameyi_Data/level0"));
    }

    [Test]
    public void NewLevel_NameValidation()
    {
        Assert.IsNull(NewLevelWizard.Validate("Level01_Depo", "Assets/_Game/Scenes/__yok__.unity"));
        Assert.IsNotNull(NewLevelWizard.Validate("Bölüm 1", "x.unity"));
        Assert.IsNotNull(NewLevelWizard.Validate("", "x.unity"));
    }
}
