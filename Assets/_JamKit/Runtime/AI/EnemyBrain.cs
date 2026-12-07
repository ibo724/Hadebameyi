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
/// line of sight, hears NoiseSystem sounds, tells nearby allies, takes cover on LD cover points,
/// flanks, respects AttackTokens, and on death tips over and dissolves. Attack style comes from
/// EnemyData (hitscan, melee, explode); stationary enemies act as turrets.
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
    public UnityEvent onDeath = new UnityEvent();

    public static readonly List<EnemyBrain> All = new List<EnemyBrain>();
    private static readonly HashSet<LDCoverPoint> TakenCover = new HashSet<LDCoverPoint>();

    public EnemyState State { get; private set; } = EnemyState.Patrol;
    public Health Health { get; private set; }
    public bool IsFlanker { get; set; }

    private NavMeshAgent agent;
    private EnemyBody body;
    private EnemyData D => data;
    private Vector3 lastSeen, investigatePoint;
    private float lastSeenTime = float.NegativeInfinity, reactUntil, nextAttack, searchUntil, nextPerception, nextRepath;
    private float barkUntil, coverSince, waitUntil, nextBark;
    private bool canSee;
    private int patrolIndex, patrolDirection = 1;
    private LDCoverPoint cover;
    private LineRenderer tracer;
    private float tracerUntil;
    private Coroutine burstRoutine;
    private readonly RaycastHit[] hits = new RaycastHit[12];
    private static MaterialPropertyBlock blockStore;
    // Created on first use: Unity forbids creating it during type initialisation of a MonoBehaviour.
    private static MaterialPropertyBlock block => blockStore ?? (blockStore = new MaterialPropertyBlock());

    private void Awake()
    {
        Health = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();
        body = GetComponent<EnemyBody>();
        if (data == null) data = ScriptableObject.CreateInstance<EnemyData>();
        Health.maximum = D.maxHealth;
        Health.Restore();
        if (eye == null) eye = transform;
        if (muzzle == null) muzzle = eye;
        if (agent != null)
        {
            agent.speed = D.walkSpeed;
            agent.angularSpeed = 540f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.3f;
            if (D.stationary) agent.enabled = false;
        }
        tracer = new GameObject("Iz").AddComponent<LineRenderer>();
        tracer.transform.SetParent(transform, false);
        tracer.positionCount = 2;
        tracer.widthMultiplier = 0.025f;
        tracer.material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        tracer.material.SetColor("_BaseColor", new Color(1f, 0.45f, 0.3f));
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.enabled = false;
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
    }

    private void Update()
    {
        if (State == EnemyState.Dead) return;
        if (D.passive)
        {
            UpdateBody();
            return;
        }
        if (Time.time >= nextPerception)
        {
            nextPerception = Time.time + 0.1f;
            Perceive();
        }
        if (body != null && body.Staggered) Stop(); // a staggered body cannot move or shoot
        else
            switch (State)
            {
                case EnemyState.Patrol: Patrol(); break;
                case EnemyState.Investigate: Investigate(); break;
                case EnemyState.Alert: AlertTick(); break;
                case EnemyState.Combat: Combat(); break;
                case EnemyState.Search: Search(); break;
            }
        UpdateBody();
        if (barkLabel != null)
        {
            barkLabel.gameObject.SetActive(Time.time < barkUntil);
            Camera cam = Camera.main;
            if (cam != null) barkLabel.transform.rotation = Quaternion.LookRotation(barkLabel.transform.position - cam.transform.position);
        }
        if (tracer.enabled && Time.time > tracerUntil) tracer.enabled = false;
    }

    // ---- Perception ----

    private PlayerMotor Target => PlayerMotor.Current;

    private void Perceive()
    {
        PlayerMotor target = Target;
        Health targetHealth = target != null ? target.GetComponent<Health>() : null;
        canSee = target != null && targetHealth != null && targetHealth.Alive && CanSee(target);
        if (!canSee) return;
        lastSeen = target.transform.position;
        lastSeenTime = Time.time;
        if (State == EnemyState.Patrol || State == EnemyState.Investigate || State == EnemyState.Search)
        {
            BecomeAlert(true);
            ShareAlert();
        }
    }

    public bool CanSee(PlayerMotor target)
    {
        Vector3 from = eye.position;
        Vector3 to = target.EyePosition - Vector3.up * 0.3f;
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance > D.sightRange) return false;
        bool engaged = State == EnemyState.Combat || State == EnemyState.Alert;
        if (!engaged && Vector3.Angle(Flat(transform.forward), Flat(delta)) > D.fieldOfView * 0.5f) return false;
        return Clear(from, to, target.transform);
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
        if (State == EnemyState.Dead || State == EnemyState.Combat || State == EnemyState.Alert || D.hearing <= 0f) return;
        if (source != null && source.transform.IsChildOf(transform)) return;
        if (Vector3.Distance(position, transform.position) > radius * D.hearing) return;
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
        if (info.Source != null)
        {
            lastSeen = info.Source.transform.position;
            lastSeenTime = Time.time;
        }
        if (State != EnemyState.Combat) BecomeAlert(false);
    }

    private void BecomeAlert(bool sawTarget)
    {
        if (State == EnemyState.Alert || State == EnemyState.Combat) return;
        State = EnemyState.Alert;
        reactUntil = Time.time + (sawTarget ? D.reaction : D.reaction * 0.5f);
        AudioService.Play(D.alertSound, transform.position);
        Bark(sawTarget ? D.barkSpotted : D.barkHurt, 0f);
        Stop();
    }

    private void ShareAlert()
    {
        foreach (EnemyBrain other in All)
        {
            if (other == this || other.State == EnemyState.Dead || other.State == EnemyState.Combat) continue;
            if (Vector3.Distance(other.transform.position, transform.position) > D.alertShareRadius) continue;
            other.lastSeen = lastSeen;
            other.lastSeenTime = Time.time;
            other.BecomeAlert(false);
        }
    }

    /// <summary>Starts fighting at once, knowing roughly where the target is (spawned waves, alarms).</summary>
    public void Engage(Vector3 knownPosition)
    {
        if (State == EnemyState.Dead) return;
        lastSeen = knownPosition;
        lastSeenTime = Time.time;
        BecomeAlert(false);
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
        if (Time.time >= reactUntil)
        {
            State = EnemyState.Combat;
            nextAttack = Time.time + 0.15f;
            IsFlanker = D.canFlank && CountAllies() % 2 == 1;
            if (IsFlanker) Bark(D.barkFlank, 0f);
        }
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
        if (canSee) Face(target.transform.position, 540f);
        bool lostTooLong = Time.time - lastSeenTime > 1.2f;

        switch (D.attack)
        {
            case EnemyAttack.Melee:
                SetSpeed(D.runSpeed);
                if (distance > D.meleeRange * 0.8f) MoveTo(canSee ? target.transform.position : lastSeen, 0.15f);
                else Stop();
                if (distance <= D.meleeRange && canSee && Time.time >= nextAttack)
                {
                    nextAttack = Time.time + D.attackInterval;
                    if (body != null) body.PlayAttack();
                    AudioService.Play(D.attackSound, transform.position);
                    Damage.Apply(target.GetComponent<CharacterController>(), new DamageInfo(D.damage, DamageType.Melee, gameObject,
                        target.EyePosition, (target.transform.position - transform.position).normalized, 4f));
                    CameraShake.Add(0.35f);
                }
                break;
            case EnemyAttack.Explode:
                SetSpeed(D.runSpeed);
                MoveTo(canSee ? target.transform.position : lastSeen, 0.15f);
                if (distance <= 2f) Health.Kill(gameObject);
                break;
            default:
                if (!D.stationary) Position(target, distance, canSee);
                if (canSee && distance <= D.attackRange && Time.time >= nextAttack && burstRoutine == null
                    && AttackTokens.Request(this, D.attackInterval + D.burst * D.burstInterval))
                {
                    nextAttack = Time.time + D.attackInterval + D.burst * D.burstInterval;
                    burstRoutine = StartCoroutine(Burst());
                }
                break;
        }
        if (lostTooLong && !canSee)
        {
            if (D.stationary) { if (Time.time - lastSeenTime > D.searchSeconds) GoSearch(); }
            else if (Arrived() || D.attack != EnemyAttack.Hitscan) { MoveTo(lastSeen); if (Arrived() && Time.time - lastSeenTime > 3f) GoSearch(); }
        }
    }

    /// <summary>Hitscan positioning: cover first (with flank bias), otherwise keep the preferred range.</summary>
    private void Position(PlayerMotor target, float distance, bool seen)
    {
        if (D.useCover)
        {
            bool exposed = cover != null && seen && Exposed(cover, target);
            if (cover == null || LDEnemyBrain.ShouldRelocate(exposed, Time.time - coverSince))
            {
                LDCoverPoint next = ChooseCover(target);
                if (next != null && next != cover)
                {
                    ReleaseCover();
                    cover = next;
                    TakenCover.Add(cover);
                    coverSince = Time.time;
                    SetSpeed(D.runSpeed);
                    MoveTo(cover.transform.position, 0.25f, true);
                    if (Time.time > nextBark) Bark(exposed ? "Görüldüm, yer değiştiriyorum!" : D.barkCover, 0f);
                    return;
                }
            }
            if (cover != null)
            {
                // Re-issue the cover destination if something else (a throttled call) replaced it.
                if (agent != null && agent.enabled && agent.isOnNavMesh && (Flat(agent.destination - cover.transform.position)).sqrMagnitude > 0.36f)
                    MoveTo(cover.transform.position);
                return;
            }
        }
        SetSpeed(D.walkSpeed);
        if (!seen) { MoveTo(lastSeen); return; }
        if (distance > D.preferredRange + 1.5f) MoveTo(target.transform.position, 0.3f);
        else if (distance < D.minRange)
        {
            Vector3 away = transform.position + (transform.position - target.transform.position).normalized * 3f;
            MoveTo(away);
        }
        else if (Arrived())
        {
            Vector3 side = Vector3.Cross(Vector3.up, target.transform.position - transform.position).normalized;
            MoveTo(transform.position + side * Random.Range(-2.5f, 2.5f));
        }
    }

    private LDCoverPoint ChooseCover(PlayerMotor target)
    {
        var candidates = new List<LDCoverCandidate>();
        var points = new List<LDCoverPoint>();
        Vector3 player = target.transform.position;
        foreach (LDCoverPoint p in FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(p.transform.position, transform.position) > D.coverSearchRadius) continue;
            bool occupied = TakenCover.Contains(p) && p != cover;
            candidates.Add(new LDCoverCandidate(p.transform.position, p.transform.forward, Exposed(p, target), occupied));
            points.Add(p);
        }
        Vector3? ally = null;
        if (IsFlanker)
            foreach (EnemyBrain other in All)
                if (other != this && other.State == EnemyState.Combat) { ally = other.transform.position; break; }
        int index = LDEnemyBrain.ChooseCover(candidates, transform.position, player, ally);
        return index >= 0 ? points[index] : null;
    }

    private bool Exposed(LDCoverPoint point, PlayerMotor target)
    {
        float head = point.height == LDCoverHeight.Alcak ? 0.8f : 1.5f;
        Vector3 at = point.transform.position + Vector3.up * head;
        return !Physics.Linecast(target.EyePosition, at, GameLayers.SightMask, QueryTriggerInteraction.Ignore);
    }

    private IEnumerator Burst()
    {
        // Behind low cover the body first rises to shoot over it.
        for (float waited = 0f; body != null && body.CrouchBlend > 0.3f && waited < 0.6f; waited += Time.deltaTime)
            yield return null;
        for (int i = 0; i < D.burst; i++)
        {
            PlayerMotor target = Target;
            if (target == null || State != EnemyState.Combat || !canSee || (body != null && body.Staggered)) break;
            FireAt(target);
            yield return new WaitForSeconds(D.burstInterval);
        }
        burstRoutine = null;
    }

    private void FireAt(PlayerMotor target)
    {
        Vector3 from = muzzle.position;
        Vector3 aim = target.EyePosition - Vector3.up * 0.45f;
        Vector3 direction = PlayerWeapons.SpreadDirection((aim - from).normalized, Vector3.up,
            Vector3.Cross(Vector3.up, aim - from).normalized, D.spread, Random.value, Random.value);
        AudioService.Play(D.attackSound, from);
        if (body != null) body.OnFire();
        Vector3 end = from + direction * D.attackRange * 1.5f;
        int count = Physics.RaycastNonAlloc(from, direction, hits, D.attackRange * 1.5f, GameLayers.ShotMask | GameLayers.Bit(GameLayers.Player), QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        RaycastHit best = default;
        for (int i = 0; i < count; i++)
            if (!hits[i].transform.IsChildOf(transform) && hits[i].distance < nearest) { nearest = hits[i].distance; best = hits[i]; }
        if (nearest < float.MaxValue)
        {
            end = best.point;
            float applied = Damage.Apply(best.collider, new DamageInfo(D.damage, DamageType.Bullet, gameObject, best.point, direction, 1f));
            if (applied <= 0f) ImpactEffects.Hit(best, false);
        }
        tracer.SetPosition(0, from);
        tracer.SetPosition(1, end);
        tracer.enabled = true;
        tracerUntil = Time.time + 0.05f;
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
            Vector3 random = lastSeen + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
            if (NavMesh.SamplePosition(random, out NavMeshHit hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position);
        }
        if (D.stationary) visual.Rotate(0f, 40f * Time.deltaTime, 0f);
    }

    private void GoSearch()
    {
        State = EnemyState.Search;
        searchUntil = Time.time + D.searchSeconds;
        ReleaseCover();
        AttackTokens.Release(this);
        Bark(D.barkLost, 0f);
        MoveTo(lastSeen);
    }

    // ---- Death ----

    private void OnDied(DamageInfo info)
    {
        State = EnemyState.Dead;
        All.Remove(this);
        ReleaseCover();
        AttackTokens.Release(this);
        if (burstRoutine != null) StopCoroutine(burstRoutine);
        if (agent != null && agent.enabled) agent.enabled = false;
        if (body == null)
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        AudioService.Play(D.deathSound, transform.position);
        if (barkLabel != null) barkLabel.gameObject.SetActive(false);
        if (D.attack == EnemyAttack.Explode)
        {
            Damage.Radial(transform.position + Vector3.up, D.explodeRadius, D.damage, DamageType.Explosion, gameObject, 10f);
            Vfx.Play(VfxKind.Explosion, transform.position + Vector3.up * 0.6f, Vector3.up, 1.2f);
            Decals.Spawn(DecalKind.Scorch, transform.position + Vector3.up * 0.1f, Vector3.up, 3f, 30f);
            CameraShake.Add(0.6f);
            NoiseSystem.Emit(transform.position, 30f, gameObject);
        }
        if (dropOnDeath != null) Instantiate(dropOnDeath, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        onDeath.Invoke();
        if (body != null) body.Die(info); // ragdoll corpse instead of tipping over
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

    /// <summary>Tells the body where to look and whether to stay down behind low cover.</summary>
    private void UpdateBody()
    {
        if (body == null) return;
        PlayerMotor target = Target;
        bool fighting = State == EnemyState.Combat || State == EnemyState.Alert;
        body.Aiming = fighting && D.attack == EnemyAttack.Hitscan;
        if (target != null) body.AimPoint = canSee ? target.EyePosition - Vector3.up * 0.4f : lastSeen + Vector3.up * 1.2f;
        bool atLowCover = cover != null && cover.height == LDCoverHeight.Alcak && Arrived()
            && Flat(transform.position - cover.transform.position).sqrMagnitude < 0.5f;
        body.Crouch = atLowCover && burstRoutine == null ? 1f : 0f;
    }

    private void Bark(string text, float minGap)
    {
        if (barkLabel == null || string.IsNullOrEmpty(text) || Time.time < nextBark - 1f + minGap) return;
        barkLabel.text = text;
        barkUntil = Time.time + 1.6f;
        nextBark = Time.time + 2.5f;
    }

    private void FlashBody(float amount)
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

    private int CountAllies()
    {
        int n = 0;
        foreach (EnemyBrain e in All) if (e != this && e.State == EnemyState.Combat) n++;
        return n;
    }

    private void Face(Vector3 point, float degreesPerSecond)
    {
        Vector3 d = Flat(point - transform.position);
        if (d.sqrMagnitude < 0.01f) return;
        Transform turner = D.stationary && visual != null ? visual : transform;
        turner.rotation = Quaternion.RotateTowards(turner.rotation, Quaternion.LookRotation(d), degreesPerSecond * Time.deltaTime);
    }

    private void MoveTo(Vector3 point, float minInterval = 0.25f, bool force = false)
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

    private void Stop()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
    }

    private bool Arrived()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return true;
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
    }

    private void SetSpeed(float speed)
    {
        if (agent != null && agent.enabled) agent.speed = speed;
    }

    private void ReleaseCover()
    {
        if (cover != null) TakenCover.Remove(cover);
        cover = null;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
        TakenCover.Clear();
    }
}
