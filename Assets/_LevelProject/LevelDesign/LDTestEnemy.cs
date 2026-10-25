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

    private NavMeshAgent agent;
    private LineRenderer shot;
    private float stateTime, nextPeek, barkUntil, shotUntil, retryAt;

    /// <summary>Creates a red capsule enemy on the NavMesh near the position.</summary>
    public static LDTestEnemy Spawn(Vector3 position, bool flanker, Material material, int index)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) position = hit.position;
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = $"TestDusmani_{index}{(flanker ? "_Kusatici" : "")}";
        body.transform.position = position + Vector3.up;
        if (material != null) body.GetComponent<Renderer>().sharedMaterial = material;
        var navAgent = body.AddComponent<NavMeshAgent>();
        navAgent.radius = 0.4f;
        navAgent.height = 2f;
        navAgent.speed = 3.5f;
        navAgent.angularSpeed = 360f;
        navAgent.acceleration = 12f;
        navAgent.baseOffset = 1f;
        var enemy = body.AddComponent<LDTestEnemy>();
        enemy.flanker = flanker;
        return enemy;
    }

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
        shot.sharedMaterial = GetComponent<Renderer>() != null ? GetComponent<Renderer>().sharedMaterial : null;
        shot.enabled = false;
        ChooseAndGo();
    }

    private void Update()
    {
        if (player == null && Camera.main != null) player = Camera.main.transform;
        if (player == null || agent == null || !agent.isOnNavMesh) return;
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
    }

    private void ChooseAndGo(bool relocating = false)
    {
        if (player == null && Camera.main != null) player = Camera.main.transform;
        if (player == null) { WaitAndRetry("Oyuncuyu bulamıyorum"); return; }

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

    private void Peek()
    {
        Vector3 eye = transform.position + Vector3.up * (StandHead - agent.baseOffset);
        if (Blocked(eye, player.position)) return;
        shot.SetPosition(0, eye);
        shot.SetPosition(1, player.position);
        shot.enabled = true;
        shotUntil = Time.time + 0.12f;
        Say("Ateş!");
    }

    // Line of sight, ignoring triggers, every test enemy and the player (its hierarchy or its character body).
    private bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        foreach (RaycastHit hit in Physics.RaycastAll(from, dir.normalized, dir.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<LDTestEnemy>() != null || hit.collider is CharacterController) continue;
            if (player != null && hit.transform.root == player.root) continue;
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

    private void SetState(Durum state)
    {
        State = state;
        stateTime = 0f;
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
        Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.6f);
        if (screen.z <= 0f) return;
        string text = Label(State) + (Time.time < barkUntil ? $"\n\"{Bark}\"" : "");
        var rect = new Rect(screen.x - 90f, Screen.height - screen.y - 40f, 180f, 40f);
        GUI.color = Color.black;
        GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text, Centered);
        GUI.color = flanker ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.3f, 0.3f);
        GUI.Label(rect, text, Centered);
    }

    private static GUIStyle centered;
    private static GUIStyle Centered => centered ?? (centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
}
