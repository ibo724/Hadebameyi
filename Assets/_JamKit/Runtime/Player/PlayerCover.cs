using UnityEngine;

public enum CoverKind
{
    [InspectorName("Yok")] None,
    [InspectorName("Alçak siper")] Low,
    [InspectorName("Yüksek siper")] High
}

/// <summary>
/// The player's cover: lean with Q / E (the camera rolls and slides sideways, never into a wall),
/// and contextual peeking. Crouched behind low cover, aiming rises over its top; at the edge of
/// high cover, aiming leans out to the open side. Cover is read from LD roles (Alçak / Yüksek siper,
/// so every AssetPack and library cover piece works) or, without a role, from the obstacle's height.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Oyuncu/Siper ve Eğilme")]
public sealed class PlayerCover : MonoBehaviour
{
    [Header("Eğilme (Q / E)")]
    [DisplayLabel("Eğilme açısı")] [Range(0f, 25f), Tooltip("Eğilince kameranın yana yatma açısı (derece).")] public float leanAngle = 12f;
    [DisplayLabel("Eğilme kayması")] [Range(0f, 0.9f), Tooltip("Eğilince başın yana kayması (m).")] public float leanDistance = 0.55f;
    [DisplayLabel("Eğilme hızı")] [Min(1f), Tooltip("Eğilme ve doğrulma hızı.")] public float leanSpeed = 8f;
    [DisplayLabel("Eğilirken hız")] [Range(0.2f, 1f), Tooltip("Eğilirken yürüme hızı çarpanı.")] public float leanMoveMultiplier = 0.55f;

    [Header("Siper")]
    [DisplayLabel("Siper mesafesi")] [Min(0.3f), Tooltip("Önündeki engel bu mesafedeyse siper sayılır (m).")] public float coverReach = 1.1f;
    [DisplayLabel("Alçak siper yüksekliği")] [Tooltip("Alçak siper: üst kenarı bu aralıkta (m).")] public Vector2 lowCoverHeight = new Vector2(0.7f, 1.45f);
    [DisplayLabel("Yüksek siper yüksekliği")] [Min(1f), Tooltip("Bu yükseklikten (m) itibaren yüksek siper.")] public float highCoverHeight = 1.7f;
    [DisplayLabel("Üstten bakma payı")] [Min(0f), Tooltip("Üstten bakarken gözün siper kenarından yüksekliği (m).")] public float peekClearance = 0.22f;
    [DisplayLabel("Nişanla kendiliğinden bak")] [Tooltip("Siperdeyken nişan alınca kendiliğinden üstten / yandan bak.")] public bool autoPeek = true;

    public static PlayerCover Current { get; private set; }
    /// <summary>Cover in front of the player right now.</summary>
    public CoverKind Cover { get; private set; }
    /// <summary>Height of that cover's top above the player's feet (m).</summary>
    public float CoverTop { get; private set; }
    /// <summary>Current lean, -1 (left) .. 1 (right).</summary>
    public float LeanAmount { get; private set; }
    /// <summary>Rising over low cover or leaning out of high cover to shoot.</summary>
    public bool Peeking { get; private set; }
    /// <summary>Behind cover and not peeking: hidden from the front.</summary>
    public bool Hidden => Cover != CoverKind.None && !Peeking && Mathf.Abs(LeanAmount) < 0.2f && (Cover == CoverKind.High || motor.IsCrouching);

    private PlayerMotor motor;
    private float rise, nextSense;
    private readonly RaycastHit[] hits = new RaycastHit[8];
    private int coverSide; // which way to lean out of high cover: -1, 0, 1

