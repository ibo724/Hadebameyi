using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum TriggerFilter
{
    [InspectorName("Oyuncu")] Player,
    [InspectorName("Düşman")] Enemy,
    [InspectorName("Canı olan her şey")] AnyHealth,
    [InspectorName("Fizik nesneleri")] Rigidbodies,
    [InspectorName("Her şey")] Anything
}

/// <summary>
/// Box trigger with UnityEvents: on enter, on exit, after staying N seconds. Base for checkpoint,
/// kill, damage and audio zones. Drawn as a coloured box in the Scene view.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
[AddComponentMenu("Hadebameyi/Hacim/Tetik Hacmi")]
public class TriggerVolume : MonoBehaviour
{
    public TriggerFilter filter = TriggerFilter.Player;
    [Tooltip("Yalnız ilk girişte çalışsın.")] public bool once = true;
    [Min(0f), Tooltip("İçinde bu kadar kalınca onStay çalışır (0 = kullanılmaz).")] public float staySeconds;
    public UnityEvent onEnter = new UnityEvent();
    public UnityEvent onExit = new UnityEvent();
    public UnityEvent onStay = new UnityEvent();

    /// <summary>The root object that entered (player root, enemy root, rigidbody).</summary>
    public event Action<GameObject> Entered;
    public event Action<GameObject> Exited;

    protected readonly HashSet<GameObject> inside = new HashSet<GameObject>();
    private bool fired, stayFired;
    private float enteredAt;

    protected virtual Color GizmoColor => new Color(0.2f, 0.7f, 1f, 0.25f);

    protected virtual void Awake()
    {
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        gameObject.layer = GameLayers.Trigger;
    }

    public GameObject Resolve(Collider other)
    {
        switch (filter)
        {
            case TriggerFilter.Player:
                return other.GetComponentInParent<PlayerMotor>()?.gameObject;
            case TriggerFilter.Enemy:
                return other.gameObject.layer == GameLayers.Enemy || other.transform.root.gameObject.layer == GameLayers.Enemy
                    ? other.GetComponentInParent<Health>()?.gameObject : null;
            case TriggerFilter.AnyHealth:
                return other.GetComponentInParent<Health>()?.gameObject;
            case TriggerFilter.Rigidbodies:
                return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : null;
            default:
                return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.transform.root.gameObject;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject who = Resolve(other);
        if (who == null || !inside.Add(who)) return;
        if (inside.Count == 1) enteredAt = Time.time;
        if (once && fired) return;
        fired = true;
        OnEntered(who);
        Entered?.Invoke(who);
        onEnter.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject who = Resolve(other);
        if (who == null || !inside.Remove(who)) return;
        OnExited(who);
        Exited?.Invoke(who);
        onExit.Invoke();
        if (inside.Count == 0) stayFired = false;
    }

    private readonly List<GameObject> leaving = new List<GameObject>();
    private BoxCollider box;

    /// <summary>
    /// Unity sends no exit when a collider is switched off (teleports, respawns), so anything whose
    /// colliders no longer overlap the box is treated as having left.
    /// </summary>
    private void SweepLeavers()
    {
        if (box == null) box = GetComponent<BoxCollider>();
        leaving.Clear();
        foreach (GameObject who in inside)
            if (who == null || !who.activeInHierarchy || !Overlaps(who)) leaving.Add(who);
        foreach (GameObject who in leaving)
        {
            inside.Remove(who);
            if (who == null) continue;
            OnExited(who);
            Exited?.Invoke(who);
            onExit.Invoke();
        }
        if (leaving.Count > 0 && inside.Count == 0) stayFired = false;
    }

    private bool Overlaps(GameObject who)
    {
        Bounds bounds = box.bounds;
        foreach (Collider c in who.GetComponentsInChildren<Collider>())
            if (c.enabled && !c.isTrigger && bounds.Intersects(c.bounds)) return true;
        return false;
    }

    protected virtual void Update()
    {
        SweepLeavers();
        if (staySeconds > 0f && !stayFired && inside.Count > 0 && Time.time - enteredAt >= staySeconds)
        {
            stayFired = true;
            onStay.Invoke();
        }
    }

    protected virtual void OnEntered(GameObject who) { }
    protected virtual void OnExited(GameObject who) { }

    public bool Contains(GameObject who) => inside.Contains(who);

    /// <summary>A one-shot volume fires again on the next entry (a room that resets after the player dies).</summary>
    public void Rearm()
    {
        fired = false;
        stayFired = false;
    }
    public int Count => inside.Count;

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = GizmoColor;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(GizmoColor.r, GizmoColor.g, GizmoColor.b, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}
