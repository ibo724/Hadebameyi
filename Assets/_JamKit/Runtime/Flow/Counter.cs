using UnityEngine;
using UnityEngine.Events;

/// <summary>Counts Add() calls ("3 fuses placed", "5 enemies down") and fires onReached at the target.</summary>
[AddComponentMenu("Hadebameyi/Akış/Sayaç")]
public sealed class Counter : MonoBehaviour
{
    [Min(1)] public int target = 3;
    [Tooltip("Hedefe ulaşınca HUD'da bildirim (boşsa gösterilmez). {0} = sayı, {1} = hedef.")] public string toast = "";
    public UnityEvent onReached = new UnityEvent();

    public int Value { get; private set; }
    public bool Reached => Value >= target;

    public void Add() => Add(1);

    public void Add(int amount)
    {
        if (Reached) return;
        Value = Mathf.Max(0, Value + amount);
        if (!string.IsNullOrEmpty(toast)) HudController.Toast(string.Format(toast, Value, target), 1.5f);
        if (Reached) onReached.Invoke();
    }

    public void ResetCount() => Value = 0;
}
