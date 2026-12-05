using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Counts of carried items on the player (keys, parts, collectibles).</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Envanter")]
public sealed class PlayerInventory : MonoBehaviour
{
    private readonly Dictionary<ItemDefinition, int> counts = new Dictionary<ItemDefinition, int>();

    public static PlayerInventory Current { get; private set; }
    /// <summary>(item, new count)</summary>
    public event Action<ItemDefinition, int> Changed;

    private void OnEnable() => Current = this;
    private void OnDisable() { if (Current == this) Current = null; }

    public int Count(ItemDefinition item) => item != null && counts.TryGetValue(item, out int n) ? n : 0;
    public bool Has(ItemDefinition item, int amount = 1) => Count(item) >= amount;

    public void Add(ItemDefinition item, int amount = 1)
    {
        if (item == null || amount <= 0) return;
        counts[item] = Count(item) + amount;
        Changed?.Invoke(item, counts[item]);
    }

    public bool Remove(ItemDefinition item, int amount = 1)
    {
        if (!Has(item, amount)) return false;
        counts[item] = Count(item) - amount;
        Changed?.Invoke(item, counts[item]);
        return true;
    }

    public IEnumerable<KeyValuePair<ItemDefinition, int>> All => counts;
}
