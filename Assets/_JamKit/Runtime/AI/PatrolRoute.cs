using UnityEngine;

/// <summary>Patrol path made of this object's children (in order). Drawn as a line in the Scene view.</summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Devriye Yolu")]
public sealed class PatrolRoute : MonoBehaviour
{
    [Tooltip("Sona gelince başa döner (kapalıysa geri gelir).")] public bool loop = true;
    [Min(0f), Tooltip("Her noktada bekleme (sn).")] public float waitSeconds = 1f;

    public int Count => transform.childCount;
    public Vector3 Point(int i) => transform.GetChild(Mathf.Clamp(i, 0, Count - 1)).position;

    /// <summary>Next index for loop or ping-pong travel. direction is +1/-1 and may flip.</summary>
    public int Next(int current, ref int direction)
    {
        if (Count <= 1) return 0;
        if (loop) return (current + 1) % Count;
        int next = current + direction;
        if (next < 0 || next >= Count)
        {
            direction = -direction;
            next = current + direction;
        }
        return next;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
        for (int i = 0; i < Count; i++)
        {
            Gizmos.DrawWireSphere(Point(i), 0.25f);
            if (i < Count - 1) Gizmos.DrawLine(Point(i), Point(i + 1));
            else if (loop && Count > 2) Gizmos.DrawLine(Point(i), Point(0));
        }
    }
}
