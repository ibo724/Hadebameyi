using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum EncounterStart
{
    [InspectorName("Tetik hacmine girince")] OnTrigger,
    [InspectorName("Oyun başlayınca")] OnStart,
    [InspectorName("Elle (StartEncounter)")] Manual
}

/// <summary>
/// Spawns enemies in waves at spawn points (children, or LD 'Düşman girişi' markers inside the
/// radius), out of the player's sight when possible, and reports when everything is dead.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Çatışma Dalgaları")]
public sealed class Encounter : MonoBehaviour
{
    [Serializable]
    public sealed class Wave
    {
        public EnemyBrain prefab;
        [Min(1)] public int count = 2;
        [Min(0f), Tooltip("Dalgadan önce bekleme (sn).")] public float delay = 1f;
        [Tooltip("Bu dalga ölmeden sonraki başlamasın.")] public bool waitForClear = true;
    }

    public EncounterStart start = EncounterStart.OnTrigger;
    public TriggerVolume trigger;
    [Tooltip("Doğma noktaları. Boşsa çocuk nesneler, onlar da yoksa yarıçap içindeki LD 'Düşman girişi' işaretleri.")]
    public Transform[] spawnPoints = new Transform[0];
    [Min(1f)] public float markerRadius = 30f;
    public Wave[] waves = new Wave[0];
    [Min(0.05f)] public float spawnInterval = 0.5f;
    [Tooltip("Oyuncunun gördüğü noktalarda doğurma (mümkünse).")] public bool avoidPlayerView = true;
    [Tooltip("Doğan düşmanlar oyuncunun yerini bilerek gelsin.")] public bool engageOnSpawn = true;
    [Tooltip("Hepsi ölünce bekleyip baştan başlasın (atış talimi, sonsuz dalga).")] public bool loop;
    [Min(0f)] public float loopDelay = 3f;
    [Tooltip("Oyuncu ölünce bu çatışma baştan kurulur: kalan düşmanlar kaybolur, tetiğe yeniden girince dalgalar baştan başlar (kontrol noktalı level'ler için, Doom gibi).")]
    public bool resetOnPlayerDeath;
    public GameSignal clearedSignal;
    public UnityEvent onStarted = new UnityEvent();
    public UnityEvent onCleared = new UnityEvent();

    public bool Started { get; private set; }
    public bool Cleared { get; private set; }
    public int Alive => alive.Count;

    private readonly List<EnemyBrain> alive = new List<EnemyBrain>();
    private int nextPoint;
    private Health playerHealth;
    private bool playerWasAlive = true;
    private float resetAt;

    /// <summary>The player died mid-fight: the reset waits under the death flash, then the room is as before the fight.</summary>
    private void Update()
    {
        if (!resetOnPlayerDeath) return;
        PlayerMotor player = PlayerMotor.Current;
        if (player == null) return;
        if (playerHealth == null || playerHealth.gameObject != player.gameObject) playerHealth = player.GetComponent<Health>();
        bool playerAlive = playerHealth != null && playerHealth.Alive;
        if (playerWasAlive && !playerAlive && Started && !Cleared) resetAt = Time.time + 0.8f;
        playerWasAlive = playerAlive;
        if (resetAt > 0f && Time.time >= resetAt)
        {
            resetAt = 0f;
            ResetForRetry();
        }
    }

    /// <summary>
    /// Takes the fight back to before it started: its living enemies vanish, its waves stop, its trigger
    /// re-arms (an Oyun başlayınca fight starts again at once). Kills that are already corpses stay corpses.
    /// </summary>
    public void ResetForRetry()
    {
        if (Cleared) return;
        StopAllCoroutines();
        foreach (EnemyBrain e in alive) if (e != null) Destroy(e.gameObject);
        alive.Clear();
        Started = Cleared = false;
        nextPoint = 0;
        if (trigger != null) trigger.Rearm();
        if (start == EncounterStart.OnStart) StartEncounter();
    }

