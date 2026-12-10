using UnityEngine;

/// <summary>
/// A weak point that blows up (a grenade belt, an explosive vest): put it on a part with a Hitbox.
/// Enough damage to that part sets it off: an explosion that hurts its wearer and everyone around
/// (squadmates included). The hit marker shows it as a weak point.
/// </summary>
[RequireComponent(typeof(Hitbox))]
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Patlayan Zayıf Nokta")]
public sealed class ExplosiveWeakPoint : MonoBehaviour
{
    [DisplayLabel("Dayanıklılık")] [Min(1f), Tooltip("Bu parçaya bu kadar hasar gelince patlar.")] public float toughness = 25f;
    [DisplayLabel("Patlama hasarı")] [Min(0f)] public float damage = 90f;
    [DisplayLabel("Patlama yarıçapı")] [Min(0.5f)] public float radius = 4.5f;
    [DisplayLabel("Patlama sesi")] public SoundCue sound;

    private Hitbox hitbox;
    private Health owner;
    private float taken;
    private bool spent;

    public bool Spent => spent;

    private void Awake()
    {
        hitbox = GetComponent<Hitbox>();
        hitbox.weakPoint = true;
        owner = GetComponentInParent<Health>();
    }

    private void OnEnable()
    {
        if (owner != null) owner.Damaged += OnDamaged;
    }

    private void OnDisable()
    {
        if (owner != null) owner.Damaged -= OnDamaged;
    }

    private void OnDamaged(DamageInfo info)
    {
        if (spent || info.HitPart != hitbox) return;
        taken += info.Amount;
        if (taken >= toughness) Detonate(info.Source);
    }

    /// <summary>Sets it off now.</summary>
    public void Detonate(GameObject cause = null)
    {
        if (spent) return;
        spent = true;
        Vector3 at = transform.position;
        GameObject source = owner != null ? owner.gameObject : gameObject;
        Vfx.Play(VfxKind.Explosion, at, Vector3.up, 1.1f);
        Decals.Spawn(DecalKind.Scorch, at + Vector3.down * 0.9f, Vector3.up, 2.5f, 30f);
        AudioService.Play(sound, at);
        CameraShake.Add(0.6f);
        NoiseSystem.Emit(at, 30f, source);
        Damage.Radial(at, radius, damage, DamageType.Explosion, source, 10f);
        if (owner != null && owner.Alive) owner.Kill(cause != null ? cause : source);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
    }
}
