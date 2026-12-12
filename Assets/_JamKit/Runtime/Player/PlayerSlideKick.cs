using UnityEngine;

/// <summary>
/// Sliding into an enemy kicks it: one hit per slide that hurts and staggers (knocks it off balance,
/// so it stops shooting for a moment). Hit stop, shake and a hit marker sell the impact.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Oyuncu/Kayma Tekmesi")]
public sealed class PlayerSlideKick : MonoBehaviour
{
    [Min(0f), Tooltip("Tekme hasarı.")] public float damage = 45f;
    [Min(0.2f), Tooltip("Önündeki ne kadar uzağa yetişir (m).")] public float reach = 1.1f;
    [Min(0.1f), Tooltip("Tekmenin genişliği (yarıçap, m).")] public float radius = 0.45f;
    [Range(0f, 1f), Tooltip("Sendeleme (1 = tam).")] public float stagger = 1f;
    [Min(0f), Tooltip("İtme (m/sn).")] public float force = 7f;
    [Range(0f, 1f), Tooltip("Tekmeden sonra oyuncunun hızından kalan pay (çarpınca yavaşlar).")] public float keepSpeed = 0.45f;
    public SoundCue hitSound;

    private PlayerMotor motor;
    private Health own;
    private bool usedThisSlide;
    private readonly RaycastHit[] hits = new RaycastHit[12];

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        own = GetComponent<Health>();
    }

    private void Update()
    {
        if (!motor.IsSliding)
        {
            usedThisSlide = false;
            return;
        }
        if (usedThisSlide) return;
        Vector3 flat = Vector3.ProjectOnPlane(motor.Velocity, Vector3.up);
        if (flat.sqrMagnitude < 1f) return;
        Vector3 dir = flat.normalized;
        Vector3 origin = transform.position + Vector3.up * 0.55f;
        int count = Physics.SphereCastNonAlloc(origin, radius, dir, hits, reach, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i].collider;
            Health target = c.GetComponentInParent<Health>();
            if (target == null || target == own || !target.Alive) continue;
            Kick(c, hits[i].point == Vector3.zero ? c.bounds.center : hits[i].point, dir, target);
            return;
        }
    }

    private void Kick(Collider c, Vector3 point, Vector3 dir, Health target)
    {
        usedThisSlide = true;
        var info = new DamageInfo(damage * PlayerModifiers.Damage, DamageType.Melee, gameObject, point, dir, force)
        {
            Stagger = stagger,
            Gore = 0.3f,
        };
        if (Damage.Apply(c, info) <= 0f) return;
        bool kill = !target.Alive;
        HudController.ShowHitMarker(false, kill);
        AudioService.Play2D(hitSound);
        CameraShake.Add(0.35f);
        HitStop.Do(kill ? 0.1f : 0.07f);
        Vfx.Play(VfxKind.Dust, point, -dir, 0.8f);
        motor.AddImpulse(-dir * motor.HorizontalSpeed * (1f - keepSpeed));
        if (kill && PlayerWeapons.Current != null) PlayerWeapons.Current.ReportKill(target);
    }
}
