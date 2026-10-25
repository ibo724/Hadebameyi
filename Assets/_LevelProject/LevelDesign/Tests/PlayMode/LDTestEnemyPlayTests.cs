using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class LDTestEnemyPlayTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private GameObject world;
    private Transform player;

    [SetUp] public void SetUp()
    {
        Time.timeScale = 4f;
        world = Track(new GameObject("Dunya"));
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.SetParent(world.transform);
        floor.transform.position = new Vector3(0, -0.1f, 0);
        floor.transform.localScale = new Vector3(60, 0.2f, 60);
        player = Track(new GameObject("Oyuncu")).transform;
        player.position = new Vector3(0, 1.6f, -5);
    }

    [TearDown] public void TearDown()
    {
        Time.timeScale = 1f;
        foreach (LDTestEnemy e in Object.FindObjectsByType<LDTestEnemy>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
        foreach (GameObject go in created) if (go != null) Object.Destroy(go);
        created.Clear();
    }

    private GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    /// <summary>A 3 m low cover along x at the centre, with a point on each long side looking at it.</summary>
    private (LDCoverPoint north, LDCoverPoint south) LowCover(Vector3 center, bool alongX = true)
    {
        GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cover.transform.SetParent(world.transform);
        cover.transform.position = center + Vector3.up * 0.5f;
        cover.transform.localScale = alongX ? new Vector3(3, 1, 0.5f) : new Vector3(0.5f, 1, 3);
        Vector3 n = alongX ? Vector3.forward : Vector3.right;
        return (Point(center + n * 0.85f, -n), Point(center - n * 0.85f, n));
    }

    private LDCoverPoint Point(Vector3 position, Vector3 facing)
    {
        var go = Track(new GameObject("SN"));
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
        return go.AddComponent<LDCoverPoint>();
    }

    private void Bake() => world.AddComponent<NavMeshSurface>().BuildNavMesh();

    private LDTestEnemy Enemy(Vector3 position, bool flanker, int index)
    {
        LDTestEnemy e = LDTestEnemy.Spawn(position, flanker, null, index);
        e.player = player;
        return e;
    }

    private static IEnumerator Until(System.Func<bool> condition, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
    }

    [UnityTest] public IEnumerator Dusman_OyuncudanSakliSipereKosar()
    {
        var (north, _) = LowCover(new Vector3(0, 0, 5));
        Bake();
        LDTestEnemy enemy = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return Until(() => enemy.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(LDTestEnemy.Durum.Siperde, enemy.State);
        Assert.AreEqual(north, enemy.CurrentCover);
        Vector3 feet = enemy.transform.position;
        Assert.Less(Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(north.transform.position.x, north.transform.position.z)), 0.6f);
    }

    // Standing 2 m tall behind 1 m cover looked exposed although the logic counts it as hidden; it must crouch.
    [UnityTest] public IEnumerator AlcakSiperde_Egilir()
    {
        LowCover(new Vector3(0, 0, 5));
        Bake();
        LDTestEnemy enemy = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return Until(() => enemy.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(LDTestEnemy.Durum.Siperde, enemy.State);
        Assert.LessOrEqual(enemy.GetComponentInChildren<MeshRenderer>().bounds.max.y, 1.0f);
    }

    // Behind 2 m cover the standing eye never clears the top; the enemy must lean out of the side to fire.
    [UnityTest] public IEnumerator YuksekSiperde_YandanBakipAtesEder()
    {
        GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cover.transform.SetParent(world.transform);
        cover.transform.position = new Vector3(0, 1, 5);
        cover.transform.localScale = new Vector3(2, 2, 0.5f);
        Point(new Vector3(0, 0, 5.85f), Vector3.back).height = LDCoverHeight.Yuksek;
        Bake();
        LDTestEnemy enemy = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return Until(() => enemy.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(LDTestEnemy.Durum.Siperde, enemy.State);
        yield return Until(() => enemy.ShotsFired > 0, 6f);
        Assert.Greater(enemy.ShotsFired, 0);
    }

    // Without a baked NavMesh the enemy must wait quietly; an error log fails this test.
    [UnityTest] public IEnumerator NavMeshYokkenHataYazmadanBekler()
    {
        yield return null;   // let the previous test's NavMesh finish unloading
        LowCover(new Vector3(0, 0, 5));
        LDTestEnemy enemy = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return new WaitForSeconds(4f);   // past the 2 s bark: the reason must still be on screen
        Assert.AreNotEqual(LDTestEnemy.Durum.Siperde, enemy.State);
        Assert.IsTrue(enemy.BarkVisible, "bark");
        StringAssert.Contains("NavMesh", enemy.Bark);
    }

    [UnityTest] public IEnumerator Kusatici_FarkliAcidanSipereGecer()
    {
        LowCover(new Vector3(0, 0, 5));
        // Nearer to the flanker and at a better range, but only ~14° from the first enemy: chosen only without flank logic.
        LowCover(new Vector3(3, 0, 6));
        LowCover(new Vector3(8, 0, -5), alongX: false);
        Bake();
        LDTestEnemy first = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return Until(() => first.State == LDTestEnemy.Durum.Siperde, 10f);
        LDTestEnemy flanker = Enemy(new Vector3(6, 0, 18), true, 2);
        yield return Until(() => flanker.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(LDTestEnemy.Durum.Siperde, flanker.State);
        Assert.AreNotEqual(first.CurrentCover, flanker.CurrentCover);
        Assert.GreaterOrEqual(LDEnemyBrain.AngleAround(player.position, first.CurrentCover.transform.position, flanker.CurrentCover.transform.position), LDEnemyBrain.FlankAngle);
    }

    [UnityTest] public IEnumerator Gorulunce_SiperinOburYuzuneGecer()
    {
        var (north, south) = LowCover(new Vector3(0, 0, 5));
        Bake();
        LDTestEnemy enemy = Enemy(new Vector3(0, 0, 18), false, 1);
        yield return Until(() => enemy.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(north, enemy.CurrentCover);

        player.position = new Vector3(0, 1.6f, 20);   // the player walks round behind the enemy
        yield return Until(() => enemy.CurrentCover == south && enemy.State == LDTestEnemy.Durum.Siperde, 10f);
        Assert.AreEqual(south, enemy.CurrentCover);
        Assert.AreEqual(LDTestEnemy.Durum.Siperde, enemy.State);
    }
}
