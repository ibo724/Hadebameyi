using UnityEngine;
using UnityEngine.AI;

/// <summary>Shared movement math for enemy abilities: jump arcs, quick straight runs on the NavMesh, flight on and off the NavMesh.</summary>
public static class AbilityMotion
{
    /// <summary>A point on a jump arc from <paramref name="a"/> to <paramref name="b"/> that peaks <paramref name="height"/> above the higher end; t 0..1.</summary>
    public static Vector3 Arc(Vector3 a, Vector3 b, float height, float t)
    {
        t = Mathf.Clamp01(t);
        Vector3 p = Vector3.Lerp(a, b, t);
        float baseline = Mathf.Lerp(a.y, b.y, t);
        float lift = Mathf.Max(a.y, b.y) + height - Mathf.Lerp(a.y, b.y, 0.5f);
        p.y = baseline + 4f * lift * t * (1f - t);
        return p;
    }

    /// <summary>The arc does not pass through walls or ceilings (checked in segments, a metre above the feet).</summary>
    public static bool ArcClear(Vector3 a, Vector3 b, float height, int segments = 8)
    {
        Vector3 previous = a + Vector3.up;
        for (int i = 1; i <= segments; i++)
        {
            Vector3 next = Arc(a, b, height, i / (float)segments) + Vector3.up;
            if (Physics.Linecast(previous, next, GameLayers.SightMask, QueryTriggerInteraction.Ignore)) return false;
            previous = next;
        }
        return true;
    }

    /// <summary>The nearest NavMesh point within <paramref name="radius"/>.</summary>
    public static bool OnNavMesh(Vector3 point, float radius, out Vector3 result)
    {
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }
        result = point;
        return false;
    }

    /// <summary>How far it can run straight along the NavMesh from <paramref name="from"/> (up to <paramref name="distance"/>).</summary>
    public static float ClearRun(Vector3 from, Vector3 direction, float distance)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return 0f;
        return NavMesh.Raycast(from, from + direction.normalized * distance, out NavMeshHit hit, NavMesh.AllAreas) ? hit.distance : distance;
    }

    /// <summary>From <paramref name="from"/> (eye height) there is a clear line to the player's eyes.</summary>
    public static bool SeesPlayer(Vector3 from, PlayerMotor player) =>
        player != null && !Physics.Linecast(from, player.EyePosition, GameLayers.SightMask, QueryTriggerInteraction.Ignore);

    /// <summary>Moves the enemy along the NavMesh this frame (a dash, a dodge, a charge); false if a wall stopped most of it.</summary>
    public static bool Step(EnemyBrain brain, Vector3 direction, float distance)
    {
        NavMeshAgent agent = brain.Agent;
        direction.y = 0f;
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || direction.sqrMagnitude < 0.0001f) return false;
        Vector3 before = brain.transform.position;
        agent.Move(direction.normalized * distance);
        return (brain.transform.position - before).magnitude >= distance * 0.4f;
    }

    /// <summary>Leaves the NavMesh for a jump: the agent stops driving the body.</summary>
    public static void BeginFlight(EnemyBrain brain)
    {
        NavMeshAgent agent = brain.Agent;
        if (agent != null && agent.enabled) agent.enabled = false;
    }

    /// <summary>Lands at <paramref name="feet"/> and gives the body back to the agent.</summary>
    public static void EndFlight(EnemyBrain brain, Vector3 feet)
    {
        brain.transform.position = feet;
        NavMeshAgent agent = brain.Agent;
        if (agent == null || brain.State == EnemyState.Dead) return;
        agent.enabled = true;
        if (OnNavMesh(feet, 2f, out Vector3 ground)) agent.Warp(ground);
        brain.Resume();
    }

    public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
