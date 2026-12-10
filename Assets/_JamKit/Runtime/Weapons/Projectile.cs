using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A moving shot (rocket, grenade, fireball, arrow). Sweeps a sphere each frame instead of using
/// physics, so it never tunnels. Explodes on impact or after a fuse; can bounce. Pooled: build
/// one template with Projectile.Template and spawn copies through Pool.
/// </summary>
public sealed class Projectile : MonoBehaviour
{
    public float speed = 30f;
    public float gravity;
    [Tooltip("0 = yalnız çarptığı şeye hasar; büyükse alan hasarı (m).")] public float explosionRadius;
    public float damage = 50f;
    public float force = 6f;
    public float radius = 0.1f;
    [Tooltip("Bu süre sonunda patlar (0 = yalnız çarpınca).")] public float fuse;
    [Tooltip("Çarpınca seker (el bombası).")] public bool bounce;
    [Tooltip("Sekerken canlı bir şeye (oyuncu, düşman) çarpınca hemen patlar. Kapalıysa ondan da seker ve fitili bekler: kaçmaya vakit kalır.")]
    public bool burstOnTargets = true;
    public float lifetime = 8f;
    [Range(0f, 1f), Tooltip("Atan kişi kendi patlamasından bu oranda hasar alır.")] public float selfDamage = 0.4f;
    public SoundCue impactSound;
    [Tooltip("Sekince çalar (el bombası).")] public SoundCue bounceSound;

    /// <summary>Shots in flight; enemies scan it for grenades to run from.</summary>
    public static readonly List<Projectile> Live = new List<Projectile>();

    private Vector3 velocity;
    private float bornAt;
    private GameObject owner;

    public GameObject Owner => owner;
    public bool Explosive => explosionRadius > 0f;
    public Vector3 Velocity => velocity;

    private void OnEnable() => Live.Add(this);
    private void OnDisable() => Live.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Live.Clear();
    private readonly RaycastHit[] hits = new RaycastHit[8];

    public void Launch(Vector3 position, Vector3 direction, GameObject shooter, Vector3 inheritVelocity = default)
    {
        transform.position = position;
        transform.rotation = Quaternion.LookRotation(direction);
        velocity = direction.normalized * speed + inheritVelocity;
        owner = shooter;
        bornAt = Time.time;
        var trail = GetComponent<TrailRenderer>();
        if (trail != null) trail.Clear();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if ((fuse > 0f && Time.time - bornAt >= fuse) || Time.time - bornAt >= lifetime)
        {
            Detonate(transform.position, Vector3.up, null);
            return;
        }
        velocity += Vector3.up * (gravity * dt);
        Vector3 step = velocity * dt;
        float distance = step.magnitude;
        if (distance < 1e-5f) return;
        int count = Physics.SphereCastNonAlloc(transform.position, radius, step / distance, hits, distance,
            GameLayers.ShotMask | GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore);
        RaycastHit best = default;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            if (owner != null && hits[i].transform.IsChildOf(owner.transform)) continue;
            if (hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; }
        }
        if (nearest == float.MaxValue)
        {
            transform.position += step;
            transform.rotation = Quaternion.LookRotation(velocity);
            return;
        }
        Vector3 point = best.distance > 0f ? best.point : transform.position;
        if (bounce && (!burstOnTargets || Damage.Find(best.collider) == null))
        {
            transform.position = point + best.normal * (radius + 0.02f);
            if (bounceSound != null && velocity.sqrMagnitude > 4f) AudioService.Play(bounceSound, point);
            velocity = Vector3.Reflect(velocity, best.normal) * 0.45f;
            if (velocity.magnitude < 1f) velocity = Vector3.zero;
            return;
        }
        Detonate(point, best.normal, best.collider);
    }

    private void Detonate(Vector3 point, Vector3 normal, Collider direct)
    {
        if (explosionRadius > 0f)
        {
            Damage.Radial(point + normal * 0.2f, explosionRadius, damage, DamageType.Explosion, owner, force, true, selfDamage);
            Vfx.Play(VfxKind.Explosion, point + normal * 0.2f, normal, explosionRadius / 4f);
            if (direct != null && Damage.Find(direct) == null) Decals.Spawn(DecalKind.Scorch, point, normal, explosionRadius * 0.6f, 30f);
            NoiseSystem.Emit(point, 30f, owner);
            if (PlayerMotor.Current != null)
                CameraShake.Add(Mathf.Clamp01(1f - Vector3.Distance(PlayerMotor.Current.transform.position, point) / (explosionRadius * 3f)) * 0.7f);
        }
        else if (direct != null)
        {
            Damage.Apply(direct, new DamageInfo(damage, DamageType.Bullet, owner, point, velocity.normalized, force));
            Vfx.Play(Damage.Find(direct) != null ? VfxKind.Splash : VfxKind.Sparks, point, normal);
        }
        if (impactSound != null) AudioService.Play(impactSound, point);
        Pool.Despawn(gameObject);
    }

    /// <summary>Builds an inactive template (a small glowing shape with a trail) to spawn copies from.</summary>
    public static GameObject Template(string name, Color color, float size, GameObject model = null)
    {
        var go = new GameObject("Mermi_" + name);
        go.SetActive(false);
        Object.DontDestroyOnLoad(go);
        var material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", color * 1.5f);
        if (model != null)
        {
            // An AssetPack model (grenade, rocket) as the look: no colliders or scripts, centred on the shot.
            GameObject look = Object.Instantiate(model, go.transform, false);
            foreach (Collider c in look.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (MonoBehaviour m in look.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            var renderers = look.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
                look.transform.localPosition = -b.center;
            }
        }
        else
        {
            var shape = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(shape.GetComponent<Collider>()); // Destroy would leave it on copies made this frame
            shape.transform.SetParent(go.transform, false);
            shape.transform.localScale = new Vector3(size, size, size * 2.2f);
            shape.GetComponent<Renderer>().sharedMaterial = material;
            shape.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.25f;
        trail.widthMultiplier = size * 0.8f;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        trail.material = material;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.AddComponent<Projectile>();
        return go;
    }
}
