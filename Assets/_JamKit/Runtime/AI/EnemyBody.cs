using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// An enemy's jointed body: hips, torso, head, two-part arms and legs, each with its own hitbox,
/// collider and (kinematic) rigidbody. Alive, it walks, aims, crouches and recoils procedurally;
/// every hit kicks the struck part like a spring, stagger interrupts the AI, heavy hits push it
/// back. On death it becomes a ragdoll pushed by the killing shot, can lose its head or limbs,
/// bleeds into a pool and stays as a corpse. All numbers come from HitFeelProfile.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Düşman Bedeni")]
public sealed class EnemyBody : MonoBehaviour
{
    [Header("Kemikler")]
    public Transform hips;
    public Transform spine, head;
    public Transform upperArmLeft, lowerArmLeft, upperArmRight, lowerArmRight;
    public Transform thighLeft, shinLeft, thighRight, shinRight;
    [Tooltip("Elde tutulan silah (ölünce düşer).")] public Transform gun;
    [Tooltip("Kalkan (isteğe bağlı): sendeleyince yana açılır.")] public Transform shield;

    [Header("Hareket")]
    [Min(0.2f), Tooltip("Adım uzunluğu (m): yürüme döngüsünün hızı.")] public float stepLength = 0.75f;
    [Range(0f, 60f), Tooltip("Bacakların ileri geri salınımı (derece).")] public float legSwing = 32f;
    [Range(0f, 1f), Tooltip("Çömelince kalçanın inme oranı.")] public float crouchDepth = 0.42f;

    public static readonly List<EnemyBody> Corpses = new List<EnemyBody>();

    /// <summary>A bone came off (head burst, limb severed): the character dressing hides its part.</summary>
    public event System.Action<Transform> PartLost;

    /// <summary>0..1, set by the AI: how far down behind cover.</summary>
    public float Crouch { get; set; }
    public float CrouchBlend => crouch;
    /// <summary>Raises the gun and turns torso and head toward AimPoint.</summary>
    public bool Aiming { get; set; }
    /// <summary>Set by the AI while changing magazines: gun tilts down, the left hand works the magazine.</summary>
    public bool Reloading { get; set; }
    public Vector3 AimPoint { get; set; }
    public bool Staggered => Time.time < staggerUntil;
    public bool Dead { get; private set; }

    private sealed class Bone
    {
        public Transform t;
        public Bone parent;
        public Quaternion rest;
        public Vector3 restPosition;
        public Vector3 offset, velocity; // spring rotation vector (degrees, local axes)
        public Rigidbody body;
        public bool severed;
    }

    private readonly List<Bone> bones = new List<Bone>();
    private readonly Dictionary<Transform, Bone> byTransform = new Dictionary<Transform, Bone>();
    private readonly List<GameObject> loose = new List<GameObject>();
    private Bone bHips, bSpine, bHead, bUpperL, bLowerL, bUpperR, bLowerR, bThighL, bShinL, bThighR, bShinR;
    private NavMeshAgent agent;
    private Health health;
    private float shieldOpen, reload;
    private int lastStep;
    private readonly RaycastHit[] groundHits = new RaycastHit[4];
    private float phase, crouch, aim, staggerUntil, staggerMeter, attackT = 1f, fireKick, deathTime;
    private Vector3 knockback;
    private EnemyBrain brain;
    private Quaternion shieldRest;
    private Vector3 shieldRestPosition;
    private static MaterialPropertyBlock blockStore;
    private static MaterialPropertyBlock block => blockStore ?? (blockStore = new MaterialPropertyBlock());

