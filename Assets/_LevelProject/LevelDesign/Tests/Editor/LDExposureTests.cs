using System.Linq;
using NUnit.Framework;
using UnityEngine;

public sealed class LDExposureTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private static readonly Vector3 PlayerEye = new Vector3(-6, LDRules.EyeHeight, -10.5f);

    private System.Collections.Generic.List<LDExposureSample> Compute()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        LDNavTools.BakeActiveScene(false);
        GameObject scaleRef = GameObject.Find("ScaleRef");
        return LDExposure.Compute(LDSceneScanner.Scan().Pieces, PlayerEye, scaleRef);
    }

    private static LDExposureSample Nearest(System.Collections.Generic.List<LDExposureSample> samples, Vector3 p)
        => samples.OrderBy(s => (new Vector3(s.Position.x, 0, s.Position.z) - p).sqrMagnitude).First();

    [Test] public void Harita_BlokArkasiSakliOyuncuYaniGorunur()
    {
        var samples = Compute();
        Assert.IsFalse(Nearest(samples, new Vector3(0.5f, 0, 4.5f)).Visible, "orta bloğun kuzeyi");
        Assert.IsTrue(Nearest(samples, new Vector3(-5.5f, 0, -8.5f)).Visible, "oyuncunun önü");
    }

    [Test] public void Harita_OranAraliktaVeNavMeshUstunde()
    {
        var samples = Compute();
        Assert.Greater(samples.Count, 200);
        Assert.That(LDExposure.VisibleShare(samples), Is.InRange(0.2f, 0.9f));
    }

    [Test] public void Harita_BakeYoksaBos()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        Assert.AreEqual(0, LDExposure.Compute(LDSceneScanner.Scan().Pieces, PlayerEye, null).Count);
    }

    [TestCase(0f, -1f, "kuzey")] [TestCase(-1f, 0f, "doğu")] [TestCase(0f, 1f, "güney")] [TestCase(1f, 0f, "batı")] [TestCase(-1f, -1f, "kuzeydoğu")]
    public void Pusula_GeldigiYon(float x, float z, string expected)
        => Assert.AreEqual(expected, LDRoutes.CompassFrom(new Vector3(x, 0, z)));
}
