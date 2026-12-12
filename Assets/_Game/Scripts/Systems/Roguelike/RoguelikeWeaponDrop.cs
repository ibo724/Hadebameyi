using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A weapon pickup that rolls its weapon every level from the level's pool, never one the player
/// already carries. With nothing left to give it stays away.
/// </summary>
[RequireComponent(typeof(Pickup))]
[AddComponentMenu("Hadebameyi/Roguelike/Rastgele Silah")]
public sealed class RoguelikeWeaponDrop : MonoBehaviour
{
    [Tooltip("Seçilecek silahlar. Boşsa bölüm yöneticisinin listesi.")] public WeaponData[] pool = new WeaponData[0];

    // Awake: the pickup shows the weapon's model in its own Start, so the weapon is chosen before that.
    private void Awake()
    {
        WeaponData[] from = pool;
        if (from == null || from.Length == 0)
        {
            var level = FindAnyObjectByType<RoguelikeLevel>();
            if (level != null) from = level.weaponPool;
        }
        var fresh = new List<WeaponData>();
        if (from != null)
            foreach (WeaponData w in from)
                if (w != null && !Carried(w)) fresh.Add(w);
        if (fresh.Count == 0)
        {
            gameObject.SetActive(false);
            return;
        }
        GetComponent<Pickup>().weapon = fresh[Random.Range(0, fresh.Count)];
    }

    private static bool Carried(WeaponData w)
    {
        foreach (RoguelikeRun.SavedWeapon s in RoguelikeRun.Weapons)
            if (s.data == w) return true;
        return false;
    }
}