    private HitFeelProfile P => HitFeelProfile.Active;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        bHips = Add(hips, null);
        bSpine = Add(spine, bHips);
        bHead = Add(head, bSpine);
        bUpperL = Add(upperArmLeft, bSpine);
        bLowerL = Add(lowerArmLeft, bUpperL);
        bUpperR = Add(upperArmRight, bSpine);
        bLowerR = Add(lowerArmRight, bUpperR);
        bThighL = Add(thighLeft, bHips);
        bShinL = Add(shinLeft, bThighL);
        bThighR = Add(thighRight, bHips);
        bShinR = Add(shinRight, bThighR);
        foreach (Bone b in bones)
            if (b.body != null) b.body.isKinematic = true;
        brain = GetComponent<EnemyBrain>();
        if (shield != null)
        {
            shieldRest = shield.localRotation;
            shieldRestPosition = shield.localPosition;
        }
        foreach (Hitbox box in GetComponentsInChildren<Hitbox>(true))
        {
            box.Deflected += OnDeflected;
            box.Broken += OnArmorBroken;
        }
    }

    private Bone Add(Transform t, Bone parent)
    {
        if (t == null) return null;
        var b = new Bone { t = t, parent = parent, rest = t.localRotation, restPosition = t.localPosition, body = t.GetComponent<Rigidbody>() };
        bones.Add(b);
        byTransform[t] = b;
        return b;
    }

    private void OnEnable() { if (health != null) health.Damaged += OnDamaged; }
    private void OnDisable() { if (health != null) health.Damaged -= OnDamaged; }

    private void OnDestroy()
    {
        Corpses.Remove(this);
        foreach (GameObject g in loose) if (g != null) Destroy(g);
    }

    // ---- Alive: procedural pose ----

    private void Update()
    {
        if (Dead) return;
        float dt = Time.deltaTime;
        staggerMeter = Mathf.MoveTowards(staggerMeter, 0f, P.staggerRecovery * dt);
        if (knockback.sqrMagnitude > 0.0001f)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(knockback * dt);
            knockback = Vector3.Lerp(knockback, Vector3.zero, 1f - Mathf.Exp(-6f * dt));
        }
    }

    private void LateUpdate()
    {
        if (Dead) return;
        float dt = Time.deltaTime;
        Vector3 velocity = agent != null && agent.enabled ? agent.velocity : Vector3.zero;
        Vector3 local = transform.InverseTransformDirection(velocity);
        float speed = new Vector2(local.x, local.z).magnitude;
        float move = Mathf.Clamp01(speed / 2.5f);
        phase += speed / Mathf.Max(0.2f, stepLength) * Mathf.PI * dt;
        int step = Mathf.FloorToInt(phase / Mathf.PI);
        if (step != lastStep)
        {
            lastStep = step;
            if (move > 0.15f) Footstep(move);
        }
        crouch = Mathf.MoveTowards(crouch, Staggered ? 0.3f : Mathf.Clamp01(Crouch), dt * 4f);
        aim = Mathf.MoveTowards(aim, Aiming ? 1f : 0f, dt * 5f);
        reload = Mathf.MoveTowards(reload, Reloading ? 1f : 0f, dt * 6f);
        attackT = Mathf.Min(1f, attackT + dt / 0.35f);
        fireKick = Mathf.MoveTowards(fireKick, 0f, dt * 10f);
        float stagger = Staggered ? Mathf.Sin(Mathf.Clamp01((staggerUntil - Time.time) / Mathf.Max(0.05f, P.staggerSeconds)) * Mathf.PI) : 0f;
        float back = local.z < -0.2f ? -1f : 1f;

        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
        float swing = legSwing * move * back;
        float bend = 70f * crouch;

        // Legs: alternate swing, knees bend on the forward pass and when crouched.
        Pose(bThighL, -s * swing - bend, 0f, 0f);
        Pose(bThighR, s * swing - bend, 0f, 0f);
        Pose(bShinL, Mathf.Max(0f, c) * 40f * move + bend * 1.6f + stagger * 25f, 0f, 0f);
        Pose(bShinR, Mathf.Max(0f, -c) * 40f * move + bend * 1.6f + stagger * 25f, 0f, 0f);
        if (bHips != null)
        {
            float drop = crouch * crouchDepth + Mathf.Abs(s) * 0.035f * move + stagger * 0.08f;
            bHips.t.localPosition = bHips.restPosition + Vector3.down * drop;
            Pose(bHips, 0f, s * 6f * move, 0f);
        }

        // Torso and head lean toward the aim point; a hit reaction or stagger rocks them back.
        float pitch = 0f, yaw = 0f;
        if (aim > 0f && spine != null)
        {
            Vector3 to = transform.InverseTransformPoint(AimPoint) - transform.InverseTransformPoint(spine.position + Vector3.up * 0.4f);
            pitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -40f, 40f) * aim;
            yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -30f, 30f) * aim;
        }
        Pose(bSpine, pitch * 0.6f + 6f * move + 18f * crouch - 22f * stagger - fireKick * 4f, yaw * 0.6f, 0f);
        Pose(bHead, pitch * 0.4f - 18f * stagger, yaw * 0.4f, 0f);

        // Arms: hold the gun up when aiming, swing when walking, punch on a melee attack.
        float armSwing = 28f * move * back;
        float attack = attackT < 1f ? Mathf.Sin(attackT * Mathf.PI) : 0f;
        bool armed = gun != null;
        float raise = armed ? Mathf.Lerp(-35f, -80f, aim) : 0f;
        Pose(bUpperL, Mathf.Lerp(s * armSwing, raise, armed ? 0.6f + aim * 0.4f : 0f) - 40f * stagger, armed ? 25f * aim : 0f, -8f - 25f * stagger);
        Pose(bLowerL, armed ? -45f - 20f * aim : -15f * move, 0f, 0f);
        Pose(bUpperR, Mathf.Lerp(-s * armSwing, raise, armed ? 0.6f + aim * 0.4f : 0f) - 100f * attack - 40f * stagger, armed ? -15f * aim : -10f * attack, 8f + 25f * stagger);
        Pose(bLowerR, (armed ? -35f - 10f * aim : -15f * move) - 40f * attack + 60f * attack * attack, 0f, 0f);
        if (gun != null) gun.localRotation = Quaternion.Euler(pitch * 0.4f - fireKick * 6f + 35f * reload, 0f, -20f * reload);
        if (reload > 0.01f)
        {
            // The left hand pulls the magazine out and pushes a new one in.
            float work = Mathf.Sin(Time.time * 7f) * 0.5f + 0.5f;
            if (bUpperL != null) bUpperL.t.localRotation = Quaternion.Slerp(bUpperL.t.localRotation, bUpperL.rest * Quaternion.Euler(-35f - 15f * work, 25f, -10f), reload);
            if (bLowerL != null) bLowerL.t.localRotation = Quaternion.Slerp(bLowerL.t.localRotation, bLowerL.rest * Quaternion.Euler(-70f + 25f * work, 0f, 0f), reload);
        }
        if (shield != null)
        {
            // A stagger swings the shield aside: the moment to shoot.
            float open = Staggered ? Mathf.Clamp01((staggerUntil - Time.time) / Mathf.Max(0.05f, P.staggerSeconds) * 2f) : 0f;
            shieldOpen = Mathf.MoveTowards(shieldOpen, open, dt * 6f);
            shield.localRotation = shieldRest * Quaternion.Euler(10f * shieldOpen, -75f * shieldOpen, 0f);
            shield.localPosition = shieldRestPosition + new Vector3(-0.3f, -0.1f, -0.15f) * shieldOpen;
        }

        // Hit reaction springs on top of the pose.
        float k = P.flinchSpring * P.flinchSpring;
        float damping = 2f * P.flinchSpring * P.flinchDamping;
        foreach (Bone b in bones)
        {
            if (b.offset.sqrMagnitude < 0.0001f && b.velocity.sqrMagnitude < 0.0001f) continue;
            b.velocity += (-k * b.offset - damping * b.velocity) * dt;
            b.offset += b.velocity * dt;
            float angle = b.offset.magnitude;
            if (angle > 0.01f) b.t.localRotation *= Quaternion.AngleAxis(angle, b.offset / angle);
        }
    }

    /// <summary>One foot down: the ground's footstep sound in 3D, louder when running.</summary>
    private void Footstep(float move)
    {
        float volume = brain != null && brain.data != null ? brain.data.footstepVolume : 1f;
        if (volume <= 0f) return;
        Vector3 from = transform.position + Vector3.up * 0.5f;
        int count = Physics.RaycastNonAlloc(from, Vector3.down, groundHits, 1.5f, GameLayers.SightMask, QueryTriggerInteraction.Ignore);
        Collider ground = null;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
            if (groundHits[i].distance < nearest && !groundHits[i].transform.IsChildOf(transform)) { nearest = groundHits[i].distance; ground = groundHits[i].collider; }
        AudioService.PlayStep(SurfaceAudio.Footstep(ground), transform.position, volume * Mathf.Lerp(0.55f, 1f, move));
    }

    private static void Pose(Bone b, float x, float y, float z)
    {
        if (b != null) b.t.localRotation = b.rest * Quaternion.Euler(x, y, z);
    }

    /// <summary>A melee swing of the right arm.</summary>
    public void PlayAttack() => attackT = 0f;

    /// <summary>Staggers it for at least <paramref name="seconds"/> (an ability's recovery, a fall on landing): the AI waits.</summary>
    public void Stagger(float seconds) => staggerUntil = Mathf.Max(staggerUntil, Time.time + seconds);

    /// <summary>Small torso and gun kick when the enemy fires.</summary>
    public void OnFire() => fireKick = 1f;

    // ---- Hits ----

    private void OnDamaged(DamageInfo info)
    {
        Vector3 direction = info.Direction.sqrMagnitude > 0.01f ? info.Direction : -transform.forward;
        float gore = info.Type == DamageType.Explosion ? Mathf.Max(info.Gore, 0.8f) : info.Gore;
        float power = Mathf.Clamp01(info.Amount / 60f) + gore * 0.6f;
        if (info.Type != DamageType.Fall && info.Type != DamageType.Fire && !info.Armored)
            Gore.Bleed(info.Point, info.Type == DamageType.Explosion ? Vector3.up : direction, power);
        if (!info.Armored) React(info);
    }

    /// <summary>Armour or the shield took the hit: it still rocks the body and can stagger it, but does not bleed.</summary>
    private void OnDeflected(Hitbox box, DamageInfo info)
    {
        if (Dead) return;
        info.Amount = Mathf.Max(info.Amount, 6f);
        React(info);
    }

    /// <summary>Worn-through armour comes off with a clang and the part beneath is open.</summary>
    private void OnArmorBroken(Hitbox plate)
    {
        Vector3 at = plate.transform.position;
        ImpactEffects.Sparks(at, (at - transform.position + Vector3.up).normalized, 24);
        AudioService.Play(SurfaceAudio.Impact(plate.GetComponent<Collider>()), at);
        foreach (Collider c in plate.GetComponents<Collider>()) c.enabled = false;
        plate.enabled = false;
        Transform piece = plate.transform;
        piece.SetParent(null, true);
        loose.Add(piece.gameObject);
        SetLayer(piece, GameLayers.Ragdoll);
        var box = piece.gameObject.AddComponent<BoxCollider>();
        box.size = Vector3.one * 0.25f;
        var body = piece.gameObject.AddComponent<Rigidbody>();
        body.mass = 2f;
        body.linearVelocity = (at - transform.position).normalized * 2.5f + Vector3.up * 2f;
        body.angularVelocity = Random.insideUnitSphere * 8f;
        Destroy(piece.gameObject, 20f);
    }

    private Bone BoneOf(Transform t)
    {
        for (; t != null && t != transform; t = t.parent)
            if (byTransform.TryGetValue(t, out Bone b)) return b;
        return bSpine;
    }

    private void React(DamageInfo info)
    {
        if (Dead) return;
        Bone hit = info.HitPart != null ? BoneOf(info.HitPart.transform) : bSpine;
        BodyPart part = info.HitPart != null ? info.HitPart.part : BodyPart.Torso;
        Vector3 direction = info.Direction.sqrMagnitude > 0.01f ? info.Direction : -transform.forward;

        // Flinch: the struck part and the chain above it tip away from the hit.
        float kick = P.flinch * Mathf.Clamp(info.Amount * 1.1f + info.Force * 3f, 8f, 55f) * (part == BodyPart.Head ? 1.4f : 1f);
        Vector3 axis = Vector3.Cross(Vector3.up, direction);
        if (axis.sqrMagnitude < 0.01f) axis = transform.right;
        float share = 1f;
        for (Bone at = hit; at != null && share > 0.1f; at = at.parent, share *= 0.45f)
            at.velocity += at.t.InverseTransformDirection(axis.normalized) * kick * share * 9f;
        if (hit != bSpine && bSpine != null) bSpine.velocity += spine.InverseTransformDirection(axis.normalized) * kick * 3f;

        // Stagger builds up from weapon stagger power, more from legs and head.
        float partScale = part == BodyPart.Leg ? 1.4f : part == BodyPart.Head ? 1.3f : part == BodyPart.Arm ? 0.7f : 1f;
        float resist = brain != null && brain.data != null ? brain.data.staggerScale : 1f;
        staggerMeter += (info.Stagger * partScale + info.Amount / Mathf.Max(1f, health.maximum) * 0.5f) * resist;
        Vector3 flat = new Vector3(direction.x, 0f, direction.z).normalized;
        knockback += flat * info.Force * P.knockback * 0.3f * Mathf.Max(0.3f, resist);
        if (staggerMeter >= P.staggerThreshold && P.staggerThreshold > 0f)
        {
            staggerMeter = 0f;
            staggerUntil = Time.time + P.staggerSeconds;
            knockback += flat * (1.2f + info.Force * P.knockback);
        }
    }

    // ---- Death ----

    /// <summary>Turns the body into a ragdoll pushed by the killing hit; heavy hits take the head or limbs off.</summary>
    public void Die(DamageInfo info)
    {
        if (Dead) return;
        Dead = true;
        deathTime = Time.time;
        Vector3 inherited = agent != null && agent.enabled ? agent.velocity : Vector3.zero;
        SetLayer(transform, GameLayers.Ragdoll);
        foreach (Bone b in bones)
        {
            if (b.body == null) continue;
            b.body.isKinematic = false;
            b.body.interpolation = RigidbodyInterpolation.Interpolate;
            b.body.linearVelocity = inherited;
        }
        DropGun(info.Direction, inherited);
        // Armour plates and a shield ride on their bone; keep them from fighting the neighbouring limbs.
        foreach (Hitbox box in GetComponentsInChildren<Hitbox>())
        {
            if (!box.Armored || byTransform.ContainsKey(box.transform)) continue;
            Collider plate = box.GetComponent<Collider>();
            foreach (Bone b in bones)
                if (plate != null && b.t.TryGetComponent(out Collider limb)) Physics.IgnoreCollision(plate, limb);
        }

        Bone hit = info.HitPart != null ? BoneOf(info.HitPart.transform) : bSpine;
        BodyPart part = info.HitPart != null ? info.HitPart.part : BodyPart.Torso;
        Vector3 direction = info.Direction.sqrMagnitude > 0.01f ? info.Direction : -transform.forward;
        float gore = info.Type == DamageType.Explosion ? Mathf.Max(info.Gore, 0.8f) : info.Gore;

        if (part == BodyPart.Head && info.WeakPoint && gore >= P.headGibGore && bHead != null) GibHead(direction, gore);
        else if ((part == BodyPart.Arm || part == BodyPart.Leg) && gore >= P.limbSeverGore) Sever(hit, direction);
        if (info.Type == DamageType.Explosion && gore >= P.limbSeverGore)
        {
            var limbs = new List<Bone> { bUpperL, bLowerR, bThighL, bShinR, bLowerL, bThighR };
            for (int i = 0, cut = 0; i < limbs.Count && cut < P.explosionLimbs; i++)
                if (limbs[i] != null && !limbs[i].severed && Random.value < 0.6f) { Sever(limbs[i], (direction + Random.insideUnitSphere).normalized); cut++; }
        }

        float push = P.ragdollMinPush + info.Force * P.ragdollForce;
        Rigidbody target = hit != null && hit.body != null && !hit.severed ? hit.body : bSpine?.body;
        if (target != null) target.AddForceAtPosition(direction * push * 4f, info.Point, ForceMode.Impulse);
        if (bHips?.body != null) bHips.body.AddForce(direction * push * 0.35f, ForceMode.VelocityChange);

        Corpses.Add(this);
        while (Corpses.Count > Mathf.Max(1, P.maxCorpses)) Corpses[0].Dissolve();
        StartCoroutine(Settle());
    }

    private void GibHead(Vector3 direction, float gore)
    {
        Vector3 at = head.position + Vector3.up * 0.12f;
        Gore.Burst(at, direction, 0.8f + gore * 0.4f);
        AudioService.Play(P.gibSound, at);
        Destroy(head.GetComponent<Joint>());
        head.gameObject.SetActive(false);
        PartLost?.Invoke(head);
        bHead.severed = true;
        Stump(spine, head.position, Vector3.up);
        Gore.Spurt(spine, spine.InverseTransformDirection(spine.up + direction * 0.3f), 3.5f);
    }

    private void Sever(Bone b, Vector3 direction)
    {
        if (b == null || b.severed || b.parent == null) return;
        b.severed = true;
        foreach (Bone child in bones) if (child.parent == b) child.severed = true;
        Destroy(b.t.GetComponent<Joint>());
        PartLost?.Invoke(b.t);
        Vector3 joint = b.t.position;
        b.t.SetParent(null, true);
        loose.Add(b.t.gameObject);
        if (b.body != null)
        {
            b.body.isKinematic = false;
            b.body.AddForce((direction * 5f + Vector3.up * 2f) * b.body.mass, ForceMode.Impulse);
            b.body.AddTorque(Random.insideUnitSphere * 2f * b.body.mass, ForceMode.Impulse);
        }
        Stump(b.parent.t, joint, b.parent.t.position - joint);
        Stump(b.t, joint, joint - b.t.TransformPoint(Vector3.down * 0.2f));
        Gore.Bleed(joint, direction, 1.2f);
        AudioService.Play(P.gibSound, joint);
        Gore.Chunks(joint, direction * 3f, Mathf.Max(2, P.gibChunks / 3));
        Gore.Spurt(b.parent.t, b.parent.t.InverseTransformDirection((joint - b.parent.t.position).normalized), 3f);
    }

    /// <summary>A raw red cap where a part came off.</summary>
    private static void Stump(Transform parent, Vector3 at, Vector3 outward)
    {
        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cap.name = "Kesik";
        Destroy(cap.GetComponent<Collider>());
        cap.layer = GameLayers.Ragdoll;
        cap.transform.SetParent(parent, false);
        cap.transform.position = at;
        cap.transform.rotation = Quaternion.LookRotation(outward.sqrMagnitude > 0.001f ? outward : Vector3.up);
        cap.transform.localScale = new Vector3(0.12f, 0.12f, 0.05f);
        var r = cap.GetComponent<Renderer>();
        r.sharedMaterial = StumpMaterial;
    }

    private static Material stumpMaterial;
    private static Material StumpMaterial
    {
        get
        {
            if (stumpMaterial != null) return stumpMaterial;
            stumpMaterial = new Material(VfxConfig.Find("Jam/Matte"));
            stumpMaterial.SetColor("_BaseColor", Color.Lerp(HitFeelProfile.Active.bloodColor, new Color(0.7f, 0.25f, 0.25f), 0.3f));
            return stumpMaterial;
        }
    }

    private void DropGun(Vector3 direction, Vector3 inherited)
    {
        if (gun == null) return;
        gun.SetParent(null, true);
        loose.Add(gun.gameObject);
        if (!gun.TryGetComponent(out Collider col))
        {
            var box = gun.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.08f, 0.12f, 0.6f);
            box.center = new Vector3(0f, 0f, 0.15f);
        }
        var body = gun.gameObject.AddComponent<Rigidbody>();
        body.mass = 3f;
        body.linearVelocity = inherited + direction * 1.5f + Vector3.up;
        body.angularVelocity = Random.insideUnitSphere * 4f;
        SetLayer(gun, GameLayers.Ragdoll);
        gun = null;
    }

    private IEnumerator Settle()
    {
        yield return new WaitForSeconds(0.9f);
        // Blood pools under the torso and spreads.
        DecalProjector pool = bSpine != null ? Gore.Pool(spine.position) : null;
        Material poolMaterial = pool != null ? pool.material : null;
        float size = P.poolSize * Random.Range(0.75f, 1.15f);
        for (float t = 0f; t < 1f && pool != null; t += Time.deltaTime / 7f)
        {
            if (!pool.gameObject.activeInHierarchy || pool.material != poolMaterial) break; // recycled elsewhere
            float d = Mathf.Lerp(0.15f, size, Ease.OutCubic(t));
            pool.size = new Vector3(d, d, pool.size.z);
            if (t > 0.15f && t < 0.2f) Freeze(false);
            yield return null;
        }
        // Resting corpses stop simulating.
        yield return new WaitForSeconds(3f);
        Freeze(true);
        if (P.corpseLife > 0f)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, P.corpseLife - (Time.time - deathTime)));
            Dissolve();
        }
    }

    private void Freeze(bool all)
    {
        foreach (Bone b in bones)
        {
            if (b.body == null || b.body.isKinematic) continue;
            if (all || b.body.IsSleeping()) b.body.isKinematic = true;
        }
    }

    /// <summary>Fades the corpse (and anything that came off it) away, then removes it.</summary>
    public void Dissolve()
    {
        Corpses.Remove(this);
        if (!isActiveAndEnabled) { Destroy(gameObject); return; }
        StartCoroutine(Fade());
        IEnumerator Fade()
        {
            var renderers = new List<Renderer>(GetComponentsInChildren<Renderer>());
            foreach (GameObject g in loose) if (g != null) renderers.AddRange(g.GetComponentsInChildren<Renderer>());
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                foreach (Renderer r in renderers)
                {
                    if (r == null || r is LineRenderer) continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat("_Dissolve", t);
                    r.SetPropertyBlock(block);
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    private static void SetLayer(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        foreach (Transform child in t) SetLayer(child, layer);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Corpses.Clear();
        stumpMaterial = null;
    }
}
