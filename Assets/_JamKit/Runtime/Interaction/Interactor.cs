using System;
using UnityEngine;

/// <summary>
/// Looks through the player camera, finds the IInteractable in front and handles tap and
/// hold. The HUD reads Prompt, Available and HoldProgress.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Etkileşim/Etkileşimci (oyuncu)")]
public sealed class Interactor : MonoBehaviour
{
    [Min(0.5f), Tooltip("Erişim mesafesi (m).")] public float range = 2.5f;
    [Range(0f, 0.4f), Tooltip("Bakış ışınının kalınlığı (m). Küçük nesneleri yakalamayı kolaylaştırır.")] public float radius = 0.08f;
    [Tooltip("Boşsa oyuncunun kamerası kullanılır.")] public Transform eye;

    public static Interactor Current { get; private set; }

    public IInteractable Target { get; private set; }
    public string Prompt { get; private set; } = "";
    public bool Available { get; private set; }
    /// <summary>0..1 while holding on a hold-type interactable.</summary>
    public float HoldProgress { get; private set; }

    public event Action<IInteractable> TargetChanged;
    public event Action<IInteractable> Interacted;

    private float held;
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private Carrier carrier;
    private bool carrierChecked;

    private void OnEnable() { Current = this; }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        SetTarget(null);
    }

    private void Update()
    {
        if (!carrierChecked)
        {
            carrier = GetComponent<Carrier>();
            carrierChecked = true;
        }
        // While carrying, E belongs to the carried object: drop it or place it into a socket.
        if (carrier != null && carrier.Holding != null)
        {
            SetTarget(null);
            Prompt = GameInput.GameplayEnabled ? carrier.Prompt : "";
            Available = true;
            HoldProgress = held = 0f;
            if (GameInput.InteractPressed) carrier.Release();
            return;
        }

        Transform from = Eye;
        SetTarget(from != null && GameInput.GameplayEnabled ? Probe(from.position, from.forward) : null);
        if (Target == null)
        {
            Prompt = "";
            Available = false;
            HoldProgress = held = 0f;
            return;
        }

        Prompt = Target.GetPrompt(this);
        Available = Target.CanInteract(this);
        if (string.IsNullOrEmpty(Prompt))
        {
            HoldProgress = held = 0f;
            return;
        }

        if (!Available)
        {
            if (GameInput.InteractPressed) Target.Deny(this);
            HoldProgress = held = 0f;
            return;
        }

        if (Target.HoldSeconds <= 0f)
        {
            if (GameInput.InteractPressed) Use();
            return;
        }

        if (GameInput.InteractHeld)
        {
            held += Time.deltaTime;
            HoldProgress = Mathf.Clamp01(held / Target.HoldSeconds);
            if (held >= Target.HoldSeconds) Use();
        }
        else
        {
            held = 0f;
            HoldProgress = 0f;
        }
    }

    private void Use()
    {
        IInteractable target = Target;
        held = 0f;
        HoldProgress = 0f;
        target.Interact(this);
        Interacted?.Invoke(target);
    }

    private Transform Eye
    {
        get
        {
            if (eye != null) return eye;
            var motor = GetComponentInParent<PlayerMotor>();
            if (motor != null && motor.ViewCamera != null) eye = motor.ViewCamera.transform;
            return eye;
        }
    }

    /// <summary>Nearest IInteractable along the ray; solid geometry in front blocks it.</summary>
    public IInteractable Probe(Vector3 origin, Vector3 direction)
    {
        int count = Physics.SphereCastNonAlloc(origin, radius, direction, hits, range, GameLayers.InteractMask,
            QueryTriggerInteraction.Collide);
        float best = float.MaxValue;
        IInteractable found = null;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.distance >= best || hit.transform.IsChildOf(transform.root)) continue;
            IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
            if (candidate == null && hit.collider.isTrigger) continue;
            best = hit.distance;
            found = candidate;
        }
        return found;
    }

    private void SetTarget(IInteractable next)
    {
        if (ReferenceEquals(next, Target)) return;
        if (Target is UnityEngine.Object old && old != null) Target.SetFocused(false);
        Target = next;
        held = 0f;
        HoldProgress = 0f;
        if (Target != null) Target.SetFocused(true);
        TargetChanged?.Invoke(Target);
    }
}
