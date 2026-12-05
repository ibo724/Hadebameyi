using UnityEngine;

/// <summary>Saves the respawn point when the player walks in. Uses the 'spawnPoint' child or the volume centre.</summary>
[AddComponentMenu("Hadebameyi/Hacim/Kontrol Noktası")]
public sealed class CheckpointVolume : TriggerVolume
{
    [Tooltip("Doğma yeri ve yönü (boşsa hacmin tabanı).")] public Transform spawnPoint;
    public string message = "Kontrol noktası";
    [Tooltip("Girince can dolsun.")] public bool healPlayer;

    public static CheckpointVolume Last { get; private set; }
    protected override Color GizmoColor => new Color(0.3f, 1f, 0.4f, 0.25f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Player;
        once = true;
    }

    protected override void OnEntered(GameObject who)
    {
        var motor = who.GetComponent<PlayerMotor>();
        if (motor == null) return;
        Last = this;
        Vector3 feet = spawnPoint != null ? spawnPoint.position
            : transform.TransformPoint(GetComponent<BoxCollider>().center) - Vector3.up * (GetComponent<BoxCollider>().size.y * 0.5f * transform.lossyScale.y);
        float yaw = spawnPoint != null ? spawnPoint.eulerAngles.y : transform.eulerAngles.y;
        motor.SetSpawn(feet, yaw);
        if (healPlayer) who.GetComponent<Health>()?.Restore();
        if (!string.IsNullOrEmpty(message)) HudController.Toast(message, 2f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Last = null;
}