    private void Awake() => motor = GetComponent<PlayerMotor>();
    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
        if (motor != null)
        {
            motor.ViewOffset = Vector3.zero;
            motor.ViewRoll = 0f;
            motor.ClearSpeedMultiplier(this);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (Time.time >= nextSense)
        {
            nextSense = Time.time + 0.08f;
            Sense();
        }

        bool control = GameInput.GameplayEnabled && !motor.ExternalControl;
        bool aiming = control && GameInput.AimHeld;
        float manual = control && !motor.IsSprinting ? GameInput.Lean : 0f;
        float wantLean = manual;
        float wantRise = 0f;
        Peeking = false;
        if (autoPeek && aiming && Mathf.Approximately(manual, 0f))
        {
            if (Cover == CoverKind.Low && motor.IsCrouching)
            {
                // Rise until the eye clears the cover top.
                wantRise = Mathf.Max(0f, CoverTop + peekClearance - LocalEyeHeight());
                Peeking = wantRise > 0.01f;
            }
            else if (Cover == CoverKind.High && coverSide != 0)
            {
                wantLean = coverSide;
                Peeking = true;
            }
        }
        if (manual != 0f) Peeking = Cover != CoverKind.None;

        LeanAmount = Mathf.MoveTowards(LeanAmount, wantLean, leanSpeed * dt);
        rise = Mathf.MoveTowards(rise, wantRise, leanSpeed * 0.35f * dt);

        // Never push the head into a wall: shorten the sideways offset to what is free.
        float side = LeanAmount * leanDistance;
        if (Mathf.Abs(side) > 0.01f)
        {
            Vector3 eye = motor.BaseEyePosition + Vector3.up * rise;
            Vector3 dir = transform.right * Mathf.Sign(side);
            if (Physics.SphereCast(eye, 0.18f, dir, out RaycastHit hit, Mathf.Abs(side), ~GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(transform))
            {
                side = Mathf.Sign(side) * Mathf.Max(0f, hit.distance - 0.05f);
                LeanAmount = side / Mathf.Max(0.01f, leanDistance);
            }
        }
        motor.ViewOffset = new Vector3(side, rise, 0f);
        motor.ViewRoll = -LeanAmount * leanAngle;
        if (Mathf.Abs(LeanAmount) > 0.05f || rise > 0.05f) motor.SetSpeedMultiplier(this, leanMoveMultiplier);
        else motor.ClearSpeedMultiplier(this);
    }

    private float LocalEyeHeight() => motor.BaseEyePosition.y - transform.position.y;

    /// <summary>Looks for cover in front (within the view direction) and which side of it is open.</summary>
    private void Sense()
    {
        Vector3 feet = transform.position;
        Vector3 forward = transform.forward;
        Vector3 waist = feet + Vector3.up * 0.55f;
        Cover = CoverKind.None;
        coverSide = 0;
        if (!Probe(waist, forward, coverReach, out RaycastHit hit)) return;
        CoverKind kind = Classify(hit, feet.y, out float top);
        Cover = kind;
        CoverTop = top;
        if (kind != CoverKind.High) return;
        // At an edge one of the two side rays (at eye height, one lean apart) passes the cover.
        Vector3 eye = motor.BaseEyePosition;
        bool leftOpen = !Probe(eye - transform.right * leanDistance, forward, coverReach + 0.4f, out _);
        bool rightOpen = !Probe(eye + transform.right * leanDistance, forward, coverReach + 0.4f, out _);
        coverSide = rightOpen ? 1 : leftOpen ? -1 : 0;
    }

    private bool Probe(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
    {
        best = default;
        int count = Physics.RaycastNonAlloc(origin, dir, hits, distance, GameLayers.SightMask, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform) || hits[i].distance >= nearest) continue;
            nearest = hits[i].distance;
            best = hits[i];
        }
        return nearest < float.MaxValue;
    }

    /// <summary>Cover kind of a hit obstacle and its top height above the given floor height.</summary>
    public CoverKind Classify(RaycastHit hit, float floorY, out float top)
    {
        top = TopHeight(hit, floorY);
        var role = hit.collider.GetComponentInParent<LDRole>();
        if (role != null)
        {
            if (role.role == LDRoleType.AlcakSiper) return CoverKind.Low;
            if (role.role == LDRoleType.YuksekSiper || role.role == LDRoleType.Duvar || role.role == LDRoleType.Blok) return CoverKind.High;
        }
        return Classify(top, lowCoverHeight, highCoverHeight);
    }

    /// <summary>Cover kind from the obstacle's top height alone.</summary>
    public static CoverKind Classify(float top, Vector2 low, float high)
    {
        if (top >= high) return CoverKind.High;
        if (top >= low.x && top <= low.y) return CoverKind.Low;
        return CoverKind.None;
    }

    private float TopHeight(RaycastHit hit, float floorY)
    {
        // Drop a ray from above, a little past the face that was hit.
        Vector3 from = hit.point - hit.normal * 0.12f;
        from.y = floorY + 3.2f;
        if (Physics.Raycast(from, Vector3.down, out RaycastHit top, 3.2f, GameLayers.SightMask, QueryTriggerInteraction.Ignore)
            && top.collider == hit.collider)
            return top.point.y - floorY;
        return hit.collider.bounds.max.y - floorY;
    }
}
