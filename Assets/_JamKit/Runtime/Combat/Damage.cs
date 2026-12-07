using System.Collections.Generic;
using UnityEngine;

/// <summary>Helpers to deliver damage to whatever was hit.</summary>
public static class Damage
{
    private static readonly Collider[] overlap = new Collider[64];
    private static readonly HashSet<Health> seen = new HashSet<Health>();

    /// <summary>Finds the IDamageable for a collider: a Hitbox on it, else a Health above it.</summary>
    public static IDamageable Find(Collider collider)
    {
        if (collider == null) return null;
        if (collider.TryGetComponent(out Hitbox hitbox)) return hitbox;
        return collider.GetComponentInParent<Health>();
    }

    /// <summary>Applies damage to the collider's owner; pushes rigidbodies. Returns the amount applied.</summary>
    public static float Apply(Collider collider, DamageInfo info)
    {
        if (collider == null) return 0f;
        Rigidbody body = collider.attachedRigidbody;
        if (body != null && !body.isKinematic && info.Force > 0f)
            body.AddForceAtPosition(info.Direction * info.Force, info.Point, ForceMode.VelocityChange);
        return Deliver(collider, Find(collider), info);
    }

    private static float Deliver(Collider collider, IDamageable target, DamageInfo info)
    {
        float applied = target != null ? target.ApplyDamage(info) : 0f;
        if (applied > 0f && info.Force > 0f && collider.GetComponentInParent<PlayerMotor>() is PlayerMotor player)
            player.AddImpulse(info.Direction * info.Force);
        return applied;
    }

    /// <summary>
    /// Explosion-style damage: linear falloff to zero at the radius, each Health hit once,
    /// optionally only when nothing solid is between the centre and the target.
    /// </summary>
    public static int Radial(Vector3 center, float radius, float damage, DamageType type, GameObject source,
        float force = 8f, bool needsLineOfSight = true, float selfScale = 1f)
    {
        int count = Physics.OverlapSphereNonAlloc(center, radius, overlap, ~GameLayers.Bit(GameLayers.Viewmodel),
            QueryTriggerInteraction.Ignore);
        seen.Clear();
        int hits = 0;
        for (int i = 0; i < count; i++)
        {
            Collider c = overlap[i];
            Health health = c.GetComponentInParent<Health>();
            Vector3 closest = c.ClosestPoint(center);
            float distance = Vector3.Distance(center, closest);
            if (health != null && !seen.Add(health)) continue;
            if (needsLineOfSight && Blocked(center, closest, c)) continue;
            float scale = Falloff(distance, radius);
            if (source != null && c.transform.IsChildOf(source.transform)) scale *= selfScale;
            Vector3 direction = closest - center;
            if (direction.sqrMagnitude < 1e-4f) direction = Vector3.up;
            var info = new DamageInfo(damage * scale, type, source, closest, direction + Vector3.up * 0.3f, force * scale)
            {
                Stagger = scale,
                Gore = scale,
                // The blast hits the body as a whole; whichever part was found first only says where.
                HitPart = c.GetComponent<Hitbox>(),
            };
            Rigidbody body = c.attachedRigidbody;
            if (body != null && !body.isKinematic && info.Force > 0f)
                body.AddForceAtPosition(info.Direction * info.Force, info.Point, ForceMode.VelocityChange);
            if (Deliver(c, health != null ? (IDamageable)health : Find(c), info) > 0f) hits++;
        }
        return hits;
    }

    /// <summary>1 at the centre, 0 at the radius.</summary>
    public static float Falloff(float distance, float radius)
    {
        if (radius <= 0f) return 0f;
        return Mathf.Clamp01(1f - distance / radius);
    }

    private static bool Blocked(Vector3 from, Vector3 to, Collider target)
    {
        Vector3 d = to - from;
        float length = d.magnitude;
        if (length < 0.05f) return false;
        if (!Physics.Raycast(from, d / length, out RaycastHit hit, length, GameLayers.ShotMask, QueryTriggerInteraction.Ignore))
            return false;
        return hit.collider != target && hit.collider.attachedRigidbody != target.attachedRigidbody
            && !hit.transform.IsChildOf(target.transform.root);
    }
}
