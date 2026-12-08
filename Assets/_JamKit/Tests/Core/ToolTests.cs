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

    [Test]
    public void LevelRoles_FromLibraryNames()
    {
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("SPR_Alcak_2m", 1f));
        Assert.AreEqual(LDRoleType.YuksekSiper, LevelQuickTools.RoleFor("KSA_Yigin_2x2", 2.2f));
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("VRL_Varil", 1.1f));
        Assert.AreEqual(LDRoleType.Duvar, LevelQuickTools.RoleFor("DVR_Ic_4m_Y4", 4f));
        Assert.AreEqual(LDRoleType.Blok, LevelQuickTools.RoleFor("DVR_KoseKolonu_Y4", 4f));
        Assert.AreEqual(LDRoleType.Merdiven, LevelQuickTools.RoleFor("RMP_30derece_G2_Y1", 1f));
        Assert.AreEqual(LDRoleType.Zemin, LevelQuickTools.RoleFor("ZMN_8x8", 0.2f));
        Assert.IsNull(LevelQuickTools.RoleFor("MSA_Calisma", 0.8f));
    }

    [Test]
    public void LevelRoles_AssetPackCoverIsCover()
    {
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("AP_SPR_TaktikSiper_2m", 1.1f));
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("AP_SPR_Alcak_L_2x2", 1f));
        Assert.AreEqual(LDRoleType.YuksekSiper, LevelQuickTools.RoleFor("AP_SPR_YuksekBariyer_2m", 2f));
        Assert.AreEqual(LDRoleType.YuksekSiper, LevelQuickTools.RoleFor("AP_KNT_Konteyner_6m", 2.6f));
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("AP_KSA_Kasa_1m", 1f));
        Assert.AreEqual(LDRoleType.AlcakSiper, LevelQuickTools.RoleFor("AP_PLT_Palet_Yuklu", 1.2f), "a loaded pallet, not a platform");
        Assert.AreEqual(LDRoleType.Duvar, LevelQuickTools.RoleFor("AP_DVR_Ic_Duz_4m", 3.5f));
        Assert.IsNull(LevelQuickTools.RoleFor("Pref_AP_Kasa_Tasinabilir", 0.8f), "carryable crates move, they are not cover");
        Assert.IsNull(LevelQuickTools.RoleFor("AP_OFIS_Sandalye", 0.9f));
    }
}
