using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Prefab pooling for effects, projectiles and debris. Spawn instead of Instantiate,
/// Despawn instead of Destroy. Particle systems restart automatically.
/// </summary>
public static class Pool
{
    private static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private static Transform root;

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = 0f)
    {
        if (prefab == null) return null;
        if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
        {
            pool = new ObjectPool<GameObject>(
                () => Create(prefab),
                go => go.SetActive(true),
                go => { go.SetActive(false); go.transform.SetParent(Root, false); },
                go => Object.Destroy(go),
                collectionCheck: false, defaultCapacity: 8, maxSize: 128);
            pools[prefab] = pool;
        }
        GameObject instance = pool.Get();
        instance.transform.SetPositionAndRotation(position, rotation);
        foreach (ParticleSystem ps in instance.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Clear(true);
            ps.Play(true);
        }
        if (lifetime > 0f) FeelHost.Run(DespawnLater(instance, lifetime));
        return instance;
    }

    public static void Despawn(GameObject instance)
    {
        if (instance == null) return;
        var tag = instance.GetComponent<PooledObject>();
        if (tag != null && tag.prefab != null && pools.TryGetValue(tag.prefab, out ObjectPool<GameObject> pool) && instance.activeSelf)
            pool.Release(instance);
        else if (tag == null)
            Object.Destroy(instance);
    }

    public static int CountActive(GameObject prefab) => pools.TryGetValue(prefab, out var p) ? p.CountActive : 0;
    public static int CountAll(GameObject prefab) => pools.TryGetValue(prefab, out var p) ? p.CountAll : 0;

    private static GameObject Create(GameObject prefab)
    {
        GameObject go = Object.Instantiate(prefab, Root);
        go.name = prefab.name;
        go.AddComponent<PooledObject>().prefab = prefab;
        return go;
    }

    private static IEnumerator DespawnLater(GameObject instance, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        Despawn(instance);
    }

    private static Transform Root
    {
        get
        {
            if (root == null)
            {
                var go = new GameObject("[Pool]");
                Object.DontDestroyOnLoad(go);
                root = go.transform;
            }
            return root;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pools.Clear();
        root = null;
    }
}
