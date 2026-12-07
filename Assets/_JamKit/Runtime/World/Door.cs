using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public enum DoorMotion
{
    [InspectorName("Menteşeli")] Hinged,
    [InspectorName("Sürgülü")] Sliding
}

/// <summary>
/// Hinged or sliding door. Opens with E, by script, or automatically when the player comes near.
/// Can be locked until the player carries an item, or until Unlock() is called by another object.
/// Hinged doors swing away from the player. The moving part carves the NavMesh.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Dünya/Kapı")]
public sealed class Door : MonoBehaviour, IInteractable
{
    [Tooltip("Hareket eden parça (kanat). Menteşeli kapıda kök nesne menteşe noktasında olmalı.")]
    public Transform panel;
    public DoorMotion motion = DoorMotion.Hinged;
    [Range(10f, 180f)] public float openAngle = 95f;
    public Vector3 slideOffset = new Vector3(1.6f, 0f, 0f);
    [Min(0.05f)] public float openSeconds = 0.6f;
    public AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Kilit")]
    [Tooltip("Bu eşya envanterdeyken açılır.")] public ItemDefinition requiredItem;
    [Tooltip("Başta kilitli (Unlock() ile açılır).")] public bool startLocked;
    [Tooltip("Kilitliyken görünen yazı. Boşsa eşyanın adı yazılır.")] public string lockedMessage = "";

    [Header("Davranış")]
    [Tooltip("Oyuncu yaklaşınca kendiliğinden açılır, uzaklaşınca kapanır.")] public bool automatic;
    [Min(0.5f)] public float automaticRange = 2.5f;
    [Tooltip("Etkileşim tuşuyla (F) açılabilir.")] public bool interactable = true;
    [Tooltip("Bir kez açıldıktan sonra kapanmaz.")] public bool stayOpen;

    [Header("Ses")]
    public SoundCue openSound, closeSound, lockedSound;

    public UnityEvent onOpened = new UnityEvent();
    public UnityEvent onClosed = new UnityEvent();
    public UnityEvent onLockedTry = new UnityEvent();

    public bool IsOpen { get; private set; }
    public bool Locked { get; private set; }
    public float HoldSeconds => 0f;

    private Vector3 closedPosition;
    private Quaternion closedRotation;
    private float progress, swingSign = 1f;
    private bool itemUnlocked;

    private void Awake()
    {
        if (panel == null && transform.childCount > 0) panel = transform.GetChild(0);
        if (panel == null) panel = transform;
        closedPosition = panel.localPosition;
        closedRotation = panel.localRotation;
        Locked = startLocked;
        if (panel != transform && panel.GetComponent<NavMeshObstacle>() == null && panel.GetComponentInChildren<Collider>() != null)
        {
            var obstacle = panel.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            Bounds b = BoundsOf(panel);
            obstacle.center = panel.InverseTransformPoint(b.center);
            obstacle.size = Vector3.Scale(b.size, new Vector3(1f / Mathf.Max(0.001f, panel.lossyScale.x),
                1f / Mathf.Max(0.001f, panel.lossyScale.y), 1f / Mathf.Max(0.001f, panel.lossyScale.z)));
        }
    }

    private void Update()
    {
        if (automatic && PlayerMotor.Current != null)
        {
            bool near = Vector3.Distance(PlayerMotor.Current.transform.position, transform.position) <= automaticRange;
            if (near && !IsOpen && CanOpen()) Open();
            else if (!near && IsOpen && !stayOpen) Close();
        }
        float target = IsOpen ? 1f : 0f;
        if (Mathf.Approximately(progress, target)) return;
        progress = Mathf.MoveTowards(progress, target, Time.deltaTime / openSeconds);
        float t = curve.Evaluate(progress);
        if (motion == DoorMotion.Hinged)
            panel.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * swingSign * t, 0f);
        else
            panel.localPosition = closedPosition + slideOffset * t;
    }

    public void Open()
    {
        if (IsOpen) return;
        if (!CanOpen())
        {
            TryLockedFeedback();
            return;
        }
        if (requiredItem != null && !itemUnlocked)
        {
            itemUnlocked = true;
            if (requiredItem.consumeOnUse && PlayerInventory.Current != null) PlayerInventory.Current.Remove(requiredItem);
        }
        if (motion == DoorMotion.Hinged && PlayerMotor.Current != null)
        {
            Vector3 toPlayer = PlayerMotor.Current.transform.position - transform.position;
            swingSign = Vector3.Dot(transform.forward, toPlayer) > 0f ? -1f : 1f;
        }
        IsOpen = true;
        if (openSound != null) AudioService.Play(openSound, transform.position);
        onOpened.Invoke();
    }

    public void Close()
    {
        if (!IsOpen || stayOpen) return;
        IsOpen = false;
        if (closeSound != null) AudioService.Play(closeSound, transform.position);
        onClosed.Invoke();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Unlock() => Locked = false;
    public void Lock() => Locked = true;

    public bool CanOpen()
    {
        if (Locked) return false;
        if (requiredItem == null || itemUnlocked) return true;
        return PlayerInventory.Current != null && PlayerInventory.Current.Has(requiredItem);
    }

    private void TryLockedFeedback()
    {
        if (lockedSound != null) AudioService.Play(lockedSound, transform.position);
        onLockedTry.Invoke();
    }

    public string GetPrompt(Interactor who)
    {
        if (!interactable || (stayOpen && IsOpen)) return "";
        if (!CanOpen())
        {
            if (!string.IsNullOrEmpty(lockedMessage)) return lockedMessage;
            return requiredItem != null ? $"Kilitli: {requiredItem.displayName} gerekli" : "Kilitli";
        }
        return IsOpen ? "Kapıyı kapat" : "Kapıyı aç";
    }

    public bool CanInteract(Interactor who) => interactable && CanOpen();
    public void Interact(Interactor who) => Toggle();
    public void Deny(Interactor who) => TryLockedFeedback();
    public void SetFocused(bool focused) { }

    private static Bounds BoundsOf(Transform t)
    {
        Collider[] colliders = t.GetComponentsInChildren<Collider>();
        Bounds b = colliders[0].bounds;
        foreach (Collider c in colliders) b.Encapsulate(c.bounds);
        return b;
    }
}
