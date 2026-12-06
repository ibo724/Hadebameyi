using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A physics object the player can pick up (E), carry, drop (E) or throw (left click). Heavier
/// objects fly slower. Hard impacts make a sound enemies can hear (a thrown bottle distracts a
/// guard) and a thrown object hurts what it hits. Sockets accept it by its key.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Etkileşim/Taşınabilir")]
public sealed class Carryable : MonoBehaviour, IInteractable
{
    [Tooltip("Yuvaların tanıdığı ad: \"Pil\", \"Kafatasi\". Boşsa yalnız her şeyi kabul eden yuvalara girer.")] public string key = "";
    public string prompt = "Al";
    [Tooltip("Oyuncunun taşıyabileceğinden ağırsa görünen yazı.")] public string heavyPrompt = "Çok ağır";
    [Tooltip("Sol tıkla fırlatılabilir.")] public bool throwable = true;
    [Min(0f), Tooltip("Fırlatılınca hızlı çarptığı şeye verdiği hasar.")] public float throwDamage = 15f;
    [Min(0f), Tooltip("Sert çarpınca düşmanların duyduğu ses yarıçapı (m): dikkat dağıtmak için.")] public float noiseRadius = 12f;
    [Tooltip("Çarpma sesi; boşsa nesnenin yüzey sesi (metal, ahşap...).")] public SoundCue impactSound;
    public UnityEvent onPickedUp = new UnityEvent();
    public UnityEvent onDropped = new UnityEvent();
    public UnityEvent onThrown = new UnityEvent();

    public static readonly List<Carryable> All = new List<Carryable>();

    public Rigidbody Body => body != null ? body : body = GetComponent<Rigidbody>();
    public Carrier HeldBy { get; private set; }
    public bool Held => HeldBy != null;
    /// <summary>The socket it sits in, or null.</summary>
    public Socket Socket { get; internal set; }
    /// <summary>Rough size (half the bounds diagonal), so big objects are held further away.</summary>
    public float Radius { get; private set; } = 0.25f;

    private Rigidbody body;
    private Collider[] colliders = new Collider[0];
    private bool usedGravity = true;
    private RigidbodyInterpolation interpolation;
    private float thrownAt = float.NegativeInfinity, lastImpact = float.NegativeInfinity;
    private GameObject thrower;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        var bounds = new Bounds(transform.position, Vector3.zero);
        bool any = false;
        foreach (Collider c in colliders)
        {
            if (c.isTrigger) continue;
            if (!any) bounds = c.bounds;
            else bounds.Encapsulate(c.bounds);
            any = true;
        }
        if (any) Radius = bounds.extents.magnitude;
    }

    private void OnEnable() => All.Add(this);

    private void OnDisable()
    {
        All.Remove(this);
        if (HeldBy != null) HeldBy.ForceDrop();
    }

    // ---- IInteractable ----

    public string GetPrompt(Interactor who)
    {
        if (!isActiveAndEnabled || Held || (Socket != null && Socket.lockContents)) return "";
        var carrier = who != null ? who.GetComponent<Carrier>() : null;
        if (carrier == null) return "";
        return carrier.CanCarry(this) ? prompt : heavyPrompt;
    }

    public bool CanInteract(Interactor who)
    {
        var carrier = who != null ? who.GetComponent<Carrier>() : null;
        return carrier != null && carrier.Holding == null && carrier.CanCarry(this) && !(Socket != null && Socket.lockContents);
    }

    public float HoldSeconds => 0f;
    public void Interact(Interactor who)
    {
        var carrier = who != null ? who.GetComponent<Carrier>() : null;
        if (carrier != null) carrier.PickUp(this);
    }
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }

    // ---- Called by Carrier ----

    internal void BeginHold(Carrier carrier, Collider player)
    {
        HeldBy = carrier;
        usedGravity = Body.useGravity;
        interpolation = Body.interpolation;
        Body.isKinematic = false;
        Body.useGravity = false;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        // The player must not stand on (or be shoved by) what they carry.
        if (player != null) foreach (Collider c in colliders) Physics.IgnoreCollision(c, player, true);
        onPickedUp.Invoke();
    }

    internal void EndHold(Collider player, Vector3 velocity, bool thrown)
    {
        HeldBy = null;
        Body.useGravity = usedGravity;
        Body.interpolation = interpolation;
        if (player != null) foreach (Collider c in colliders) Physics.IgnoreCollision(c, player, false);
        Body.linearVelocity = velocity;
        if (thrown)
        {
            thrownAt = Time.time;
            thrower = player != null ? player.gameObject : null;
            onThrown.Invoke();
        }
        else
        {
            onDropped.Invoke();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < 2.5f || Time.time - lastImpact < 0.15f || Held) return;
        lastImpact = Time.time;
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        SoundCue cue = impactSound != null ? impactSound : SurfaceAudio.Impact(colliders.Length > 0 ? colliders[0] : null);
        AudioService.Play(cue, point);
        if (noiseRadius > 0f && speed > 4f) NoiseSystem.Emit(point, noiseRadius * Mathf.Clamp01(speed / 10f));
        if (throwDamage > 0f && speed > 6f && Time.time - thrownAt < 3f)
        {
            thrownAt = float.NegativeInfinity; // only the first hit of a throw hurts
            Damage.Apply(collision.collider, new DamageInfo(throwDamage, DamageType.Generic, thrower, point, collision.relativeVelocity.normalized * -1f, 3f));
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => All.Clear();
}
