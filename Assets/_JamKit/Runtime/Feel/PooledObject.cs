using UnityEngine;

/// <summary>Remembers which prefab a pooled instance came from.</summary>
public sealed class PooledObject : MonoBehaviour
{
    [HideInInspector] public GameObject prefab;

    /// <summary>For UnityEvents: return this object to its pool.</summary>
    public void Despawn() => Pool.Despawn(gameObject);
}
