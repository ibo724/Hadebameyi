using UnityEngine;

/// <summary>
/// Remembers where the player was over the last second, so enemies aim like people: they see a
/// moment late (EnemyData.aimLag), so a player who keeps moving is harder to hit and one who stands
/// still is not. Sharp shooters (EnemyData.leadTarget) also predict a steady run from that late
/// look; only a change of direction beats them. Teleports and respawns clear the memory.
/// </summary>
public static class TargetTracker
{
    private const int Size = 96;
    /// <summary>A jump longer than this between two samples is a teleport, not movement (m).</summary>
    public const float TeleportDistance = 3f;

    private static readonly Vector3[] positions = new Vector3[Size];
    private static readonly float[] times = new float[Size];
    private static int head = -1, count, lastFrame = -1;

    public static int Count => count;

    /// <summary>Samples the player once per frame (whoever calls first).</summary>
    public static void Tick()
    {
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        PlayerMotor player = PlayerMotor.Current;
        if (player == null) { Clear(); return; }
        Record(player.transform.position, Time.time);
    }

    public static void Record(Vector3 position, float time)
    {
        if (count > 0)
        {
            if (time <= times[head]) return;
            if ((position - positions[head]).sqrMagnitude > TeleportDistance * TeleportDistance) Clear();
        }
        head = (head + 1) % Size;
        positions[head] = position;
        times[head] = time;
        count = Mathf.Min(count + 1, Size);
    }

    /// <summary>Where the player was at <paramref name="time"/> (interpolated, clamped to the memory).</summary>
    public static Vector3 PositionAt(float time)
    {
        if (count == 0) return Vector3.zero;
        if (time >= times[head]) return positions[head];
        for (int i = 1; i < count; i++)
        {
            int older = (head - i + Size) % Size, newer = (older + 1) % Size;
            if (times[older] > time) continue;
            float span = times[newer] - times[older];
            return Vector3.Lerp(positions[older], positions[newer], span > 0f ? (time - times[older]) / span : 1f);
        }
        return positions[(head - count + 1 + Size) % Size];
    }

    /// <summary>The player's average velocity over <paramref name="window"/> seconds ending at <paramref name="time"/>.</summary>
    public static Vector3 VelocityAt(float time, float window = 0.15f)
    {
        if (count < 2 || window <= 0f) return Vector3.zero;
        Vector3 v = (PositionAt(time) - PositionAt(time - window)) / window;
        v.y = 0f;
        return v;
    }

    /// <summary>
    /// What to add to an aim point on the player as they are now, for a shooter who sees
    /// <paramref name="lag"/> seconds late. With <paramref name="predict"/> the shooter extends the
    /// late look by the late velocity, so a steady run is hit and a sudden turn is missed.
    /// </summary>
    public static Vector3 AimOffset(float now, float lag, bool predict)
    {
        if (count < 2 || lag <= 0f) return Vector3.zero;
        Vector3 seen = PositionAt(now - lag);
        if (predict) seen += VelocityAt(now - lag) * lag;
        Vector3 offset = seen - PositionAt(now);
        offset.y = 0f;
        return offset;
    }

    /// <summary>Where the player is likely to be <paramref name="ahead"/> seconds from now, from their last motion.</summary>
    public static Vector3 Predict(float now, float ahead) => PositionAt(now) + VelocityAt(now) * ahead;

    /// <summary>Forgets the player's motion (teleport, respawn, new scene).</summary>
    public static void Clear()
    {
        head = -1;
        count = 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetAll()
    {
        Clear();
        lastFrame = -1;
    }
}
