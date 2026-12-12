using System.Collections.Generic;
using UnityEngine;

/// <summary>What one bullet did: where it ended and what it hit.</summary>
public struct ShotResult
{
    public Vector3 End;
    public int Hits;
    public bool Headshot;
    public bool Killed;
    public float Damage;
    /// <summary>The Health this bullet finished off, if any.</summary>
    public Health Victim;
}

/// <summary>
/// Hitscan bullets with distance falloff, weapon headshot bonus and penetration: a bullet can pass
/// through bodies and through cover thinner than the weapon's penetration depth, losing damage each
/// time. Applies stagger and gore power for enemy reactions and spawns impact effects on both sides.
/// </summary>
public static class WeaponBallistics
{
    private static readonly RaycastHit[] buffer = new RaycastHit[24];
    private static readonly HashSet<object> damaged = new HashSet<object>();

    public static ShotResult Fire(WeaponData d, GameObject shooter, Vector3 origin, Vector3 direction, float damageScale = 1f, float headshotScale = 1f)
    {
        var result = new ShotResult { End = origin + direction * d.range };
        damaged.Clear();
        float travelled = 0f;
        float damage = d.damage * damageScale;
        int pierce = d.penetration;
        Vector3 from = origin;
        Transform root = shooter != null ? shooter.transform : null;
        for (int step = 0; step < 8 && travelled < d.range; step++)
        {
            int count = Physics.RaycastNonAlloc(from, direction, buffer, d.range - travelled, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(buffer, 0, count, Comparer.Instance);
            RaycastHit hit = default;
            IDamageable target = null;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                if (root != null && buffer[i].transform.IsChildOf(root)) continue;
                target = Damage.Find(buffer[i].collider);
                if (target != null && damaged.Contains(Body(buffer[i].collider, target))) continue; // one hit per body per bullet
                hit = buffer[i];
                found = true;
                break;
            }
            if (!found) break;
            float distance = travelled + hit.distance;
            result.End = hit.point;

            if (target != null)
            {
                bool weak = hit.collider.TryGetComponent(out Hitbox box) && box.weakPoint;
                var info = new DamageInfo(damage * d.FalloffAt(distance) * (weak ? d.headshotMultiplier * headshotScale : 1f), DamageType.Bullet,
                    shooter, hit.point, direction, d.force)
                {
                    Stagger = d.stagger,
                    Gore = d.gore,
                };
                bool wasAlive = target.Alive;
                float applied = Damage.Apply(hit.collider, info);
                ImpactEffects.Hit(hit, true);
                damaged.Add(Body(hit.collider, target));
                if (applied > 0f)
                {
                    result.Hits++;
                    result.Damage += applied;
                    result.Headshot |= weak;
                    if (wasAlive && !target.Alive)
                    {
                        result.Killed = true;
                        result.Victim = hit.collider.GetComponentInParent<Health>();
                    }
                }
                if (pierce-- <= 0) break;
                damage *= d.penetrationDamage;
                travelled = distance + 0.01f;
                from = hit.point + direction * 0.01f;
                continue;
            }

            ImpactEffects.Hit(hit, false);
            if (pierce <= 0 || d.penetrationDepth <= 0f) break;
            // Through the wall: look back from beyond it for the exit face.
            Vector3 beyond = hit.point + direction * d.penetrationDepth;
            if (!hit.collider.Raycast(new Ray(beyond, -direction), out RaycastHit exit, d.penetrationDepth)) break;
            pierce--;
            damage *= d.penetrationDamage;
            float thickness = d.penetrationDepth - exit.distance;
            ImpactEffects.Hit(exit, false);
            travelled = distance + thickness + 0.01f;
            from = exit.point + direction * 0.01f;
        }
        EnemyBrain.BulletPassed(origin, result.End, shooter);
        return result;
    }

    /// <summary>Head and torso hitboxes of one character count as the same body.</summary>
    private static object Body(Collider collider, IDamageable target)
    {
        Health health = collider.GetComponentInParent<Health>();
        return health != null ? health : (object)target;
    }

    private sealed class Comparer : IComparer<RaycastHit>
    {
        public static readonly Comparer Instance = new Comparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
