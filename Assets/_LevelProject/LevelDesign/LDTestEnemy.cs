using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A harmless F.E.A.R.-style test enemy for trying out a level: it runs to cover that hides it from the player,
/// peeks and "fires" (a line, no damage), moves when its cover is exposed, and a flanker takes a different angle.
/// Its intent is written above its head.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[AddComponentMenu("Level Design/LD Test Düşmanı")]
public sealed class LDTestEnemy : MonoBehaviour
{
    public enum Durum { Bekliyor, SipereKosuyor, Kusatiyor, Siperde, YerDegistiriyor }

    public const float CrouchHead = 0.8f, StandHead = 1.5f, PeekInterval = 2f, ArriveDistance = 0.4f;

    public static readonly List<LDTestEnemy> All = new List<LDTestEnemy>();
    private static readonly HashSet<LDCoverPoint> Taken = new HashSet<LDCoverPoint>();

    [Tooltip("Kuşatıcı, arkadaşından farklı bir açıdan saklanmayı seçer.")]
    public bool flanker;
    [Tooltip("Boşsa ana kamera (oyuncunun gözü) kullanılır.")]
    public Transform player;

    public Durum State { get; private set; }
    public LDCoverPoint CurrentCover { get; private set; }
    public string Bark { get; private set; } = "";
    public int ShotsFired { get; private set; }
    /// <summary>Whether the bark is still shown above the head.</summary>
    public bool BarkVisible => Time.time < barkUntil;

    private NavMeshAgent agent;
    private LineRenderer shot;
    private float stateTime, nextPeek, barkUntil, shotUntil, retryAt, standUntil;
    private Transform body;

