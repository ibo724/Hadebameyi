using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A place a Carryable fits into: a battery slot, a statue pedestal, a fuse box. The right object
/// (matching key) snaps in when the player places it with E or when it is dropped or thrown close
/// enough. Fires onFilled / onEmptied and an optional signal; wire them to a Counter or Logic Gate
/// for "fill all slots" puzzles.
/// </summary>
[AddComponentMenu("Hadebameyi/Dünya/Yuva")]
public sealed class Socket : MonoBehaviour
{
    [Tooltip("Kabul edilen Taşınabilir adı (Taşınabilir'deki 'key'). Boş = her şeyi kabul eder.")] public string acceptKey = "";
    [Tooltip("Nesnenin pivotunun oturacağı nokta; boşsa bu nesne.")] public Transform attach;
    [Min(0.1f), Tooltip("Bu yakınlıkta bırakılan ya da gelen nesne yerine oturur (m).")] public float radius = 0.5f;
    [Tooltip("Yerleşen nesne bir daha alınamaz.")] public bool lockContents;
    [Tooltip("Nesnenin dönüşünü de noktaya hizala.")] public bool alignRotation = true;
    public SoundCue insertSound, removeSound;
    [Tooltip("Dolunca bu sinyal verilir (isteğe bağlı).")] public GameSignal filledSignal;
    public UnityEvent onFilled = new UnityEvent();
    public UnityEvent onEmptied = new UnityEvent();

    public static readonly List<Socket> All = new List<Socket>();

    public Carryable Contents { get; private set; }
    public bool Filled => Contents != null;
    public Transform Point => attach != null ? attach : transform;

    private float snapT = 1f;
    private Vector3 snapFrom;
    private Quaternion snapFromRotation;

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public bool Accepts(Carryable c) =>
        c != null && !Filled && (string.IsNullOrEmpty(acceptKey) || string.Equals(acceptKey.Trim(), c.key.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The nearest empty socket within its radius plus 'reach' of a point. A socket that accepts the
    /// object wins over a closer one that does not (so the prompt can still say "does not fit").
    /// </summary>
    public static Socket Nearest(Carryable c, Vector3 point, float reach)
    {
        Socket best = null;
        float bestDistance = float.MaxValue;
        bool bestAccepts = false;
        foreach (Socket s in All)
        {
            if (s == null || s.Filled) continue;
            float d = Vector3.Distance(point, s.Point.position);
            if (d > s.radius + reach) continue;
            bool accepts = s.Accepts(c);
            if ((accepts && !bestAccepts) || (accepts == bestAccepts && d < bestDistance))
            {
                best = s;
                bestDistance = d;
                bestAccepts = accepts;
            }
        }
        return best;
    }

    public void Insert(Carryable c)
    {
        if (!Accepts(c)) return;
        if (c.Held) c.HeldBy.ForceDrop();
        Contents = c;
        c.Socket = this;
        c.Body.linearVelocity = Vector3.zero;
        c.Body.angularVelocity = Vector3.zero;
        c.Body.isKinematic = true;
        snapFrom = c.transform.position;
        snapFromRotation = c.transform.rotation;
        snapT = 0f;
        if (insertSound != null) AudioService.Play(insertSound, Point.position);
        onFilled.Invoke();
        if (filledSignal != null) filledSignal.Raise();
    }

    /// <summary>Takes the object out (the carrier calls this when the player picks it up again).</summary>
    public void Remove(Carryable c)
    {
        if (c == null || Contents != c) return;
        Contents = null;
        c.Socket = null;
        c.Body.isKinematic = false;
        snapT = 1f;
        if (removeSound != null) AudioService.Play(removeSound, Point.position);
        onEmptied.Invoke();
    }

    private void Update()
    {
        if (Contents == null || snapT >= 1f) return;
        snapT = Mathf.Min(1f, snapT + Time.deltaTime / 0.15f);
        float t = Ease.OutCubic(snapT);
        Contents.transform.position = Vector3.Lerp(snapFrom, Point.position, t);
        if (alignRotation) Contents.transform.rotation = Quaternion.Slerp(snapFromRotation, Point.rotation, t);
    }

    private void FixedUpdate()
    {
        if (Filled) return;
        // Loose objects that land close enough (dropped, thrown, rolled) snap in by themselves.
        Vector3 p = Point.position;
        foreach (Carryable c in Carryable.All)
        {
            if (c == null || c.Held || c.Socket != null || !Accepts(c)) continue;
            if ((c.Body.worldCenterOfMass - p).sqrMagnitude <= radius * radius)
            {
                Insert(c);
                break;
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Filled ? new Color(0.3f, 0.9f, 0.4f, 0.8f) : new Color(1f, 0.8f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(Point.position, radius);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => All.Clear();
}
