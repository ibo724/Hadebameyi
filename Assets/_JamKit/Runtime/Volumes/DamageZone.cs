using System.Collections.Generic;
using UnityEngine;

/// <summary>Hurts everything with Health inside, every tick (fire, acid, gas, electricity).</summary>
[AddComponentMenu("Hadebameyi/Hacim/Hasar Hacmi")]
public sealed class DamageZone : TriggerVolume
{
    [Min(0f), Tooltip("Saniyedeki hasar.")] public float damagePerSecond = 20f;
    public DamageType type = DamageType.Fire;
    [Min(0.05f), Tooltip("Hasarın kaç saniyede bir uygulanacağı.")] public float tick = 0.25f;

    private float next;
    private readonly List<GameObject> buffer = new List<GameObject>();
    protected override Color GizmoColor => new Color(1f, 0.55f, 0.1f, 0.25f);

    protected override void Awake()
    {
        base.Awake();
        if (filter == TriggerFilter.Player) filter = TriggerFilter.AnyHealth;
        once = false;
    }

    protected override void Update()
    {
        base.Update();
        if (Time.time < next || inside.Count == 0) return;
        next = Time.time + tick;
        buffer.Clear();
        buffer.AddRange(inside);
        foreach (GameObject who in buffer)
        {
            var health = who != null ? who.GetComponentInParent<Health>() : null;
            if (health != null)
                health.ApplyDamage(new DamageInfo(damagePerSecond * tick, type, gameObject, who.transform.position, Vector3.up));
        }
    }
}
