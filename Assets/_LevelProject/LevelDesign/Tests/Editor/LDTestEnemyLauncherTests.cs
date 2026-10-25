using NUnit.Framework;
using UnityEngine;

public sealed class LDTestEnemyLauncherTests
{
    private readonly LDTestScene scene = new LDTestScene();

    [SetUp] public void SetUp() => scene.Open();
    [TearDown] public void TearDown() => scene.Close();

    private void Entrance(string name, Vector3 position)
    {
        var go = scene.Track(new GameObject(name));
        go.transform.position = position;
        go.AddComponent<LDRole>().role = LDRoleType.DusmanGirisi;
    }

    [Test] public void IkiKezCikarmakCiftlemez()
    {
        Entrance("Dusman_A", new Vector3(0, 0, 10));
        Entrance("Dusman_B", new Vector3(10, 0, 0));
        Assert.AreEqual(2, LDTestEnemyLauncher.SpawnAll());
        Assert.AreEqual(2, LDTestEnemyLauncher.SpawnAll());
        Assert.AreEqual(2, Object.FindObjectsByType<LDTestEnemy>(FindObjectsSortMode.None).Length);
    }

    [Test] public void IlkiTutucuDigerleriKusatici()
    {
        Entrance("Dusman_A", new Vector3(0, 0, 10));
        Entrance("Dusman_B", new Vector3(10, 0, 0));
        LDTestEnemyLauncher.SpawnAll();
        int flankers = 0;
        foreach (LDTestEnemy e in Object.FindObjectsByType<LDTestEnemy>(FindObjectsSortMode.None)) if (e.flanker) flankers++;
        Assert.AreEqual(1, flankers);
    }
}
