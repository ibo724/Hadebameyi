using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Pooled URP decals (bullet holes, scorch marks, splats) that fade out after a while.</summary>
public static class Decals
{
    private const int Capacity = 192;
    private static readonly Queue<DecalProjector> pool = new Queue<DecalProjector>();
    private static readonly List<(DecalProjector projector, float bornAt, float life)> live = new List<(DecalProjector, float, float)>();
    private static VfxConfig config;
    private static Transform root;

    /// <summary>Projects a decal onto the surface at point, facing along -normal. life 0 = stays until recycled.</summary>
    public static DecalProjector Spawn(DecalKind kind, Vector3 point, Vector3 normal, float size, float life = 20f, Transform parent = null)
    {
        if (!Ensure()) return null;
        Material material = config.For(kind);
        if (material == null) return null;
        DecalProjector projector = pool.Dequeue();
        if (projector == null) projector = Create();
        pool.Enqueue(projector);
        live.RemoveAll(l => l.projector == projector);
        projector.transform.SetParent(parent != null ? parent : root, true);
        projector.transform.SetPositionAndRotation(point + normal * 0.05f,
            Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        projector.size = new Vector3(size, size, 0.25f);
        projector.material = material;
        projector.fadeFactor = 1f;
        projector.gameObject.SetActive(true);
        live.Add((projector, Time.time, life));
        return projector;
    }

    /// <summary>Called by the effect host every frame: fades decals out over their last two seconds.</summary>
    public static void Tick()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            (DecalProjector projector, float born, float life) = live[i];
            if (projector == null) { live.RemoveAt(i); continue; }
            if (life <= 0f) continue;
            float left = born + life - Time.time;
            projector.fadeFactor = Mathf.Clamp01(left / 2f);
            if (left <= 0f)
            {
                projector.gameObject.SetActive(false);
                live.RemoveAt(i);
            }
        }
    }

    private static bool Ensure()
    {
        if (root != null) return config != null;
        config = Resources.Load<VfxConfig>(VfxConfig.ResourcePath);
        root = VfxHost.Root;
        for (int i = 0; i < Capacity; i++) pool.Enqueue(Create());
        return config != null;
    }

    private static DecalProjector Create()
    {
        var go = new GameObject("Decal");
        go.transform.SetParent(root, false);
        var projector = go.AddComponent<DecalProjector>();
        projector.pivot = new Vector3(0f, 0f, 0.125f);
        go.SetActive(false);
        return projector;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        pool.Clear();
        live.Clear();
        root = null;
        config = null;
    }
}