    /// <summary>Creates a red capsule enemy on the NavMesh near the position. The agent sits on the root at the feet;
    /// the capsule body is a child so it can crouch.</summary>
    public static LDTestEnemy Spawn(Vector3 position, bool flanker, Material material, int index)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
        var root = new GameObject($"TestDusmani_{index}{(flanker ? "_Kusatici" : "")}");
        root.transform.position = position;
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Govde";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = Vector3.up;
        if (material != null) body.GetComponent<Renderer>().sharedMaterial = material;
        var navAgent = root.AddComponent<NavMeshAgent>();
        navAgent.radius = 0.4f;
        navAgent.height = 2f;
        navAgent.speed = 3.5f;
        navAgent.angularSpeed = 360f;
        navAgent.acceleration = 12f;
        var enemy = root.AddComponent<LDTestEnemy>();
        enemy.flanker = flanker;
        return enemy;
    }

    public const float CrouchScale = 0.45f, StandUpSeconds = 0.4f;

    private void OnEnable() => All.Add(this);

    private void OnDisable()
    {
        All.Remove(this);
        if (CurrentCover != null) Taken.Remove(CurrentCover);
    }

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        shot = gameObject.AddComponent<LineRenderer>();
        shot.positionCount = 2;
        shot.startWidth = shot.endWidth = 0.04f;
        // MeshRenderer, not Renderer: the LineRenderer added above sits on the root.
        MeshRenderer bodyRenderer = GetComponentInChildren<MeshRenderer>();
        body = bodyRenderer != null ? bodyRenderer.transform : null;
        shot.sharedMaterial = bodyRenderer != null ? bodyRenderer.sharedMaterial : null;
        shot.enabled = false;
        ChooseAndGo();
    }

    private void Update()
    {
        if (player == null && Camera.main != null) player = Camera.main.transform;
        if (player == null || agent == null) return;
        if (!agent.isOnNavMesh)
        {
            // Keep saying why, and keep retrying: the NavMesh may be baked or the entrance moved meanwhile.
            if (Time.time > retryAt) WaitAndRetry(NotOnNavMesh);
            return;
        }
        stateTime += Time.deltaTime;
        if (shot.enabled && Time.time > shotUntil) shot.enabled = false;

        switch (State)
        {
            case Durum.Bekliyor:
                if (Time.time > retryAt) ChooseAndGo();
                break;
            case Durum.SipereKosuyor:
            case Durum.Kusatiyor:
            case Durum.YerDegistiriyor:
                if (!agent.pathPending && agent.remainingDistance <= ArriveDistance)
                {
                    SetState(Durum.Siperde);
                    nextPeek = PeekInterval * 0.75f;
                    Say("Siperdeyim!");
                }
                break;
            case Durum.Siperde:
                FacePlayer();
                if (LDEnemyBrain.ShouldRelocate(IsVisible(CurrentCover), stateTime))
                {
                    Say(IsVisible(CurrentCover) ? "Görüldüm, yer değiştiriyorum!" : "Yer değiştiriyorum!");
                    ChooseAndGo(true);
                }
                else if (stateTime > nextPeek)
                {
                    Peek();
                    nextPeek += PeekInterval;
                }
                break;
        }
        // After the state switch, so the body matches the state in the same frame.
        UpdatePosture();
    }

    private void ChooseAndGo(bool relocating = false)
    {
        if (player == null && Camera.main != null) player = Camera.main.transform;
        if (player == null) { WaitAndRetry("Oyuncuyu bulamıyorum"); return; }
        if (agent == null || !agent.isOnNavMesh) { WaitAndRetry(NotOnNavMesh); return; }

        LDCoverPoint[] points = FindObjectsByType<LDCoverPoint>(FindObjectsSortMode.None);
        var candidates = new List<LDCoverCandidate>(points.Length);
        foreach (LDCoverPoint p in points)
            candidates.Add(new LDCoverCandidate(p.transform.position, p.transform.forward, IsVisible(p), Taken.Contains(p) && p != CurrentCover || p == CurrentCover && relocating));

        Vector3? ally = null;
        if (flanker)
            foreach (LDTestEnemy other in All)
                if (other != this && !other.flanker) { ally = other.CurrentCover != null ? other.CurrentCover.transform.position : other.transform.position; break; }

        int index = LDEnemyBrain.ChooseCover(candidates, transform.position, player.position, ally);
        if (index < 0) { WaitAndRetry("Siper bulamıyorum!"); return; }

        if (CurrentCover != null) Taken.Remove(CurrentCover);
        CurrentCover = points[index];
        Taken.Add(CurrentCover);
        agent.SetDestination(CurrentCover.transform.position);

        bool flanking = ally.HasValue && LDEnemyBrain.AngleAround(player.position, ally.Value, CurrentCover.transform.position) >= LDEnemyBrain.FlankAngle;
        if (flanking) { SetState(Durum.Kusatiyor); Say("Yandan dolanıyorum!"); }
        else if (relocating) SetState(Durum.YerDegistiriyor);
        else { SetState(Durum.SipereKosuyor); Say("Sipere geçiyorum!"); }
    }

    private void WaitAndRetry(string bark)
    {
        SetState(Durum.Bekliyor);
        retryAt = Time.time + 1f;
        Say(bark);
    }

    /// <summary>Can the player see someone hiding at this point (crouched behind low cover, standing behind high)?</summary>
    public bool IsVisible(LDCoverPoint point)
    {
        if (point == null || player == null) return false;
        Vector3 head = point.transform.position + Vector3.up * (point.height == LDCoverHeight.Alcak ? CrouchHead : StandHead);
        return !Blocked(player.position, head);
    }

    public const float LeanDistance = 1.3f;
    private const string NotOnNavMesh = "NavMesh'in üstünde değilim: bake et ya da girişi taşı";

    // Over the top first (low cover), then out of either side (high cover and columns), the way F.E.A.R. enemies peek.
    private void Peek()
    {
        Vector3 up = transform.position + Vector3.up * StandHead;
        Vector3 side = CurrentCover != null ? CurrentCover.transform.right : transform.right;
        foreach (Vector3 offset in new[] { Vector3.zero, side * LeanDistance, -side * LeanDistance })
        {
            Vector3 eye = up + offset;
            if (offset != Vector3.zero && Blocked(up, eye)) continue;   // a wall in the way of leaning out
            if (Blocked(eye, player.position)) continue;
            shot.SetPosition(0, eye);
            shot.SetPosition(1, player.position);
            shot.enabled = true;
            shotUntil = Time.time + 0.12f;
            standUntil = Time.time + StandUpSeconds;
            leanOffset = offset;
            ShotsFired++;
            Say(offset == Vector3.zero ? "Ateş!" : "Yandan ateş!");
            return;
        }
    }

    private Vector3 leanOffset;

    // Line of sight, ignoring triggers, every test enemy and the player (its hierarchy or its character body).
    private bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        foreach (RaycastHit hit in Physics.RaycastAll(from, dir.normalized, dir.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<LDTestEnemy>() != null || hit.collider is CharacterController) continue;
            // The player itself and its body above the camera; not every object sharing the player's scene root.
            if (player != null && (hit.transform.IsChildOf(player) || player.IsChildOf(hit.transform))) continue;
            return true;
        }
        return false;
    }

    private void FacePlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
    }

    // Crouch behind low cover so what you see matches what the logic assumes; stand briefly to fire.
    private void UpdatePosture()
    {
        if (body == null) return;
        bool crouch = State == Durum.Siperde && CurrentCover != null && CurrentCover.height == LDCoverHeight.Alcak && Time.time > standUntil;
        float scale = crouch ? CrouchScale : 1f;
        body.localScale = new Vector3(1f, scale, 1f);
        bool leaning = State == Durum.Siperde && Time.time <= standUntil;
        body.position = transform.position + Vector3.up * scale + (leaning ? leanOffset : Vector3.zero);
    }

    private void SetState(Durum state)
    {
        State = state;
        stateTime = 0f;
        // A lean from the previous cover must not carry over to the next one.
        standUntil = 0f;
        leanOffset = Vector3.zero;
    }

    private void Say(string text)
    {
        Bark = text;
        barkUntil = Time.time + 2f;
    }

    public static string Label(Durum d)
    {
        switch (d)
        {
            case Durum.SipereKosuyor: return "Sipere koşuyor";
            case Durum.Kusatiyor: return "Yandan dolanıyor";
            case Durum.Siperde: return "Siperde";
            case Durum.YerDegistiriyor: return "Yer değiştiriyor";
            default: return "Bekliyor";
        }
    }

    private void OnGUI()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 2.3f);
        if (screen.z <= 0f) return;
        string text = Label(State) + (Time.time < barkUntil ? $"\n\"{Bark}\"" : "");
        var rect = new Rect(screen.x - 90f, Screen.height - screen.y - 40f, 180f, 40f);
        GUI.color = Color.black;
        GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text, Centered);
        GUI.color = flanker ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.3f, 0.3f);
        GUI.Label(rect, text, Centered);
        GUI.color = Color.white;
    }

    private static GUIStyle centered;
    private static GUIStyle Centered => centered ?? (centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
}
