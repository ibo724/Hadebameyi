using UnityEngine;
using UnityEngine.Events;

/// <summary>Values are saved in scenes as numbers: never renumber, add new kinds at the end.</summary>
public enum PickupKind
{
    [InspectorName("Eşya (anahtar, parça)")] Item = 0,
    [InspectorName("Can")] Health = 1,
    [InspectorName("Silah")] Weapon = 2,
    [InspectorName("Cephane")] Ammo = 3,
    [InspectorName("El bombası")] Grenade = 5,
    [InspectorName("Fener")] Flashlight = 6,
    [InspectorName("Fener pili")] Battery = 7,
    [InspectorName("Yalnız olay")] EventOnly = 4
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
    [Tooltip("Silah ya da cephane türü (cephanede boşsa elindeki silah).")] public WeaponData weapon;
    [Min(1), Tooltip("Cephane miktarı.")] public int ammo = 30;
    [Range(0.05f, 1f), Tooltip("Fener pili: dolu pilin bu oranı kadar doldurur.")] public float charge = 0.5f;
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
            case PickupKind.Weapon:
                var arsenal = collector.GetComponent<PlayerWeapons>();
                if (arsenal == null || weapon == null || !arsenal.Give(weapon)) return false;
                HudController.Toast($"+ {weapon.displayName}", 1.8f);
                break;
            case PickupKind.Ammo:
                var guns = collector.GetComponent<PlayerWeapons>();
                WeaponData type = weapon != null ? weapon : guns != null && guns.Active != null ? guns.Active.data : null;
                if (guns == null || type == null || !guns.AddAmmo(type, ammo)) return false;
                HudController.Toast($"+{ammo} MERMİ", 1.5f);
                break;
            case PickupKind.Grenade:
                var thrower = collector.GetComponent<PlayerWeapons>();
                if (thrower == null || !thrower.AddGrenades(amount)) return false;
                HudController.Toast($"+{amount} BOMBA", 1.5f);
                break;
            case PickupKind.Flashlight:
                var torch = collector.GetComponent<Flashlight>();
                if (torch == null || torch.owned) return false;
                torch.Give();
                torch.SetOn(true);
                HudController.Toast("FENER  ·  T: aç / kapa", 2.5f);
                break;
            case PickupKind.Battery:
                var light = collector.GetComponent<Flashlight>();
                if (light == null || !light.owned || !light.AddCharge(charge)) return false;
                HudController.Toast("+ FENER PİLİ", 1.5f);
                break;
            case PickupKind.Item:
                var inventory = collector.GetComponent<PlayerInventory>();
                if (inventory == null || item == null) return false;
                inventory.Add(item, amount);
                HudController.Toast(amount > 1 ? $"+{amount} {item.displayName}" : $"+ {item.displayName}", 1.8f);
                break;
        }
        if (sound != null) AudioService.Play(sound, transform.position);
        Vfx.Play(VfxKind.PickupBurst, transform.position, Vector3.up);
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
        if (kind == PickupKind.Item && item != null) return $"Al: {item.displayName}";
        if (kind == PickupKind.Weapon && weapon != null) return $"Al: {weapon.displayName}";
        return "Al";
    }

    public bool CanInteract(Interactor who) => !collectOnTouch && hiddenUntil < 0f;
    public void Interact(Interactor who) => TryCollect(who.transform.root.gameObject);
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }
}
