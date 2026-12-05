using UnityEngine;

/// <summary>Instant death zone (pits, lava, out of bounds). Objects without Health are disabled.</summary>
[AddComponentMenu("Hadebameyi/Hacim/Ölüm Hacmi")]
public sealed class KillVolume : TriggerVolume
{
    protected override Color GizmoColor => new Color(1f, 0.15f, 0.15f, 0.25f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Anything;
        once = false;
    }

    protected override void OnEntered(GameObject who)
    {
        var health = who.GetComponentInParent<Health>();
        if (health != null) health.Kill(gameObject);
        else if (who.GetComponentInParent<PlayerMotor>() == null) who.SetActive(false);
    }
}
