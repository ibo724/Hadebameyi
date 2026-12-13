using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public enum EnemyState
{
    [InspectorName("Devriye")] Patrol,
    [InspectorName("Sese gidiyor")] Investigate,
    [InspectorName("Uyarı")] Alert,
    [InspectorName("Çatışma")] Combat,
    [InspectorName("Arama")] Search,
    [InspectorName("Ölü")] Dead
}

/// <summary>
/// One enemy: patrol → hear or see → react → fight → search → patrol. Sees with a view cone and
/// line of sight to the player's body parts, hears NoiseSystem sounds, tells nearby allies.
/// In a fight it belongs to the squad (EnemySquad hands out suppress / flank / grenadier roles) and
/// picks its own tactic by utility score (EnemyTactics): take cover, peek and shoot, suppress,
/// blind-fire, flank, advance cover to cover, relocate when seen or flanked, fall back when hurt,
/// reload in cover, run from grenades, throw them. Bullets passing close make it duck. Snipers
/// telegraph with a laser. Everything it plans it shouts. Stationary enemies act as turrets.
/// It notices when the player aims at it, aims like a person (a moment late, so a moving player is
/// harder to hit; sharp shooters predict a steady run), strafes in the open, bashes a player who
/// gets too close, throws grenades where the player is going (in volleys if its data says so) and
/// hunts where the player was heading. EnemyAbility components on the same object add special moves
/// (dash, cloak, leap...): they bid against the tactics whenever it thinks.
/// </summary>
[RequireComponent(typeof(Health))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Düşman")]
public sealed class EnemyBrain : MonoBehaviour
{
    public EnemyData data;
    public PatrolRoute patrol;
    [Tooltip("Görüş ve atış noktası (kafa).")] public Transform eye;
    [Tooltip("Namlu (boşsa göz).")] public Transform muzzle;
    [Tooltip("Dönen görsel kök (taret kafası ya da gövde).")] public Transform visual;
    [Tooltip("Haykırış yazısı (başın üstünde).")] public TextMesh barkLabel;
    [Tooltip("Ölünce bırakılacak eşya (isteğe bağlı).")] public GameObject dropOnDeath;
    [Tooltip("Vitrin galerisi: saldırmadan durur, vurulunca tepki verir.")] public bool dormant;
    public UnityEvent onDeath = new UnityEvent();

    public static readonly List<EnemyBrain> All = new List<EnemyBrain>();
    private static readonly HashSet<LDCoverPoint> TakenCover = new HashSet<LDCoverPoint>();
    private static readonly List<LDCoverPoint> coverCache = new List<LDCoverPoint>();
    private static float coverCacheTime = float.NegativeInfinity;
    private static readonly List<CoverOption> options = new List<CoverOption>();
    private static readonly List<LDCoverPoint> optionPoints = new List<LDCoverPoint>();
    private static readonly List<Vector3> mates = new List<Vector3>();
    private static GameObject grenadeTemplate;

    public EnemyState State { get; private set; } = EnemyState.Patrol;
    public Health Health { get; private set; }
    public Tactic Tactic { get; private set; } = Tactic.Engage;
    public SquadRole Role => EnemySquad.RoleOf(this);
    public bool IsFlanker => Role == SquadRole.Flank;
    /// <summary>0..1: how pinned down it feels from bullets passing close.</summary>
    public float Suppression { get; private set; }
    public int Magazine => magazine;
    public bool SeesPlayer => canSee;
    public bool InCover => cover != null && Flat(transform.position - cover.transform.position).sqrMagnitude < 0.6f;

    private enum FireMode { Aimed, Suppressive, Blind }

    private NavMeshAgent agent;
    private EnemyBody body;
    private EnemyData D => data;
    private Vector3 lastSeen, investigatePoint, aimPoint;
    private float lastSeenTime = float.NegativeInfinity, reactUntil, nextAttack, searchUntil, nextPerception, nextRepath;
    private float barkUntil, coverSince, waitUntil, nextBark;
    private float nextThink, reloadUntil, nextGrenade, peekUntil, nextPeek, noCoverUntil;
    private bool canSee, wantFlank, retreated, throwing, stunned;
    private int patrolIndex, patrolDirection = 1, magazine, grenadesLeft, shotsSinceMove, searchSlot;
    private LDCoverPoint cover;
    private Projectile threat;
    private LineRenderer tracer, laser;
    private GameObject flash, heldGun;
    private float tracerUntil, flashUntil, nextWhiz;
    private Coroutine burstRoutine;
    private EnemyAbility[] abilities = new EnemyAbility[0];
    private EnemyAbility ability;
    private float aimedSeconds, lastPerception, bashAt, nextBash, strafeUntil;
    private int strafeSide = 1;
    private readonly Dictionary<object, Boost> boosts = new Dictionary<object, Boost>();
    private Boost boost = Boost.None;
    private readonly RaycastHit[] hits = new RaycastHit[12];
    private readonly Vector3[] parts = new Vector3[4];
    private static MaterialPropertyBlock blockStore;
    // Created on first use: Unity forbids creating it during type initialisation of a MonoBehaviour.
    private static MaterialPropertyBlock block => blockStore ?? (blockStore = new MaterialPropertyBlock());

    private void Awake()
    {
        Health = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();
        body = GetComponent<EnemyBody>();
        abilities = GetComponents<EnemyAbility>();
        foreach (EnemyAbility a in abilities) a.Bind(this);
        if (data == null) data = ScriptableObject.CreateInstance<EnemyData>();
        Health.maximum = D.maxHealth * DifficultyProfile.Current.enemyHealth;
        Health.Restore();
        magazine = D.magazine;
        grenadesLeft = D.grenades;
        if (eye == null) eye = transform;
        if (muzzle == null) muzzle = eye;
        if (agent != null)
        {
            agent.speed = D.walkSpeed;
            agent.angularSpeed = Mathf.Max(540f, D.turnSpeed * 1.25f);
            agent.acceleration = D.acceleration;
            agent.stoppingDistance = 0.3f;
            if (D.stationary) agent.enabled = false;
        }
        tracer = Line("Iz", 0.025f, new Color(1f, 0.45f, 0.3f));
        if (D.aimTime > 0f) laser = Line("Lazer", 0.03f, D.laserColor * 4f); // HDR: glows under bloom
        HoldWeapon();
        if (D.attack == EnemyAttack.Hitscan) flash = MuzzleFlash();
    }

    /// <summary>
    /// Carries a player weapon's model (WeaponData.model) in place of the kit's stand-in gun. Both share
    /// the grip at the origin and the barrel along +Z, so the model drops into the same hand.
    /// </summary>
    private void HoldWeapon()
    {
        Carried = PickWeapon();
        if (Carried == null || Carried.model == null || muzzle == null || muzzle == eye || muzzle.parent == null) return;
        Transform hand = muzzle.parent;
        Transform standIn = hand.Find("Model");
        if (standIn != null) standIn.gameObject.SetActive(false);
        GameObject gun = Instantiate(Carried.model, hand, false);
        gun.name = "Silah_" + Carried.name;
        foreach (Collider c in gun.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (MonoBehaviour b in gun.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
        foreach (Transform t in gun.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = hand.gameObject.layer;
        muzzle.localPosition = Carried.muzzlePoint;
        heldGun = gun;
    }

    /// <summary>The weapon falls where the hand was: a full magazine, no spare rounds.</summary>
    private void DropWeapon()
    {
        if (Carried == null || !D.dropsWeapon || Carried.melee) return;
        Vector3 at = muzzle != null && muzzle != eye && muzzle.parent != null ? muzzle.parent.position : transform.position + Vector3.up;
        if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out RaycastHit ground, 4f, GameLayers.SightMask, QueryTriggerInteraction.Ignore))
            at = ground.point;
        if (heldGun != null) heldGun.SetActive(false);
        else if (muzzle != null && muzzle.parent != null && muzzle.parent.Find("Model") is Transform standIn) standIn.gameObject.SetActive(false);
        Pickup.SpawnWeapon(Carried, at, Carried.magazine, 0);
    }

    /// <summary>The weapon this one carries (and drops): its data's weapon or one of the choices, at random.</summary>
    public WeaponData Carried { get; private set; }

    private WeaponData PickWeapon()
    {
        int choices = D.weaponChoices != null ? D.weaponChoices.Length : 0;
        int pick = Random.Range(D.weapon != null ? -1 : 0, choices);
        return pick < 0 || choices == 0 ? D.weapon : D.weaponChoices[pick] != null ? D.weaponChoices[pick] : D.weapon;
    }

    private LineRenderer Line(string name, float width, Color color)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.positionCount = 2;
        line.widthMultiplier = width;
        line.material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        line.material.SetColor("_BaseColor", color);
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.enabled = false;
        return line;
    }

    /// <summary>A short glow and light at the muzzle: the player sees who is shooting.</summary>
    private GameObject MuzzleFlash()
    {
        var root = new GameObject("Namlu_Alevi");
        root.transform.SetParent(muzzle, false);
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(glow.GetComponent<Collider>());
        glow.transform.SetParent(root.transform, false);
        glow.transform.localScale = new Vector3(0.14f, 0.14f, 0.3f);
        glow.transform.localPosition = new Vector3(0f, 0f, 0.1f);
        var material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor", new Color(1f, 0.7f, 0.35f) * 5f);
        var r = glow.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var light = root.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 5f;
        light.intensity = 3f;
        light.color = new Color(1f, 0.75f, 0.45f);
        light.shadows = LightShadows.None;
        root.SetActive(false);
        return root;
    }

    private void OnEnable()
    {
        All.Add(this);
        NoiseSystem.Heard += OnNoise;
        Health.Damaged += OnDamaged;
        Health.Died += OnDied;
    }

    private void OnDisable()
    {
        All.Remove(this);
        NoiseSystem.Heard -= OnNoise;
        Health.Damaged -= OnDamaged;
        Health.Died -= OnDied;
        ReleaseCover();
        AttackTokens.Release(this);
        EnemySquad.Forget(this);
    }

    private void Update()
    {
        if (State == EnemyState.Dead) return;
        if (D.passive || dormant)
        {
            UpdateBody();
            return;
        }
        EnemySquad.Tick();
        Suppression = Mathf.MoveTowards(Suppression, 0f, Time.deltaTime * 0.45f);
        if (Time.time >= nextPerception)
        {
            nextPerception = Time.time + 0.1f;
            Perceive();
        }
        // An unstoppable ability (a heavy's charge) shrugs off the stagger; anything else is cut short.
        if (body != null && body.Staggered && (ability == null || !ability.Unstoppable))
        {
            if (ability != null) EndAbility(ability, true);
            bashAt = 0f;
            Stop(); // a staggered body cannot move or shoot
            stunned = true;
        }
        else
        {
            if (stunned)
            {
                stunned = false;
                Resume();
            }
            switch (State)
            {
                case EnemyState.Patrol: Patrol(); break;
                case EnemyState.Investigate: Investigate(); break;
                case EnemyState.Alert: AlertTick(); break;
                case EnemyState.Combat: Combat(); break;
                case EnemyState.Search: Search(); break;
            }
            if (bashAt > 0f && Time.time >= bashAt) ResolveBash();
        }
        if (State == EnemyState.Dead) return; // died this frame (blew itself up): the corpse keeps its label off
        UpdateBody();
        if (barkLabel != null)
        {
            barkLabel.gameObject.SetActive(Time.time < barkUntil);
            Camera cam = Camera.main;
            if (cam != null) barkLabel.transform.rotation = Quaternion.LookRotation(barkLabel.transform.position - cam.transform.position);
        }
        if (tracer.enabled && Time.time > tracerUntil) tracer.enabled = false;
        if (flash != null && flash.activeSelf && Time.time > flashUntil) flash.SetActive(false);
    }

    // ---- Perception ----

    private PlayerMotor Target => PlayerMotor.Current;

    private void Perceive()
    {
        PlayerMotor target = Target;
        Health targetHealth = target != null ? target.GetComponent<Health>() : null;
        bool saw = canSee;
        canSee = target != null && targetHealth != null && targetHealth.Alive && CanSee(target);
        float step = Mathf.Min(0.25f, Time.time - lastPerception);
        lastPerception = Time.time;
        float threshold = TacticsProfile.Active.aimedThreshold;
        bool wasAimed = aimedSeconds >= threshold;
        aimedSeconds = canSee && IsAimedAt(target.ViewCamera != null ? target.ViewCamera.transform : null, transform.position + Vector3.up * 1.2f)
            ? aimedSeconds + step : 0f;
        if (State == EnemyState.Combat)
        {
            // React at once when the picture changes: the player appears or vanishes, starts aiming at
            // it, or a grenade lands close.
            if (canSee != saw || (!wasAimed && aimedSeconds >= threshold) || (Tactic != Tactic.EvadeGrenade && FindGrenadeThreat(out _)))
                nextThink = Mathf.Min(nextThink, Time.time + 0.05f);
        }
        if (canSee)
        {
            lastSeen = target.transform.position;
            lastSeenTime = Time.time;
            EnemySquad.Report(lastSeen);
            if (State == EnemyState.Patrol || State == EnemyState.Investigate || State == EnemyState.Search)
            {
                BecomeAlert(true);
                ShareAlert();
            }
        }
        else if (D.noticesFlashlight && target != null && (State == EnemyState.Patrol || State == EnemyState.Search) && LitByFlashlight(target))
        {
            // A torch in the face: go and look where it came from.
            Bark(D.barkLight, 0f);
            investigatePoint = target.transform.position;
            State = EnemyState.Investigate;
            searchUntil = Time.time + D.searchSeconds;
            SetSpeed(D.walkSpeed * 1.3f);
            MoveTo(investigatePoint);
            Face(investigatePoint, 720f);
        }
        else if (State == EnemyState.Combat && EnemySquad.LastSeenTime > lastSeenTime)
        {
            // Shared knowledge: a squadmate saw the player more recently.
            lastSeen = EnemySquad.LastKnown;
            lastSeenTime = EnemySquad.LastSeenTime;
        }
    }

    /// <summary>The player's crosshair is on (or just beside) this point: the view ray passes within about half a metre, a little more far away.</summary>
    public static bool IsAimedAt(Transform view, Vector3 point) => view != null && IsAimedAt(view.position, view.forward, point);

    public static bool IsAimedAt(Vector3 eye, Vector3 forward, Vector3 point)
    {
        Vector3 to = point - eye;
        float along = Vector3.Dot(forward, to);
        if (along <= 0.5f) return false;
        return (to - forward * along).magnitude < 0.55f + along * 0.015f;
    }

    public bool CanSee(PlayerMotor target)
    {
        Vector3 from = eye.position;
        Vector3 to = target.EyePosition - Vector3.up * 0.3f;
        Vector3 delta = to - from;
        bool engaged = State == EnemyState.Combat || State == EnemyState.Alert;
        if (delta.magnitude > SightRange(engaged)) return false;
        if (!engaged && Vector3.Angle(Flat(transform.forward), Flat(delta)) > D.fieldOfView * 0.5f) return false;
        return VisiblePart(from, target, out aimPoint);
    }

    /// <summary>
    /// How far it sees the player now: in a dark zone only close by, unless the flashlight gives the
    /// player away; a fight it is already in keeps its eyes a little sharper.
    /// </summary>
    private float SightRange(bool engaged)
    {
        float range = D.sightRange;
        if (D.darkSightRange > 0f && !D.stationary && LightingZone.PlayerInDark)
        {
            bool lit = Flashlight.Current != null && Flashlight.Current.On;
            range = lit ? Mathf.Max(range, 30f) : Mathf.Min(range, D.darkSightRange * (engaged ? 1.6f : 1f));
        }
        return range;
    }

    /// <summary>The player's flashlight shines on this enemy's face (from up to its range, in clear view).</summary>
    private bool LitByFlashlight(PlayerMotor target)
    {
        Flashlight light = Flashlight.Current;
        if (light == null || !light.On || target.ViewCamera == null) return false;
        Transform cam = target.ViewCamera.transform;
        Vector3 toMe = eye.position - cam.position;
        if (toMe.magnitude > light.range || Vector3.Angle(cam.forward, toMe) > light.angle * 0.5f) return false;
        return Clear(eye.position, target.EyePosition, target.transform);
    }

    /// <summary>
    /// The first body part of the player in clear view from <paramref name="from"/>: chest, head, hips,
    /// knees. Behind low cover only the head may show; behind a corner only a shoulder. Shots go there,
    /// so cover really stops them.
    /// </summary>
    private bool VisiblePart(Vector3 from, PlayerMotor target, out Vector3 point)
    {
        Vector3 feet = target.transform.position, top = target.EyePosition;
        parts[0] = Vector3.Lerp(feet, top, 0.75f);
        parts[1] = top - Vector3.up * 0.06f;
        parts[2] = Vector3.Lerp(feet, top, 0.5f);
        parts[3] = Vector3.Lerp(feet, top, 0.22f);
        foreach (Vector3 p in parts)
        {
            if (!Clear(from, p, target.transform)) continue;
            point = p;
            return true;
        }
        point = parts[0];
        return false;
    }

    private bool Clear(Vector3 from, Vector3 to, Transform target)
    {
        Vector3 d = to - from;
        int count = Physics.RaycastNonAlloc(from, d.normalized, hits, d.magnitude, GameLayers.SightMask | GameLayers.Bit(GameLayers.Player),
            QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        Transform first = null;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform) || hits[i].distance >= nearest) continue;
            nearest = hits[i].distance;
            first = hits[i].transform;
        }
        return first == null || first.IsChildOf(target);
    }

    private void OnNoise(Vector3 position, float radius, GameObject source)
    {
        if (State == EnemyState.Dead || State == EnemyState.Combat || State == EnemyState.Alert || D.hearing <= 0f || dormant || D.passive) return;
        if (source != null && source.transform.IsChildOf(transform)) return;
        float distance = Vector3.Distance(position, transform.position);
        if (distance > radius * D.hearing) return;
        // Walls muffle: through one, a sound carries half as far.
        if (distance > radius * D.hearing * 0.5f
            && Physics.Linecast(position + Vector3.up * 1.2f, eye.position, GameLayers.SightMask, QueryTriggerInteraction.Ignore)) return;
        investigatePoint = position;
        State = EnemyState.Investigate;
        searchUntil = Time.time + D.searchSeconds;
        SetSpeed(D.walkSpeed * 1.3f);
        MoveTo(position);
    }

    private void OnDamaged(DamageInfo info)
    {
        if (State == EnemyState.Dead) return;
        Bark(D.barkHurt, 0.4f);
        AudioService.Play(D.hurtSound, transform.position);
        FlashBody(1f);
        Suppression = Mathf.Min(1f, Suppression + 0.3f * D.suppressible);
        if (info.Source != null && !info.Source.transform.IsChildOf(transform))
        {
            lastSeen = info.Source.transform.position;
            lastSeenTime = Time.time;
            EnemySquad.Report(lastSeen);
        }
        if (State != EnemyState.Combat) BecomeAlert(false);
        else nextThink = Mathf.Min(nextThink, Time.time + 0.1f);
    }

    private void BecomeAlert(bool sawTarget)
    {
        if (State == EnemyState.Alert || State == EnemyState.Combat) return;
        State = EnemyState.Alert;
        reactUntil = Time.time + (sawTarget ? D.reaction : D.reaction * 0.5f) * DifficultyProfile.Current.enemyReaction * boost.reaction;
        AudioService.Play(D.alertSound, transform.position);
        if (Bark(sawTarget ? D.barkSpotted : D.barkHurt, 0f) && sawTarget) AudioService.Play(D.barkSound, eye.position);
        Stop();
    }

    private void ShareAlert()
    {
        foreach (EnemyBrain other in All)
        {
            if (other == this || other.State == EnemyState.Dead || other.State == EnemyState.Combat || other.dormant) continue;
            if (Vector3.Distance(other.transform.position, transform.position) > D.alertShareRadius) continue;
            other.lastSeen = lastSeen;
            other.lastSeenTime = Time.time;
            other.BecomeAlert(false);
        }
    }

    /// <summary>Starts fighting at once, knowing roughly where the target is (spawned waves, alarms).</summary>
    public void Engage(Vector3 knownPosition)
    {
        if (State == EnemyState.Dead || dormant) return;
        lastSeen = knownPosition;
        lastSeenTime = Time.time;
        EnemySquad.Report(knownPosition);
        BecomeAlert(false);
    }

    /// <summary>A player bullet flew from..to: enemies it passed close to duck and feel pinned.</summary>
    public static void BulletPassed(Vector3 from, Vector3 to, GameObject shooter)
    {
        if (shooter != null && shooter.GetComponentInParent<EnemyBrain>() != null) return;
        Vector3 d = to - from;
        float length = d.magnitude;
        if (length < 0.1f) return;
        d /= length;
        foreach (EnemyBrain e in All)
        {
            if (e.State == EnemyState.Dead || e.dormant || e.D.passive) continue;
            Vector3 chest = e.transform.position + Vector3.up * 1.2f;
            float along = Mathf.Clamp(Vector3.Dot(chest - from, d), 0f, length);
            float miss = Vector3.Distance(chest, from + d * along);
            if (miss > 1.8f) continue;
            e.Suppression = Mathf.Min(1f, e.Suppression + (0.15f + 0.3f * (1f - miss / 1.8f)) * e.D.suppressible);
            if (e.State == EnemyState.Combat && e.Suppression > 0.5f) e.nextThink = Mathf.Min(e.nextThink, Time.time + 0.1f);
            else if (e.State != EnemyState.Combat) e.Engage(from);
        }
    }

    // ---- Squad ----

    /// <summary>What the squad coordinator needs to know about this enemy.</summary>
    public SquadMember SquadFeatures() => new SquadMember
    {
        Attack = D.attack,
        CanFlank = D.canFlank && D.useCover && !D.stationary,
        CanSuppress = D.canSuppress && D.attack == EnemyAttack.Hitscan && !D.stationary && D.aimTime <= 0f,
        PrefersSuppress = D.prefersSuppress,
        GrenadeReady = grenadesLeft > 0 && Time.time >= nextGrenade && !D.stationary && !AllyNear(lastSeen, D.grenadeRadius + 0.5f),
        Sniper = D.aimTime > 0f,
        Advancer = D.advances,
        SeesPlayer = canSee,
        Distance = Flat(lastSeen - transform.position).magnitude,
        GrenadeEagerness = D.grenadeEagerness,
    };

    public void OnRoleChanged(SquadRole before, SquadRole after)
    {
        if (after == SquadRole.Flank) wantFlank = true;
        if (after == SquadRole.Suppress && !canSee) Shout(D.barkSuppress, false);
        nextThink = Mathf.Min(nextThink, Time.time + 0.05f);
    }

    /// <summary>A squad call-out (the player reloads, is hurt): shout it.</summary>
    public void CallOut(string text) => Shout(text, true);

    /// <summary>Think again on the next frame (the situation changed for the whole squad).</summary>
    public void Rethink() => nextThink = Mathf.Min(nextThink, Time.time + Random.Range(0.05f, 0.3f));

    public void OnAllyDown(Vector3 where, bool shout)
    {
        if (dormant || D.passive) return;
        if (State == EnemyState.Combat)
        {
            Suppression = Mathf.Max(Suppression, 0.55f * D.suppressible);
            if (shout) Shout(D.barkManDown, false);
            nextThink = Mathf.Min(nextThink, Time.time + 0.2f);
        }
        else Engage(where);
    }

    // ---- States ----

    private void Patrol()
    {
        if (D.stationary || patrol == null || patrol.Count == 0) return;
        SetSpeed(D.walkSpeed);
        if (Time.time < waitUntil) return;
        if (!Arrived()) return;
        waitUntil = Time.time + patrol.waitSeconds;
        patrolIndex = patrol.Next(patrolIndex, ref patrolDirection);
        MoveTo(patrol.Point(patrolIndex));
    }

    private void Investigate()
    {
        if (Arrived() || Time.time > searchUntil)
        {
            State = EnemyState.Search;
            searchUntil = Time.time + D.searchSeconds * 0.5f;
        }
    }

    private void AlertTick()
    {
        Face(lastSeen, 720f);
        if (Time.time < reactUntil) return;
        State = EnemyState.Combat;
        nextAttack = Time.time + 0.15f;
        nextThink = 0f;
        Tactic = Tactic.Engage;
    }

    private void Combat()
    {
        PlayerMotor target = Target;
        if (target == null || !target.GetComponent<Health>().Alive)
        {
            GoSearch();
            return;
        }
        float distance = Vector3.Distance(transform.position, target.transform.position);
        float lost = Time.time - lastSeenTime;
        if (ability != null)
        {
            RunAbility(target, distance);
            return;
        }
        // While it watches the player the brain turns the body (strafing, backing off to cover: gun on the
        // player); otherwise the agent turns it toward where it walks.
        bool watching = canSee || Tactic == Tactic.Suppress || Tactic == Tactic.Engage || Tactic == Tactic.BlindFire;
        if (agent != null && agent.enabled) agent.updateRotation = !watching;
        if (canSee) Face(target.transform.position, D.turnSpeed);
        else if (watching) Face(lastSeen, D.turnSpeed * 0.6f);
        if (bashAt > 0f) return; // winding up a rifle-butt strike

        // Every enemy's abilities bid when it thinks; gunmen weigh them against their tactics.
        if (Time.time >= nextThink && !throwing)
        {
            nextThink = Time.time + ThinkInterval();
            if (Tactical) Think(target, distance);
            else BidAbilities(Context(target, distance), AbilityFloor);
            if (ability != null) return;
        }

        switch (D.attack)
        {
            case EnemyAttack.Melee:
                Tactic = Tactic.Charge;
                SetSpeed(D.runSpeed);
                if (distance > D.meleeRange * 0.8f) MoveTo(ChargePoint(target, distance), 0.15f);
                else Stop();
                if (distance <= D.meleeRange && canSee && Time.time >= nextAttack)
                {
                    nextAttack = Time.time + D.attackInterval;
                    if (body != null) body.PlayAttack();
                    AudioService.Play(D.attackSound, transform.position);
                    Damage.Apply(target.GetComponent<CharacterController>(), new DamageInfo(D.damage * DifficultyProfile.Current.enemyDamage, DamageType.Melee, gameObject,
                        target.EyePosition, (target.transform.position - transform.position).normalized, 4f));
                    CameraShake.Add(0.35f);
                }
                if (!canSee && lost > 3f && Arrived()) GoSearch();
                return;
            case EnemyAttack.Explode:
                Tactic = Tactic.Charge;
                SetSpeed(D.runSpeed);
                MoveTo(ChargePoint(target, distance), 0.15f);
                if (distance <= 2f)
                {
                    Health.Kill(gameObject);
                    return;
                }
                if (!canSee && lost > 3f && Arrived()) GoSearch();
                return;
        }

        if (D.stationary)
        {
            AutoReload();
            TryAttack(target, distance, 1f);
            if (!canSee && lost > D.searchSeconds) GoSearch();
            return;
        }
        if (TryBash(target, distance)) return;
        Execute(target, distance, lost);
        if (!canSee && lost > D.searchSeconds + 2f) GoSearch();
    }

    // ---- Tactics ----

    /// <summary>A gunman who moves and takes cover (not a turret, not a melee or suicide type).</summary>
    private bool Tactical => D.attack == EnemyAttack.Hitscan && !D.stationary;

    /// <summary>What an ability must beat for enemies without tactics (melee, exploders, turrets): their plain attack.</summary>
    private const float AbilityFloor = 50f;

    /// <summary>Seconds to the next think: quick, quicker on Zor and under a commander's eye.</summary>
    private float ThinkInterval() => Random.Range(0.16f, 0.28f) * DifficultyProfile.Current.enemyReaction * boost.reaction;

    private void Think(PlayerMotor target, float distance)
    {
        TacticContext c = Context(target, distance);
        Tactic next = EnemyTactics.Choose(c, TacticsProfile.Active, out float best);
        BidAbilities(c, best);
        if (ability != null) return;
        if (next != Tactic || (next == Tactic.EvadeGrenade && threat != null)) Begin(next, target);
    }

    /// <summary>Everything this enemy knows about its fight right now, for tactics and abilities.</summary>
    public TacticContext Context(PlayerMotor target, float distance)
    {
        bool hasCover = D.useCover && Time.time >= noCoverUntil && CoverNearby();
        float lost = Time.time - lastSeenTime;
        var c = new TacticContext
        {
            Role = Role,
            Current = Tactic,
            CanSee = canSee,
            UsesCover = D.useCover,
            HasCover = hasCover,
            InCover = InCover,
            CoverExposed = cover != null && canSee && Exposed(cover, target.EyePosition),
            Flanked = cover != null && InCover && !cover.Faces(lastSeen),
            MagazineEmpty = D.magazine > 0 && magazine <= 0,
            GrenadeThreat = FindGrenadeThreat(out threat),
            GrenadeReady = grenadesLeft > 0 && Time.time >= nextGrenade && EnemySquad.GrenadeAllowed && !AllyNear(lastSeen, D.grenadeRadius + 0.5f),
            WantsFlank = wantFlank,
            Retreated = retreated,
            Advancer = D.advances,
            BlindFire = D.blindFire && D.attack == EnemyAttack.Hitscan,
            Health01 = Health.Current / Mathf.Max(1f, Health.maximum),
            RetreatHealth = D.retreatHealth,
            Suppression01 = Suppression,
            SecondsInCover = InCover ? Time.time - coverSince : 0f,
            SecondsSinceSeen = lost,
            Distance = distance,
            PreferredRange = D.preferredRange,
            ShotsSinceMove = shotsSinceMove,
            PlayerVulnerable = EnemySquad.PlayerVulnerable,
            RelocateAfterShots = D.relocateAfterShots,
            AimedSeconds = aimedSeconds,
            PlayerHidden = EnemySquad.PlayerHidden,
            SquadSize = Mathf.Max(1, EnemySquad.Fighting),
        };
        if (lost > 5f && c.Role == SquadRole.Suppress) c.Role = SquadRole.Hold; // nothing left to pin down
        return c;
    }

    // ---- Abilities ----

    /// <summary>Ready abilities bid against the best tactic's score; the highest bid starts.</summary>
    private void BidAbilities(in TacticContext c, float best)
    {
        EnemyAbility pick = null;
        foreach (EnemyAbility a in abilities)
        {
            if (a == null || a.Passive || !a.Ready) continue;
            float s = a.Score(c);
            if (s > best)
            {
                best = s;
                pick = a;
            }
        }
        if (pick != null) TryStartAbility(pick);
    }

    private void RunAbility(PlayerMotor target, float distance)
    {
        // A grenade at its feet still beats anything but an unstoppable move.
        if (Tactical && !ability.Unstoppable && FindGrenadeThreat(out threat))
        {
            EndAbility(ability, true);
            Begin(Tactic.EvadeGrenade, target);
            return;
        }
        EnemyAbility running = ability;
        if (!running.Tick())
        {
            EndAbility(running, false);
            return;
        }
        if (ability == running && running.AllowsShooting) TryAttack(target, distance, 1.4f);
    }

    /// <summary>Starts an ability now (it won the bidding, or it reacts to something). False if busy, stunned, not fighting or not ready.</summary>
    public bool TryStartAbility(EnemyAbility a)
    {
        if (a == null || a.Brain != this || !a.Ready || ability != null || throwing || bashAt > 0f || State != EnemyState.Combat) return false;
        if (body != null && body.Staggered && !a.Unstoppable) return false;
        if (!a.Begin())
        {
            // No room or no path right now: try it again in a moment, not on every think (and keep shooting meanwhile).
            a.ReadyAt = Mathf.Max(a.ReadyAt, Time.time + 1f);
            return false;
        }
        if (!a.AllowsShooting && burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
            if (laser != null) laser.enabled = false;
        }
        ability = a;
        Tactic = Tactic.Ability;
        return true;
    }

    /// <summary>Ends the running ability (done, or cut short) and thinks again at once.</summary>
    public void EndAbility(EnemyAbility a, bool interrupted)
    {
        if (a == null) return;
        if (a != ability)
        {
            a.End(interrupted);
            return;
        }
        ability = null;
        a.End(interrupted);
        if (State == EnemyState.Dead) return;
        Resume();
        Tactic = Tactic.Engage;
        nextThink = 0f;
    }

    private void Begin(Tactic next, PlayerMotor target)
    {
        Tactic = next;
        switch (next)
        {
            case Tactic.TakeCover:
                if (MoveToCover(target, CoverMode.Normal)) Shout(D.barkCover, false);
                else Fallback();
                break;
            case Tactic.Relocate:
                shotsSinceMove = 0;
                if (MoveToCover(target, CoverMode.Normal, cover)) Shout(D.barkRelocate, false);
                else Fallback();
                break;
            case Tactic.Flank:
                wantFlank = false;
                if (!MoveToCover(target, CoverMode.Flank)) MoveTo(FlankPoint(), 0.25f, true);
                SetSpeed(D.runSpeed);
                Shout(D.barkFlank, false);
                break;
            case Tactic.Advance:
                if (!D.useCover || !MoveToCover(target, CoverMode.Advance))
                {
                    ReleaseCover();
                    MoveTo(lastSeen + (transform.position - lastSeen).normalized * D.preferredRange, 0.25f, true);
                }
                SetSpeed(D.runSpeed);
                Shout(D.barkAdvance, false);
                break;
            case Tactic.Retreat:
                retreated = true;
                if (MoveToCover(target, CoverMode.Retreat)) Shout(D.barkRetreat, true);
                else Fallback();
                break;
            case Tactic.Reload:
                if (burstRoutine != null) { StopCoroutine(burstRoutine); burstRoutine = null; }
                reloadUntil = Time.time + D.reloadSeconds;
                AudioService.Play(D.reloadSound, transform.position);
                Shout(D.barkReload, false);
                break;
            case Tactic.EvadeGrenade:
                if (threat != null)
                {
                    Vector3 away = Flat(transform.position - threat.transform.position);
                    if (away.sqrMagnitude < 0.01f) away = -transform.forward;
                    ReleaseCover();
                    SetSpeed(D.runSpeed);
                    MoveTo(transform.position + away.normalized * (threat.explosionRadius + 3f), 0.1f, true);
                    Shout(D.barkGrenadeWarn, true);
                }
                break;
            case Tactic.ThrowGrenade:
                StartCoroutine(ThrowGrenade());
                break;
            case Tactic.Suppress:
                Shout(D.barkSuppress, false);
                break;
        }
    }

    /// <summary>
    /// Where a charging melee or suicide type runs: at the player, weaving side to side while still far
    /// (its strafe value), so it is not a straight-line shot.
    /// </summary>
    private Vector3 ChargePoint(PlayerMotor target, float distance)
    {
        Vector3 goal = canSee ? target.transform.position : lastSeen;
        if (D.strafe <= 0f || distance < 5f) return goal;
        Vector3 to = Flat(goal - transform.position);
        Vector3 ahead = to.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, ahead);
        float weave = Mathf.Sin(Time.time * 2.6f + GetInstanceID()) * Mathf.Min(2.4f, distance * 0.2f) * D.strafe;
        return transform.position + ahead * Mathf.Min(to.magnitude, 4f) + side * weave;
    }

    /// <summary>No usable cover: fight from where it stands for a while.</summary>
    private void Fallback()
    {
        noCoverUntil = Time.time + 2.5f;
        Tactic = Tactic.Engage;
    }

    private void Execute(PlayerMotor target, float distance, float lost)
    {
        switch (Tactic)
        {
            case Tactic.TakeCover:
            case Tactic.Relocate:
            case Tactic.Flank:
            case Tactic.Advance:
            case Tactic.Retreat:
                SetSpeed(D.runSpeed);
                KeepCoverDestination();
                if ((cover != null && InCover) || (cover == null && Arrived()))
                {
                    nextThink = 0f;
                    if (Tactic != Tactic.Retreat) Tactic = Tactic.Engage;
                }
                if (Tactic != Tactic.Retreat) TryAttack(target, distance, 1.6f); // shoots on the move, less accurately
                break;
            case Tactic.Engage:
                if (!canSee && lost > TacticsProfile.Active.huntAfter && D.aimTime <= 0f)
                {
                    // Lost for a while: leave cover and hunt where the player was heading.
                    ReleaseCover();
                    SetSpeed(Mathf.Lerp(D.walkSpeed, D.runSpeed, 0.5f));
                    MoveTo(PredictedLastSeen());
                }
                else if (cover != null) KeepCoverDestination();
                else KeepRange(target, distance);
                Peek();
                TryAttack(target, distance, 1f);
                break;
            case Tactic.Suppress:
                if (cover != null) KeepCoverDestination();
                if (canSee) TryAttack(target, distance, 1f);
                else TryFire(FireMode.Suppressive, 0.8f);
                break;
            case Tactic.BlindFire:
                if (cover != null) KeepCoverDestination();
                TryFire(FireMode.Blind, 1.1f);
                break;
            case Tactic.Reload:
                if (cover != null) KeepCoverDestination();
                if (Time.time >= reloadUntil)
                {
                    magazine = D.magazine;
                    reloadUntil = 0f;
                    nextThink = 0f;
                    Tactic = Tactic.Engage;
                }
                break;
            case Tactic.EvadeGrenade:
                SetSpeed(D.runSpeed);
                if (threat == null || !threat.isActiveAndEnabled || Arrived()) nextThink = 0f;
                break;
            case Tactic.ThrowGrenade:
                Stop();
                break;
        }
    }

    /// <summary>
    /// The player is in its face: instead of a point-blank burst it raises the rifle butt (a short
    /// wind-up the player can step back from) and strikes, pushing the player away.
    /// </summary>
    private bool TryBash(PlayerMotor target, float distance)
    {
        if (!D.bash || !Tactical || !canSee || distance > D.meleeRange || Time.time < nextBash || throwing) return false;
        if (Vector3.Angle(Flat(transform.forward), Flat(target.transform.position - transform.position)) > 70f) return false;
        if (burstRoutine != null)
        {
            StopCoroutine(burstRoutine);
            burstRoutine = null;
        }
        nextBash = Time.time + 1.6f;
        bashAt = Time.time + 0.22f;
        Stop();
        if (body != null) body.PlayAttack();
        Shout(D.barkBash, false);
        return true;
    }

    private void ResolveBash()
    {
        bashAt = 0f;
        Resume();
        PlayerMotor target = Target;
        if (target == null || State != EnemyState.Combat) return;
        Vector3 to = Flat(target.transform.position - transform.position);
        if (to.magnitude > D.meleeRange + 0.4f || Vector3.Angle(Flat(transform.forward), to) > 80f) return; // stepped back in time
        Vector3 dir = to.normalized;
        AudioService.Play(D.bashSound, transform.position + Vector3.up * 1.2f);
        Damage.Apply(target.GetComponent<CharacterController>(), new DamageInfo(D.bashDamage * DifficultyProfile.Current.enemyDamage * boost.damage,
            DamageType.Melee, gameObject, target.EyePosition, dir, 6f));
        target.AddImpulse(dir * 7f + Vector3.up * 1.5f);
        CameraShake.Add(0.4f);
    }

    /// <summary>Turrets and other enemies without tactics reload on their own.</summary>
    private void AutoReload()
    {
        if (D.magazine <= 0 || magazine > 0) return;
        if (reloadUntil <= 0f)
        {
            reloadUntil = Time.time + D.reloadSeconds;
            AudioService.Play(D.reloadSound, transform.position);
        }
        else if (Time.time >= reloadUntil)
        {
            magazine = D.magazine;
            reloadUntil = 0f;
        }
    }

    /// <summary>Behind low cover: duck, then rise every second or two to look and shoot.</summary>
    private void Peek()
    {
        if (!InCover || cover.height != LDCoverHeight.Alcak || burstRoutine != null) return;
        if (Time.time < nextPeek || Time.time < peekUntil) return;
        peekUntil = Time.time + 1.3f;
        nextPeek = peekUntil + Random.Range(0.7f, 1.8f) + Suppression * 2f;
    }

    private void KeepRange(PlayerMotor target, float distance)
    {
        SetSpeed(D.strafe > 0f && Time.time < strafeUntil ? Mathf.Lerp(D.walkSpeed, D.runSpeed, 0.35f * D.strafe) : D.walkSpeed);
        if (!canSee) { MoveTo(lastSeen); return; }
        if (distance > D.preferredRange + 1.5f) MoveTo(target.transform.position, 0.3f);
        else if (distance < D.minRange)
        {
            Vector3 away = transform.position + (transform.position - target.transform.position).normalized * 3f;
            MoveTo(away);
        }
        else if (D.strafe > 0f && Time.time >= strafeUntil)
        {
            // Never a still target in the open: short side steps, mostly switching direction.
            strafeUntil = Time.time + Random.Range(0.5f, 1.2f) / Mathf.Lerp(0.5f, 1.4f, D.strafe);
            if (Random.value < 0.7f) strafeSide = -strafeSide;
            Vector3 side = Vector3.Cross(Vector3.up, target.transform.position - transform.position).normalized;
            Vector3 point = transform.position + side * strafeSide * Random.Range(1.2f, 2.6f) * Mathf.Max(0.4f, D.strafe);
            SetSpeed(Mathf.Lerp(D.walkSpeed, D.runSpeed, 0.35f * D.strafe));
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 1f, NavMesh.AllAreas)) MoveTo(hit.position, 0.1f, true);
        }
        else if (D.strafe <= 0f && Arrived())
        {
            Vector3 side = Vector3.Cross(Vector3.up, target.transform.position - transform.position).normalized;
            MoveTo(transform.position + side * Random.Range(-2.5f, 2.5f));
        }
    }

    /// <summary>Where the player probably went: the last sighting pushed along the motion it was seen with.</summary>
    public Vector3 PredictedLastSeen()
    {
        float lost = Mathf.Clamp(Time.time - lastSeenTime, 0f, 1.5f);
        Vector3 guess = lastSeen + EnemySquad.LastKnownVelocity * lost;
        return NavMesh.SamplePosition(guess, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position : lastSeen;
    }

    private void KeepCoverDestination()
    {
        // Re-issue the cover destination if something else (a throttled call) replaced it.
        if (cover != null && agent != null && agent.enabled && agent.isOnNavMesh && Flat(agent.destination - cover.transform.position).sqrMagnitude > 0.36f)
            MoveTo(cover.transform.position);
    }

    private Vector3 FlankPoint()
    {
        Vector3 from = Flat(transform.position - lastSeen);
        if (from.sqrMagnitude < 0.01f) from = -transform.forward;
        int pincer = EnemySquad.FlankSideOf(this);
        float side = pincer != 0 ? pincer : Random.value < 0.5f ? -1f : 1f;
        Vector3 dir = Quaternion.Euler(0f, 70f * side, 0f) * from.normalized;
        Vector3 point = lastSeen + dir * Mathf.Max(D.minRange + 1f, D.preferredRange * 0.8f);
        return NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
    }

    private bool FindGrenadeThreat(out Projectile found)
    {
        found = null;
        foreach (Projectile p in Projectile.Live)
        {
            if (p == null || !p.Explosive || p.fuse <= 0f) continue;
            // A squadmate's grenade still flying overhead (or leaving the thrower's hand) is no threat yet:
            // only one that has come down near it is.
            if (p.Velocity.sqrMagnitude > 4f && p.Owner != null && p.Owner.GetComponent<EnemyBrain>() != null) continue;
            if (Vector3.Distance(p.transform.position, transform.position) > p.explosionRadius + 1.5f) continue;
            found = p;
            return true;
        }
        return false;
    }

    // ---- Cover ----

    private static List<LDCoverPoint> CoverPoints()
    {
        if (Time.time - coverCacheTime > 2f || coverCache.Exists(p => p == null))
        {
            coverCache.Clear();
            coverCache.AddRange(FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None));
            coverCacheTime = Time.time;
        }
        return coverCache;
    }

    private bool CoverNearby()
    {
        float r2 = D.coverSearchRadius * D.coverSearchRadius;
        foreach (LDCoverPoint p in CoverPoints())
            if (p != null && (p.transform.position - transform.position).sqrMagnitude < r2) return true;
        return false;
    }

    private bool MoveToCover(PlayerMotor target, CoverMode mode, LDCoverPoint leave = null)
    {
        LDCoverPoint next = ChooseCover(target, mode, leave);
        if (next == null) return false;
        ReleaseCover();
        cover = next;
        TakenCover.Add(cover);
        coverSince = Time.time;
        SetSpeed(D.runSpeed);
        MoveTo(cover.transform.position, 0.25f, true);
        return true;
    }

    private LDCoverPoint ChooseCover(PlayerMotor target, CoverMode mode, LDCoverPoint leave)
    {
        options.Clear();
        optionPoints.Clear();
        Vector3 playerEye = lastSeen + Vector3.up * 1.5f;
        float radius = D.coverSearchRadius * (mode == CoverMode.Normal ? 1f : 1.4f);
        foreach (LDCoverPoint p in CoverPoints())
        {
            if (p == null || Vector3.Distance(p.transform.position, transform.position) > radius) continue;
            if (!Reachable(p.transform.position)) continue;
            options.Add(new CoverOption
            {
                Position = p.transform.position,
                Facing = p.transform.forward,
                Exposed = Exposed(p, playerEye),
                Occupied = p == leave || (TakenCover.Contains(p) && p != cover),
                FacesPlayer = p.Faces(lastSeen),
            });
            optionPoints.Add(p);
        }
        Vector3? anchor = null;
        mates.Clear();
        foreach (EnemyBrain other in All)
        {
            if (other == this || other.State != EnemyState.Combat) continue;
            mates.Add(other.cover != null ? other.cover.transform.position : other.transform.position);
            if (other.Role == SquadRole.Suppress || anchor == null) anchor = other.transform.position;
        }
        int index = EnemyTactics.ChooseCover(options, transform.position, lastSeen, D.preferredRange, D.minRange, mode, anchor, mates,
            mode == CoverMode.Flank ? EnemySquad.FlankSideOf(this) : 0);
        return index >= 0 ? optionPoints[index] : null;
    }

    private static NavMeshPath pathStore;

    /// <summary>Cover on a ledge or behind a wall it cannot walk to is no cover.</summary>
    private bool Reachable(Vector3 point)
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return true;
        if (pathStore == null) pathStore = new NavMeshPath();
        return NavMesh.CalculatePath(agent.nextPosition, point, NavMesh.AllAreas, pathStore) && pathStore.status == NavMeshPathStatus.PathComplete;
    }

    private static bool Exposed(LDCoverPoint point, Vector3 playerEye)
    {
        float head = point.height == LDCoverHeight.Alcak ? 0.8f : 1.5f;
        Vector3 at = point.transform.position + Vector3.up * head;
        return !Physics.Linecast(playerEye, at, GameLayers.SightMask, QueryTriggerInteraction.Ignore);
    }

    // ---- Shooting ----

    private bool Reloading => Tactic == Tactic.Reload || (D.magazine > 0 && magazine <= 0);

    private void TryAttack(PlayerMotor target, float distance, float spreadScale)
    {
        if (!canSee || distance > D.attackRange || Time.time < nextAttack || burstRoutine != null || Reloading || throwing) return;
        float lease = D.attackInterval * boost.fireInterval + D.burst * D.burstInterval + D.aimTime;
        // The sniper's laser is warning enough, and an assault already in the player's face is a threat
        // they can see: neither waits in the attack queue.
        if (AllyInLine(muzzle.position, aimPoint))
        {
            nextAttack = Time.time + 0.3f; // a squadmate is in the line of fire: wait for a clear shot
            return;
        }
        bool queued = D.aimTime <= 0f && !(D.advances && distance <= D.preferredRange + 1.5f);
        if (queued && !AttackTokens.Request(this, lease)) return;
        nextAttack = Time.time + lease;
        burstRoutine = StartCoroutine(Burst(FireMode.Aimed, spreadScale));
    }

    /// <summary>Fire at where the player was, without seeing them: keeps their head down, chips their cover.</summary>
    private void TryFire(FireMode mode, float intervalScale)
    {
        if (Time.time < nextAttack || burstRoutine != null || Reloading || throwing) return;
        if (Time.time - lastSeenTime > 6f) return;
        nextAttack = Time.time + (D.attackInterval * boost.fireInterval + D.burst * D.burstInterval) * intervalScale;
        burstRoutine = StartCoroutine(Burst(mode, mode == FireMode.Blind ? 3f : 1.5f));
    }

    private IEnumerator Burst(FireMode mode, float spreadScale)
    {
        // Behind low cover the body first rises to shoot over it (blind fire stays down).
        if (mode != FireMode.Blind)
            for (float waited = 0f; body != null && body.CrouchBlend > 0.3f && waited < 0.6f; waited += Time.deltaTime)
                yield return null;
        if (D.aimTime > 0f && mode == FireMode.Aimed)
        {
            bool locked = false;
            yield return AimLaser(ok => locked = ok);
            if (!locked)
            {
                burstRoutine = null;
                nextAttack = Time.time + 0.8f;
                yield break;
            }
            spreadScale *= 0.2f;
        }
        for (int i = 0; i < D.burst; i++)
        {
            PlayerMotor target = Target;
            if (target == null || State != EnemyState.Combat || (body != null && body.Staggered)) break;
            if (mode == FireMode.Aimed && !canSee) break;
            if (D.magazine > 0 && magazine <= 0) break;
            Fire(target, mode, spreadScale);
            yield return new WaitForSeconds(D.burstInterval);
        }
        burstRoutine = null;
        shotsSinceMove++;
    }

    /// <summary>The sniper's tell: a laser that drifts onto the player and locks before the shot.</summary>
    private IEnumerator AimLaser(System.Action<bool> done)
    {
        Vector3 drift = Random.onUnitSphere * 1.4f;
        float t = 0f;
        laser.enabled = true;
        float aimTime = D.aimTime * DifficultyProfile.Current.sniperAim;
        while (t < aimTime)
        {
            PlayerMotor target = Target;
            if (target == null || !canSee || State != EnemyState.Combat || (body != null && body.Staggered))
            {
                laser.enabled = false;
                done(false);
                yield break;
            }
            VisiblePart(muzzle.position, target, out Vector3 part);
            Vector3 point = part + AimError() + drift * (1f - Ease.OutCubic(t / aimTime));
            Vector3 from = muzzle.position, dir = (point - from).normalized;
            Vector3 end = from + dir * D.attackRange * 1.5f;
            int count = Physics.RaycastNonAlloc(from, dir, hits, D.attackRange * 1.5f, GameLayers.ShotMask | GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(transform) && hits[i].distance < nearest) { nearest = hits[i].distance; end = hits[i].point; }
            laser.SetPosition(0, from);
            laser.SetPosition(1, ShortOfEye(from, end));
            laser.widthMultiplier = Mathf.Lerp(0.02f, 0.045f, t / aimTime);
            t += Time.deltaTime;
            yield return null;
        }
        laser.enabled = false;
        done(true);
    }

    private void Fire(PlayerMotor target, FireMode mode, float spreadScale)
    {
        Vector3 toward = Flat(lastSeen - transform.position).normalized;
        Vector3 from = ShotOrigin(mode == FireMode.Blind ? transform.position + Vector3.up * 1.25f + toward * 0.45f : muzzle.position);
        Vector3 aim;
        if (mode == FireMode.Aimed)
        {
            VisiblePart(from, target, out aim);
            aim += AimError();
        }
        else aim = lastSeen + Vector3.up * Random.Range(0.6f, 1.6f) + Random.insideUnitSphere * 0.4f;
        if (D.magazine > 0) magazine--;
        AudioService.Play(D.attackSound, from);
        if (body != null) body.OnFire();
        if (flash != null && mode != FireMode.Blind)
        {
            flash.SetActive(true);
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            flashUntil = Time.time + 0.05f;
        }
        float spread = D.spread * spreadScale * (1f + Suppression * 0.8f) * DifficultyProfile.Current.enemySpread * boost.spread;
        Vector3 forward = (aim - from).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 up = Vector3.Cross(forward, right);
        Vector3 end = from + forward * D.attackRange;
        for (int p = 0; p < Mathf.Max(1, D.pellets); p++)
        {
            Vector3 direction = PlayerWeapons.SpreadDirection(forward, up, right, spread, Random.value, Random.value);
            end = from + direction * D.attackRange * 1.5f;
            int count = Physics.RaycastNonAlloc(from, direction, hits, D.attackRange * 1.5f, GameLayers.ShotMask | GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            RaycastHit best = default;
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(transform) && !IsAlly(hits[i].collider) && hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; }
            if (nearest == float.MaxValue)
            {
                NearMiss(target, from, direction, D.attackRange * 1.5f);
                continue;
            }
            if (!best.transform.IsChildOf(target.transform)) NearMiss(target, from, direction, best.distance);
            end = best.point;
            Damage.Apply(best.collider, new DamageInfo(D.damage * DifficultyProfile.Current.enemyDamage * boost.damage, DamageType.Bullet, gameObject, best.point, direction, 1f));
            if (Damage.Find(best.collider) == null) ImpactEffects.Hit(best, false); // marks only on the world, never on a body
        }
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, ShortOfEye(from, end));
        tracer.enabled = true;
        tracerUntil = Time.time + 0.05f;
    }

    /// <summary>
    /// A tracer or laser that ends on the player stops 1.5 m short of the camera: drawn all the way to the
    /// eye, a few centimetres of line width fill the screen as a big wedge.
    /// </summary>
    private static Vector3 ShortOfEye(Vector3 from, Vector3 end)
    {
        const float Clear = 1.5f;
        Camera eye = Camera.main;
        if (eye == null) return end;
        float toEye = Vector3.Distance(end, eye.transform.position);
        if (toEye >= Clear) return end;
        Vector3 line = end - from;
        float length = line.magnitude;
        float cut = Clear - toEye;
        return length <= cut ? from : from + line * ((length - cut) / length);
    }

    /// <summary>
    /// Pressed against a thin wall, the muzzle pokes out through it: then the shot starts inside the body,
    /// so it hits the wall instead of the player behind it.
    /// </summary>
    private Vector3 ShotOrigin(Vector3 muzzlePoint)
    {
        Vector3 core = new Vector3(transform.position.x, muzzlePoint.y, transform.position.z);
        Vector3 d = muzzlePoint - core;
        if (d.sqrMagnitude < 0.0001f) return muzzlePoint;
        int count = Physics.RaycastNonAlloc(core, d.normalized, hits, d.magnitude, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (!hits[i].transform.IsChildOf(transform) && !IsAlly(hits[i].collider)) return core;
        return muzzlePoint;
    }

    /// <summary>
    /// Where its aim lands off the player: it sees a moment late (aimLag, scaled by difficulty), so a
    /// moving player is behind its aim; a sharp shooter predicts the run from that late look.
    /// </summary>
    private Vector3 AimError() => TargetTracker.AimOffset(Time.time, D.aimLag * DifficultyProfile.Current.enemyReaction * boost.reaction, D.leadTarget);

    /// <summary>A bullet that missed the player close by: a whiz past the ear and a flinch of the camera.</summary>
    private void NearMiss(PlayerMotor target, Vector3 from, Vector3 direction, float length)
    {
        if (target == null || Time.time < nextWhiz) return;
        Vector3 ear = target.EyePosition;
        float along = Vector3.Dot(ear - from, direction);
        if (along < 2f || along > length) return;
        Vector3 closest = from + direction * along;
        float miss = Vector3.Distance(ear, closest);
        if (miss > 1.5f) return;
        nextWhiz = Time.time + 0.07f;
        AudioService.Play(D.whizSound, closest);
        CameraShake.Add(0.06f * (1f - miss / 1.5f));
    }

    // ---- Grenades ----

    private IEnumerator ThrowGrenade()
    {
        throwing = true;
        Stop();
        int volley = Mathf.Clamp(D.grenadeVolley, 1, Mathf.Max(1, grenadesLeft));
        nextGrenade = Time.time + D.grenadeCooldown * DifficultyProfile.Current.grenadeCooldown;
        EnemySquad.GrenadeThrown((volley - 1) * D.grenadeVolleyInterval);
        Shout(D.barkGrenade, true);
        for (int i = 0; i < volley; i++)
        {
            if (body != null) body.PlayAttack();
            float windup = i == 0 ? 0.4f : D.grenadeVolleyInterval;
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                Face(lastSeen, 720f);
                yield return null;
            }
            bool slipped = body != null && body.Staggered;
            // The first lands where the player is heading, the rest on the escape routes either side.
            Vector3 goal = GrenadeGoal(i);
            if (State != EnemyState.Combat || (!slipped && AllyNear(goal, D.grenadeRadius + 1f))) break;
            grenadesLeft--;
            Vector3 start = transform.position + Vector3.up * 1.7f + transform.forward * 0.4f;
            // Staggered mid-throw: the grenade slips and lands at its own feet.
            LaunchGrenade(start, slipped ? transform.position + transform.forward * 0.8f : goal);
            if (slipped || grenadesLeft <= 0) break;
        }
        yield return new WaitForSeconds(0.3f);
        throwing = false;
        Resume();
        nextThink = 0f;
        Tactic = Tactic.Engage;
    }

    /// <summary>Squad bullets pass through squadmates: no friendly fire from guns.</summary>
    private bool IsAlly(Collider c)
    {
        EnemyBrain other = c.GetComponentInParent<EnemyBrain>();
        return other != null && other != this;
    }

    private bool AllyInLine(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float length = d.magnitude;
        if (length < 0.1f) return false;
        d /= length;
        foreach (EnemyBrain e in All)
        {
            if (e == this || e.State == EnemyState.Dead || e.dormant) continue;
            Vector3 chest = e.transform.position + Vector3.up * 1.1f;
            float along = Vector3.Dot(chest - from, d);
            if (along < 0.5f || along > length - 0.5f) continue;
            if (Vector3.Distance(chest, from + d * along) < 0.6f) return true;
        }
        return false;
    }

    /// <summary>Is a squadmate standing where a grenade would land?</summary>
    private bool AllyNear(Vector3 point, float radius)
    {
        foreach (EnemyBrain e in All)
            if (e != this && e.State != EnemyState.Dead && !e.dormant && Flat(e.transform.position - point).sqrMagnitude < radius * radius) return true;
        return false;
    }

    /// <summary>
    /// Where grenade number <paramref name="index"/> of a volley lands: the first where the player will be
    /// when it lands (from their run, never far from the last sighting), the rest 2.5 m to either side.
    /// </summary>
    private Vector3 GrenadeGoal(int index)
    {
        Vector3 goal = lastSeen;
        if (Time.time - lastSeenTime < 1.5f && TargetTracker.Count > 1)
        {
            // From what it saw (not from where the player really is now, behind a wall).
            Vector3 ahead = TargetTracker.PositionAt(lastSeenTime) + TargetTracker.VelocityAt(lastSeenTime) * (0.9f + Time.time - lastSeenTime);
            ahead.y = lastSeen.y;
            goal = lastSeen + Vector3.ClampMagnitude(ahead - lastSeen, 4f);
        }
        if (index > 0)
        {
            Vector3 side = Vector3.Cross(Vector3.up, Flat(goal - transform.position)).normalized;
            goal += side * (index % 2 == 1 ? 2.5f : -2.5f) * ((index + 1) / 2);
        }
        return goal + new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
    }

    /// <summary>Throws one of its grenades (its data's damage, radius and fuse) from <paramref name="start"/> to land at <paramref name="goal"/>.</summary>
    public void LaunchGrenade(Vector3 start, Vector3 goal)
    {
        if (grenadeTemplate == null)
        {
            Palette palette = Palette.Active;
            grenadeTemplate = Projectile.Template("DusmanBomba", palette != null && palette.Has("Tehlike") ? palette.Get("Tehlike") : Color.red, 0.18f, D.grenadeModel);
        }
        const float gravity = -15f;
        Vector3 delta = goal - start;
        float time = Mathf.Clamp(Flat(delta).magnitude / 11f, 0.55f, 1.5f);
        Vector3 velocity = (delta - 0.5f * gravity * time * time * Vector3.up) / time;
        var g = Pool.Spawn(grenadeTemplate, start, Quaternion.identity).GetComponent<Projectile>();
        g.speed = velocity.magnitude;
        g.gravity = gravity;
        g.explosionRadius = D.grenadeRadius;
        g.damage = D.grenadeDamage * DifficultyProfile.Current.enemyDamage;
        g.force = 10f;
        g.radius = 0.09f;
        g.fuse = D.grenadeFuse;
        g.bounce = true;
        // Aimed where the player is going, it often lands on them: it bounces off and the fuse still gives them time to run.
        g.burstOnTargets = D.grenadeFuse <= 0f;
        g.selfDamage = 1f;
        g.impactSound = D.grenadeSound;
        g.bounceSound = D.grenadeBounceSound;
        g.Launch(start, velocity.normalized, gameObject);
    }

    private void Search()
    {
        SetSpeed(D.walkSpeed);
        if (Time.time > searchUntil)
        {
            State = EnemyState.Patrol;
            if (patrol != null && patrol.Count > 0) MoveTo(patrol.Point(patrolIndex));
            return;
        }
        if (Arrived() && !D.stationary)
        {
            // Searchers fan out: each takes its own sector around the last known spot.
            float angle = searchSlot * 137.5f + Random.Range(-40f, 40f);
            Vector3 random = lastSeen + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * Random.Range(3f, 7f);
            if (NavMesh.SamplePosition(random, out NavMeshHit hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position);
        }
        if (D.stationary) visual.Rotate(0f, 40f * Time.deltaTime, 0f);
    }

    private void GoSearch()
    {
        if (State == EnemyState.Dead) return;
        if (ability != null) EndAbility(ability, true);
        if (agent != null) agent.updateRotation = true; // searching: face where it walks
        bashAt = 0f;
        searchSlot = 0;
        foreach (EnemyBrain e in All) if (e != this && e.State == EnemyState.Search) searchSlot++;
        State = EnemyState.Search;
        searchUntil = Time.time + D.searchSeconds;
        ReleaseCover();
        AttackTokens.Release(this);
        EnemySquad.Forget(this);
        if (laser != null) laser.enabled = false;
        Shout(searchSlot == 0 ? D.barkLost : D.barkSearch, false);
        MoveTo(lastSeen);
    }

    // ---- Death ----

    private void OnDied(DamageInfo info)
    {
        State = EnemyState.Dead;
        if (ability != null) EndAbility(ability, true);
        bashAt = 0f;
        All.Remove(this);
        ReleaseCover();
        AttackTokens.Release(this);
        EnemySquad.MemberDied(this, info.Type == DamageType.Melee);
        StopAllCoroutines();
        burstRoutine = null;
        // A hit flash cut short by the death would leave the corpse glowing white.
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is LineRenderer) continue;
            r.GetPropertyBlock(block);
            block.SetFloat("_FlashAmount", 0f);
            r.SetPropertyBlock(block);
        }
        if (laser != null) laser.enabled = false;
        if (tracer != null) tracer.enabled = false;
        if (flash != null) flash.SetActive(false);
        if (agent != null && agent.enabled) agent.enabled = false;
        if (body == null)
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        AudioService.Play(D.deathSound, transform.position);
        if (barkLabel != null) barkLabel.gameObject.SetActive(false);
        if (D.attack == EnemyAttack.Explode)
        {
            Damage.Radial(transform.position + Vector3.up, D.explodeRadius, D.damage * DifficultyProfile.Current.enemyDamage, DamageType.Explosion, gameObject, 10f);
            Vfx.Play(VfxKind.Explosion, transform.position + Vector3.up * 0.6f, Vector3.up, 1.2f);
            Decals.Spawn(DecalKind.Scorch, transform.position + Vector3.up * 0.1f, Vector3.up, 3f, 30f);
            CameraShake.Add(0.6f);
            NoiseSystem.Emit(transform.position, 30f, gameObject);
        }
        if (dropOnDeath != null) Instantiate(dropOnDeath, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        DropWeapon();
        onDeath.Invoke();
        if (body != null)
        {
            // An exploder bursts apart in its own blast.
            if (D.attack == EnemyAttack.Explode)
            {
                info.Type = DamageType.Explosion;
                info.Gore = 1f;
                info.Force = Mathf.Max(info.Force, 8f);
                info.Direction = Vector3.up;
            }
            body.Die(info); // ragdoll corpse instead of tipping over
        }
        else StartCoroutine(Die(info.Direction));
    }

    private IEnumerator Die(Vector3 direction)
    {
        Transform body = visual != null ? visual : transform;
        Vector3 axis = Vector3.Cross(Vector3.up, direction.sqrMagnitude > 0.01f ? direction : -transform.forward).normalized;
        if (axis.sqrMagnitude < 0.01f) axis = transform.right;
        Quaternion start = body.rotation, end = Quaternion.AngleAxis(D.attack == EnemyAttack.Explode ? 0f : 80f, axis) * start;
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            body.rotation = Quaternion.Slerp(start, end, Ease.OutCubic(t));
            yield return null;
        }
        yield return new WaitForSeconds(D.attack == EnemyAttack.Explode ? 0f : 1.2f);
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
        gameObject.SetActive(false);
    }

    // ---- Helpers ----

    /// <summary>Tells the body where to look and when to stay down behind low cover.</summary>
    private void UpdateBody()
    {
        if (body == null) return;
        PlayerMotor target = Target;
        bool fighting = State == EnemyState.Combat || State == EnemyState.Alert;
        body.Aiming = fighting && D.attack == EnemyAttack.Hitscan && Tactic != Tactic.EvadeGrenade && Tactic != Tactic.Retreat && !throwing && Tactic != Tactic.Reload;
        body.Reloading = fighting && (Tactic == Tactic.Reload || (D.stationary == false && reloadUntil > Time.time));
        if (target != null) body.AimPoint = canSee ? aimPoint : lastSeen + Vector3.up * 1.2f;
        bool atLowCover = InCover && cover.height == LDCoverHeight.Alcak && Arrived();
        // Stays down while reloading, blind-firing, pinned, between peeks, or while the player's crosshair waits on its cover.
        bool down = Tactic == Tactic.Reload || Tactic == Tactic.BlindFire || Suppression > 0.6f || Time.time >= peekUntil
            || aimedSeconds >= TacticsProfile.Active.aimedThreshold * 2f;
        if (atLowCover) body.Crouch = burstRoutine == null && down ? 1f : 0f;
        else body.Crouch = fighting && Suppression > 0.75f && burstRoutine == null ? 0.35f : 0f; // flinches lower in the open
        if (ability != null)
        {
            body.Aiming = ability.BodyAiming;
            if (ability.BodyCrouch >= 0f) body.Crouch = ability.BodyCrouch;
        }
    }

    /// <summary>A squad shout: ordinary ones wait their turn so the squad does not talk over itself.</summary>
    public void Shout(string text, bool important)
    {
        if (string.IsNullOrEmpty(text) || !EnemySquad.TryBark(important)) return;
        if (Bark(text, important ? -10f : 0f)) AudioService.Play(D.barkSound, eye.position);
    }

    /// <summary>Shows a line above its head without waiting for the squad (false if it spoke a moment ago).</summary>
    public bool Bark(string text, float minGap)
    {
        if (barkLabel == null || string.IsNullOrEmpty(text) || Time.time < nextBark - 1f + minGap) return false;
        barkLabel.text = text;
        barkUntil = Time.time + 1.6f;
        nextBark = Time.time + 2.5f;
        return true;
    }

    /// <summary>A short white flash of the whole body (hit, ability tell).</summary>
    public void FlashBody(float amount)
    {
        StartCoroutine(Flash());
        IEnumerator Flash()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
            {
                foreach (Renderer r in renderers)
                {
                    if (r == null || r is LineRenderer) continue;
                    r.GetPropertyBlock(block);
                    block.SetFloat("_FlashAmount", (1f - t) * amount * 0.8f);
                    r.SetPropertyBlock(block);
                }
                yield return null;
            }
        }
    }

    /// <summary>Turns toward a point (the turret turns its head) at up to this many degrees per second.</summary>
    public void Face(Vector3 point, float degreesPerSecond)
    {
        Vector3 d = Flat(point - transform.position);
        if (d.sqrMagnitude < 0.01f) return;
        Transform turner = D.stationary && visual != null ? visual : transform;
        turner.rotation = Quaternion.RotateTowards(turner.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
    }

    /// <summary>Walks to the nearest NavMesh point (re-paths at most every <paramref name="minInterval"/> s unless forced).</summary>
    public void MoveTo(Vector3 point, float minInterval = 0.25f, bool force = false)
    {
        if (agent == null || !agent.enabled || D.stationary || (!force && Time.time < nextRepath)) return;
        nextRepath = Time.time + minInterval;
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit here, 2f, NavMesh.AllAreas)) agent.Warp(here.position);
            else return;
        }
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        agent.isStopped = false;
    }

    /// <summary>Lets the agent move again after Stop.</summary>
    public void Resume()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh && !throwing) agent.isStopped = false;
    }

    /// <summary>Stands still (the path is kept).</summary>
    public void Stop()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
    }

    /// <summary>At the end of its path (or it cannot walk).</summary>
    public bool Arrived()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return true;
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
    }

    /// <summary>Sets the walking speed (m/s; boosts such as a stim multiply it).</summary>
    public void SetSpeed(float speed)
    {
        if (agent != null && agent.enabled) agent.speed = speed * boost.speed;
    }

    /// <summary>Gives up its cover point (so a squadmate may take it).</summary>
    public void ReleaseCover()
    {
        if (cover != null) TakenCover.Remove(cover);
        cover = null;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // ---- For abilities ----

    /// <summary>
    /// Temporary multipliers an ability puts on an enemy (a commander's aura, a stim shot). 0 in a field
    /// means "no change", so new Boost { speed = 1.4f } only speeds it up.
    /// </summary>
    public struct Boost
    {
        /// <summary>Walking and running speed.</summary>
        public float speed;
        /// <summary>Shot spread (below 1 = more accurate).</summary>
        public float spread;
        /// <summary>Time between attacks (below 1 = fires more often).</summary>
        public float fireInterval;
        /// <summary>Reaction, think and aim delay (below 1 = quicker).</summary>
        public float reaction;
        /// <summary>Damage dealt.</summary>
        public float damage;

        public static Boost None => new Boost { speed = 1f, spread = 1f, fireInterval = 1f, reaction = 1f, damage = 1f };
    }

    /// <summary>Puts (or replaces) one source's multipliers; several sources multiply together.</summary>
    public void SetBoost(object owner, Boost value)
    {
        if (owner == null) return;
        boosts[owner] = value;
        RecalculateBoost();
    }

    public void ClearBoost(object owner)
    {
        if (owner != null && boosts.Remove(owner)) RecalculateBoost();
    }

    /// <summary>All boosts on it now, multiplied.</summary>
    public Boost CurrentBoost => boost;

    private void RecalculateBoost()
    {
        Boost total = Boost.None;
        foreach (Boost b in boosts.Values)
        {
            total.speed *= b.speed > 0f ? b.speed : 1f;
            total.spread *= b.spread > 0f ? b.spread : 1f;
            total.fireInterval *= b.fireInterval > 0f ? b.fireInterval : 1f;
            total.reaction *= b.reaction > 0f ? b.reaction : 1f;
            total.damage *= b.damage > 0f ? b.damage : 1f;
        }
        float before = boost.speed;
        boost = total;
        // Keep the current gait (walk or run), at the new speed.
        if (agent != null && agent.enabled && before > 0f) agent.speed *= boost.speed / before;
    }

    /// <summary>One shot (all its pellets) at the player it sees, or at where it last saw them; uses a round.</summary>
    public void FireOnce(float spreadScale = 1f)
    {
        PlayerMotor target = Target;
        if (target == null || State != EnemyState.Combat || (D.magazine > 0 && magazine <= 0)) return;
        Fire(target, canSee ? FireMode.Aimed : FireMode.Suppressive, spreadScale);
    }

    /// <summary>Holds its next attack back at least this long (an ability's tell plays first).</summary>
    public void DelayAttack(float seconds) => nextAttack = Mathf.Max(nextAttack, Time.time + seconds);

    /// <summary>The player's flashlight is on its face right now.</summary>
    public bool IsLitByFlashlight() => Target != null && LitByFlashlight(Target);

    public PlayerMotor CurrentTarget => Target;
    /// <summary>Where it (or the squad) last saw the player.</summary>
    public Vector3 LastSeenPosition => lastSeen;
    public float LastSeenAt => lastSeenTime;
    /// <summary>The player's body part it can see (where its shots go).</summary>
    public Vector3 AimPoint => aimPoint;
    /// <summary>How long the player's crosshair has been on it (s).</summary>
    public float AimedAtSeconds => aimedSeconds;
    public EnemyBody Body => body;
    public NavMeshAgent Agent => agent;
    public EnemyAbility RunningAbility => ability;
    public EnemyAbility[] Abilities => abilities;
    public bool Throwing => throwing;
    public bool Bashing => bashAt > 0f;
    public LDCoverPoint Cover => cover;
    public int GrenadesLeft { get => grenadesLeft; set => grenadesLeft = Mathf.Max(0, value); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        TakenCover.Clear();
        coverCache.Clear();
        coverCacheTime = float.NegativeInfinity;
        grenadeTemplate = null;
        pathStore = null;
    }
}
