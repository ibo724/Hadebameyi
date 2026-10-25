using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public sealed class LDNavToolsTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    [Test] public void Bake_AktifSahneyiBakeEder()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        LDNavTools.BakeActiveScene(false);
        Assert.Greater(NavMesh.CalculateTriangulation().vertices.Length, 0);
        Assert.IsFalse(LDSceneScanner.Scan().Findings.Any(f => f.Rule == 10));
    }

    [Test] public void Bake_IkinciKezVarOlaniKullanir()
    {
        scene.Track(LDExampleBuilder.BuildPieces(Ders01Arena.Table));
        LDNavTools.BakeActiveScene(false);
        LDNavTools.BakeActiveScene(false);
        Assert.AreEqual(1, Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None).Length);
    }
}
