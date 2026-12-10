using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Commander: squadmates near it react faster, aim better and fire more often, and it barks orders
/// that make the squad rethink at once. When it dies the squad loses its nerve for a few seconds:
/// slow, shaky and loud about it. The answer: find it (antenna, it hangs back) and take it out first.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Komuta")]
public sealed class AbilityCommandAura : EnemyAbility
{
    [DisplayLabel("Aura yarıçapı")] [Min(1f), Tooltip("Bu yarıçaptaki arkadaşları güçlenir (m).")] public float radius = 16f;
    [DisplayLabel("Tepki çarpanı")] [Range(0.2f, 1f), Tooltip("Arkadaşların tepki ve düşünme süresi çarpanı (küçük = hızlı).")] public float reaction = 0.7f;
    [DisplayLabel("Sapma çarpanı")] [Range(0.2f, 1f), Tooltip("Arkadaşların atış sapması çarpanı (küçük = isabetli).")] public float spread = 0.75f;
    [DisplayLabel("Atış arası çarpanı")] [Range(0.2f, 1f)] public float fireInterval = 0.85f;
    [DisplayLabel("Emir aralığı")] [Min(1f), Tooltip("Kaç saniyede bir emir verir (sn).")] public float orderInterval = 9f;
    [DisplayLabel("Emirler")] public string[] orders = { "Kuşatın onu!", "Baskı ateşi, şimdi!", "Sıkıştırın!", "Bırakmayın, ilerleyin!" };
    [DisplayLabel("Bozgun süresi")] [Min(0f), Tooltip("Komutan ölünce arkadaşlarının sarsıldığı süre (sn).")] public float panicSeconds = 5f;
    [DisplayLabel("Bozgun yarıçapı")] [Min(0f)] public float panicRadius = 25f;
    [DisplayLabel("Haykırış: bozgun")] public string barkPanic = "Komutan düştü!";

    private readonly HashSet<EnemyBrain> boosted = new HashSet<EnemyBrain>();
    private readonly HashSet<EnemyBrain> panicked = new HashSet<EnemyBrain>();
    private readonly List<EnemyBrain> scratch = new List<EnemyBrain>();
    private readonly object panicKey = new object();
    private float nextScan, nextOrder, panicUntil;
    private int orderIndex;

    public override string Label => "Komuta";
    public override bool Passive => true;

    private void Start()
    {
        if (Brain != null && Brain.Health != null) Brain.Health.Died += OnDied;
    }

    private void OnDestroy()
    {
        if (Brain != null && Brain.Health != null) Brain.Health.Died -= OnDied;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ClearAll(boosted, this);
        ClearAll(panicked, panicKey);
    }

    private void Update()
    {
        if (Brain == null) return;
        if (Brain.State == EnemyState.Dead)
        {
            if (panicked.Count > 0 && Time.time >= panicUntil) ClearAll(panicked, panicKey);
            return;
        }
        if (Brain.dormant || (Brain.data != null && Brain.data.passive))
        {
            ClearAll(boosted, this); // a gallery statue commands no one
            return;
        }
        if (Time.time >= nextScan)
        {
            nextScan = Time.time + 0.4f;
            Scan();
        }
        if (Brain.State == EnemyState.Combat && Time.time >= nextOrder && orders.Length > 0)
        {
            nextOrder = Time.time + orderInterval;
            Brain.Shout(orders[orderIndex++ % orders.Length], true);
            foreach (EnemyBrain e in boosted) if (e != null) e.Rethink();
        }
    }

    /// <summary>Boosts everyone alive within the radius, drops those who left it.</summary>
    private void Scan()
    {
        var aura = new EnemyBrain.Boost { reaction = reaction, spread = spread, fireInterval = fireInterval };
        float r2 = radius * radius;
        scratch.Clear();
        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == null || e == Brain || e.State == EnemyState.Dead || e.dormant) continue;
            if ((e.transform.position - transform.position).sqrMagnitude > r2) continue;
            scratch.Add(e);
            e.SetBoost(this, aura);
        }
        foreach (EnemyBrain e in boosted) if (e != null && !scratch.Contains(e)) e.ClearBoost(this);
        boosted.Clear();
        foreach (EnemyBrain e in scratch) boosted.Add(e);
    }

    private void OnDied(DamageInfo info)
    {
        ClearAll(boosted, this);
        var shaken = new EnemyBrain.Boost { reaction = 1.8f, spread = 1.7f, fireInterval = 1.3f };
        bool shouted = false;
        foreach (EnemyBrain e in EnemyBrain.All)
        {
            if (e == null || e == Brain || e.State == EnemyState.Dead || e.dormant) continue;
            if ((e.transform.position - transform.position).sqrMagnitude > panicRadius * panicRadius) continue;
            e.SetBoost(panicKey, shaken);
            panicked.Add(e);
            if (!shouted && e.State == EnemyState.Combat)
            {
                e.CallOut(barkPanic);
                shouted = true;
            }
        }
        panicUntil = Time.time + panicSeconds;
    }

    private static void ClearAll(HashSet<EnemyBrain> set, object key)
    {
        foreach (EnemyBrain e in set) if (e != null) e.ClearBoost(key);
        set.Clear();
    }
}
