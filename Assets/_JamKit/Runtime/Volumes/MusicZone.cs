using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// While the player is inside, music stays at least at this level (a tense corridor) or switches to
/// another set (a boss room). Read by MusicDirector.
/// </summary>
[AddComponentMenu("Hadebameyi/Hacim/Müzik Bölgesi")]
public sealed class MusicZone : TriggerVolume
{
    [Range(0, 3), Tooltip("İçerideyken müzik en az bu düzeyde: 1 gerilim, 2 çatışma.")] public int level = 1;
    [Tooltip("Doluysa içerideyken bu set çalar (boss odası, kovalamaca).")] public MusicSet set;

    /// <summary>Zones the player is in, in the order they were entered.</summary>
    public static readonly List<MusicZone> Occupied = new List<MusicZone>();

    protected override Color GizmoColor => new Color(1f, 0.45f, 0.75f, 0.2f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Player;
        once = false;
    }

    protected override void Update()
    {
        base.Update();
        bool playerInside = inside.Count > 0;
        bool listed = Occupied.Contains(this);
        if (playerInside && !listed) Occupied.Add(this);
        else if (!playerInside && listed) Occupied.Remove(this);
    }

    private void OnDisable() => Occupied.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Occupied.Clear();
}
