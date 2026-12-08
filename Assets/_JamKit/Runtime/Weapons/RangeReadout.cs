using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shooting-range board: writes the last hit on any enemy or target inside its area: damage, body
/// part, distance from the player, health left. For tuning weapons at 10 / 25 / 50 m.
/// </summary>
[AddComponentMenu("Hadebameyi/Savaş/Atış Poligonu Tabelası")]
public sealed class RangeReadout : MonoBehaviour
{
    public TextMesh text;
    [Tooltip("İzlenen alan (bu nesneye göre, dünya ekseninde).")] public Bounds area = new Bounds(new Vector3(30f, 1f, 0f), new Vector3(64f, 4f, 6f));

    private readonly Dictionary<Health, Action<DamageInfo>> watched = new Dictionary<Health, Action<DamageInfo>>();
    private readonly List<Health> gone = new List<Health>();
    private float nextScan;

    private void Update()
    {
        if (Time.time < nextScan) return;
        nextScan = Time.time + 0.3f;
        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == null || watched.ContainsKey(e.Health) || !area.Contains(e.transform.position - transform.position)) continue;
            Health health = e.Health;
            Action<DamageInfo> handler = info => Show(health, info);
            health.Damaged += handler;
            watched.Add(health, handler);
        }
        gone.Clear();
        foreach (KeyValuePair<Health, Action<DamageInfo>> pair in watched) if (pair.Key == null) gone.Add(pair.Key);
        foreach (Health h in gone) watched.Remove(h);
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<Health, Action<DamageInfo>> pair in watched)
            if (pair.Key != null) pair.Key.Damaged -= pair.Value;
    }

    private void Show(Health health, DamageInfo info)
    {
        if (text == null) return;
        PlayerMotor player = PlayerMotor.Current;
        float distance = player != null ? Vector3.Distance(player.EyePosition, info.Point) : 0f;
        string part = info.HitPart == null ? "gövde" : info.WeakPoint ? "kafa" : PartName(info.HitPart.part);
        text.text = $"Son isabet: {info.Amount:0} hasar · {part} · {distance:0} m\n"
            + (health.Alive ? $"Kalan can: {health.Current:0} / {health.maximum:0}" : "ÖLDÜ");
    }

    private static string PartName(BodyPart part)
    {
        switch (part)
        {
            case BodyPart.Head: return "kafa";
            case BodyPart.Arm: return "kol";
            case BodyPart.Leg: return "bacak";
            default: return "gövde";
        }
    }
}