    private void OnEnable()
    {
        if (trigger != null) trigger.Entered += OnTriggered;
    }

    private void OnDisable()
    {
        if (trigger != null) trigger.Entered -= OnTriggered;
    }

    private void Start()
    {
        if (start == EncounterStart.OnStart) StartEncounter();
    }

    private void OnTriggered(GameObject who)
    {
        if (start == EncounterStart.OnTrigger && who.GetComponent<PlayerMotor>() != null) StartEncounter();
    }

    /// <summary>Runs it again once its last run is cleared (a spawn button in a test arena); ignored while its enemies still live.</summary>
    public void Restart()
    {
        if (Started && !Cleared) return;
        Started = Cleared = false;
        StartEncounter();
    }

    public void StartEncounter()
    {
        if (Started) return;
        Started = true;
        onStarted.Invoke();
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        List<Transform> points = Points();
        foreach (Wave wave in waves)
        {
            if (wave.delay > 0f) yield return new WaitForSeconds(wave.delay);
            for (int i = 0; i < wave.count && wave.prefab != null; i++)
            {
                Spawn(wave.prefab, points);
                yield return new WaitForSeconds(spawnInterval);
            }
            if (wave.waitForClear) yield return new WaitUntil(() => { Prune(); return alive.Count == 0; });
        }
        yield return new WaitUntil(() => { Prune(); return alive.Count == 0; });
        Cleared = true;
        if (clearedSignal != null) clearedSignal.Raise();
        onCleared.Invoke();
        if (!loop) yield break;
        yield return new WaitForSeconds(loopDelay);
        Started = Cleared = false;
        StartEncounter();
    }

    private void Spawn(EnemyBrain prefab, List<Transform> points)
    {
        Transform point = points.Count > 0 ? PickPoint(points) : transform;
        EnemyBrain enemy = Instantiate(prefab, point.position, point.rotation);
        alive.Add(enemy);
        if (engageOnSpawn && PlayerMotor.Current != null) enemy.Engage(PlayerMotor.Current.transform.position);
    }

    private Transform PickPoint(List<Transform> points)
    {
        PlayerMotor player = PlayerMotor.Current;
        for (int tries = 0; tries < points.Count; tries++)
        {
            Transform p = points[nextPoint++ % points.Count];
            if (!avoidPlayerView || player == null || !Visible(player, p.position)) return p;
        }
        return points[nextPoint++ % points.Count];
    }

    public static bool Visible(PlayerMotor player, Vector3 point)
    {
        Camera cam = player.ViewCamera;
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(point + Vector3.up);
        if (v.z <= 0f || v.x < -0.05f || v.x > 1.05f || v.y < -0.05f || v.y > 1.05f) return false;
        return !Physics.Linecast(player.EyePosition, point + Vector3.up, GameLayers.SightMask, QueryTriggerInteraction.Ignore);
    }

    private List<Transform> Points()
    {
        var list = new List<Transform>();
        foreach (Transform t in spawnPoints) if (t != null) list.Add(t);
        if (list.Count == 0) foreach (Transform child in transform) list.Add(child);
        if (list.Count == 0)
            foreach (LDRole role in FindObjectsByType<LDRole>(FindObjectsSortMode.None))
                if (role.role == LDRoleType.DusmanGirisi && Vector3.Distance(role.transform.position, transform.position) <= markerRadius)
                    list.Add(role.transform);
        return list;
    }

    private void Prune() => alive.RemoveAll(e => e == null || !e.gameObject.activeInHierarchy || e.State == EnemyState.Dead);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.25f, 0.2f, 0.9f);
        foreach (Transform t in spawnPoints) if (t != null) Gizmos.DrawWireSphere(t.position + Vector3.up, 0.4f);
        foreach (Transform child in transform) Gizmos.DrawWireSphere(child.position + Vector3.up, 0.4f);
    }
}
