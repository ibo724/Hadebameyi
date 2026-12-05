using UnityEngine;
using UnityEngine.Events;

public enum PickupKind
{
    [InspectorName("Eşya (anahtar, parça)")] Item,
    [InspectorName("Can")] Health,
    [InspectorName("Yalnız olay")] EventOnly
}

/// <summary>
/// Something to pick up: by touch or by looking at it and pressing E. Gives an item or health,
/// refuses when the player is already full, bobs and spins, plays a sound and shows a toast.
/// Weapons and ammo extend this through the onCollected event.
/// </summary>
[AddComponentMenu("Hadebameyi/Eşya/Toplanabilir")]
public sealed class Pickup : MonoBehaviour, IInteractable
{
    public PickupKind kind = PickupKind.Item;
    public ItemDefinition item;
    [Min(1)] public int amount = 1;
    [Tooltip("Can paketi miktarı.")] public float healAmount = 35f;
    [Tooltip("Açık: üstünden geçince alınır. Kapalı: bakıp E'ye basınca.")] public bool collectOnTouch = true;
    [Tooltip("Bu kadar saniye sonra yeniden çıkar (0 = bir kez).")] public float respawnSeconds;
    [Tooltip("Hareketli görsel (boşsa ilk çocuk).")] public Transform visual;
    public SoundCue sound;
    public UnityEvent onCollected = new UnityEvent();

    private Vector3 visualHome;
    private float hiddenUntil = -1f;
    private Collider[] colliders;
    private Renderer[] renderers;

    public float HoldSeconds => 0f;

    private void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) visualHome = visual.localPosition;
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        if (collectOnTouch)
            foreach (Collider c in colliders) c.isTrigger = true;
    }

    private void Update()
    {
        if (hiddenUntil > 0f && Time.time >= hiddenUntil) SetVisible(true);
        if (visual == null) return;
        visual.localPosition = visualHome + Vector3.up * (Mathf.Sin(Time.time * 2.2f) * 0.06f);
        visual.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerEnter(Collider other) => TouchedBy(other);
    private void OnTriggerStay(Collider other) => TouchedBy(other);

    private void TouchedBy(Collider other)
    {
        if (!collectOnTouch || hiddenUntil > 0f) return;
        PlayerMotor player = other.GetComponentInParent<PlayerMotor>();
        if (player != null) TryCollect(player.gameObject);
    }

    public bool TryCollect(GameObject collector)
    {
        if (!isActiveAndEnabled || hiddenUntil > 0f) return false;
        switch (kind)
        {
            case PickupKind.Health:
                var health = collector.GetComponent<Health>();
                if (health == null || !health.Heal(healAmount)) return false;
                HudController.Toast($"+{Mathf.RoundToInt(healAmount)} CAN", 1.5f);
                break;
            case PickupKind.Item:
                var inventory = collector.GetComponent<PlayerInventory>();
                if (inventory == null || item == null) return false;
                inventory.Add(item, amount);
                HudController.Toast(amount > 1 ? $"+{amount} {item.displayName}" : $"+ {item.displayName}", 1.8f);
                break;
        }
        if (sound != null) AudioService.Play(sound, transform.position);
        onCollected.Invoke();
        if (respawnSeconds > 0f)
        {
            SetVisible(false);
            hiddenUntil = Time.time + respawnSeconds;
        }
        else
        {
            gameObject.SetActive(false);
        }
        return true;
    }

    private void SetVisible(bool visible)
    {
        if (visible) hiddenUntil = -1f;
        foreach (Renderer r in renderers) r.enabled = visible;
        foreach (Collider c in colliders) c.enabled = visible;
    }

    public string GetPrompt(Interactor who)
    {
        if (collectOnTouch) return "";
        return kind == PickupKind.Item && item != null ? $"Al: {item.displayName}" : "Al";
    }

    public bool CanInteract(Interactor who) => !collectOnTouch && hiddenUntil < 0f;
    public void Interact(Interactor who) => TryCollect(who.transform.root.gameObject);
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }
}
