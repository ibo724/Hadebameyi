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
/// Something to pick up: by touch or by looking at it and pressing E. Gives an item, a medkit or health,
/// refuses when the player is already full, bobs and spins, plays a sound and shows a toast.
/// Weapons and ammo extend this through the onCollected event.
/// </summary>
[AddComponentMenu("Hadebameyi/Eşya/Toplanabilir")]
public sealed class Pickup : MonoBehaviour, IInteractable
{
    public PickupKind kind = PickupKind.Item;
    public ItemDefinition item;
    [Min(1)] public int amount = 1;
    [Tooltip("Can paketi miktarı (cebe girmediğinde).")] public float healAmount = 35f;
    [Tooltip("Can: oyuncunun cebine girer, 5 ile kullanılır (cep doluysa hemen iyileştirir). Kapalı: alınınca hemen iyileştirir.")] public bool carryMedkit = true;
    [Tooltip("Silah ya da cephane türü (cephanede boşsa elindeki silah).")] public WeaponData weapon;
    [Min(1), Tooltip("Cephane miktarı.")] public int ammo = 30;
    [Tooltip("Silah: şarjördeki mermi (-1 = silahın dolu şarjörü). Bırakılan silahlar kendi sayısını taşır.")] public int weaponMagazine = -1;
    [Tooltip("Silah: yedek mermi (-1 = silahın başlangıç yedeği).")] public int weaponReserve = -1;
    [Tooltip("Silah: üstünde silahın kendi modelini göster.")] public bool showWeaponModel = true;
    [Range(0.05f, 1f), Tooltip("Fener pili: dolu pilin bu oranı kadar doldurur.")] public float charge = 0.5f;
    [Tooltip("Açık: üstünden geçince alınır. Kapalı: bakıp F'ye basınca. Silah: eller doluysa F ile değiştirilir.")] public bool collectOnTouch = true;
    [Tooltip("Bu kadar saniye sonra yeniden çıkar (0 = bir kez).")] public float respawnSeconds;
    [Tooltip("Hareketli görsel (boşsa ilk çocuk).")] public Transform visual;
    public SoundCue sound;
    public UnityEvent onCollected = new UnityEvent();

    private Vector3 visualHome;
    private Transform weaponVisual;
    private float hiddenUntil = -1f;
    private Collider[] colliders;
    private Renderer[] renderers;

    public float HoldSeconds => 0f;

    /// <summary>
    /// A weapon lying on the ground (an enemy's, when it dies): walk over it to take it with the given
    /// magazine and spare rounds; already carried, it gives that many rounds instead.
    /// </summary>
    public static Pickup SpawnWeapon(WeaponData weapon, Vector3 ground, int magazine, int reserve)
    {
        if (weapon == null) return null;
        var root = new GameObject("Yerdeki_" + weapon.name) { layer = GameLayers.Pickup };
        root.transform.position = ground;
        var shown = new GameObject("Gorsel") { layer = GameLayers.Pickup }.transform;
        shown.SetParent(root.transform, false);
        shown.localPosition = new Vector3(0f, 0.45f, 0f);
        var trigger = root.AddComponent<SphereCollider>();
        trigger.center = shown.localPosition;
        trigger.radius = 0.6f;
        trigger.isTrigger = true;
        var pickup = root.AddComponent<Pickup>();
        pickup.kind = PickupKind.Weapon;
        pickup.weapon = weapon;
        pickup.weaponMagazine = magazine;
        pickup.weaponReserve = reserve;
        pickup.visual = shown;
        pickup.sound = weapon.equipSound;
        return pickup;
    }

    private void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) visualHome = visual.localPosition;
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        if (collectOnTouch)
            foreach (Collider c in colliders) c.isTrigger = true;
    }

    private void Start()
    {
        if (kind == PickupKind.Weapon) RefreshWeaponVisual();
    }

    /// <summary>Shows the weapon's own model (and hides the placeholder shape) on weapon pickups.</summary>
    private void RefreshWeaponVisual()
    {
        if (weaponVisual != null) Destroy(weaponVisual.gameObject);
        weaponVisual = null;
        if (!showWeaponModel || weapon == null || weapon.model == null || visual == null) return;
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        GameObject go = Instantiate(weapon.model, visual, false);
        go.name = "SilahModeli";
        go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        go.transform.localScale = Vector3.one / Mathf.Max(0.01f, visual.lossyScale.x);
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (MonoBehaviour b in go.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(b);
        weaponVisual = go.transform;
        renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true)) r.enabled = r.transform.IsChildOf(weaponVisual);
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
                var kits = carryMedkit ? collector.GetComponent<PlayerMedkits>() : null;
                if (kits != null && kits.Add(1))
                {
                    HudController.Toast($"+1 İLK YARDIM  ({kits.Count}/{kits.max})", 1.8f);
                    break;
                }
                var health = collector.GetComponent<Health>();
                float heal = kits != null ? kits.healAmount : healAmount;
                if (health == null || !health.Heal(heal)) return false;
                HudController.Toast($"+{Mathf.RoundToInt(heal)} CAN", 1.5f);
                break;
            case PickupKind.Weapon:
                var arsenal = collector.GetComponent<PlayerWeapons>();
                if (arsenal == null || weapon == null) return false;
                if (arsenal.Owns(weapon))
                {
                    int rounds = (weaponMagazine >= 0 ? weaponMagazine : weapon.magazine) + Mathf.Max(0, weaponReserve);
                    if (!arsenal.AddAmmo(weapon, Mathf.Max(1, rounds))) return false;
                    HudController.Toast($"+{rounds} MERMİ ({weapon.displayName})", 1.5f);
                }
                else
                {
                    if (arsenal.IsFull) return false; // full hands: swap with the interact key instead
                    arsenal.Swap(weapon, weaponMagazine, weaponReserve);
                    HudController.Toast($"+ {weapon.displayName}", 1.8f);
                }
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
        if (hiddenUntil > 0f) return "";
        if (NeedsSwap(who, out PlayerWeapons arsenal))
            return $"Değiştir: {weapon.displayName} (elindeki {arsenal.Active?.data.displayName} bırakılır)";
        if (collectOnTouch) return "";
        if (kind == PickupKind.Item && item != null) return $"Al: {item.displayName}";
        if (kind == PickupKind.Weapon && weapon != null) return $"Al: {weapon.displayName}";
        return "Al";
    }

    public bool CanInteract(Interactor who) => hiddenUntil < 0f && (!collectOnTouch || NeedsSwap(who, out _));

    public void Interact(Interactor who)
    {
        if (NeedsSwap(who, out PlayerWeapons arsenal))
        {
            // The pickup now holds the weapon that was in the player's hands, with its ammo.
            PlayerWeapons.Slot dropped = arsenal.Swap(weapon, weaponMagazine, weaponReserve);
            HudController.Toast($"+ {weapon.displayName}", 1.8f);
            if (sound != null) AudioService.Play(sound, transform.position);
            if (dropped == null)
            {
                gameObject.SetActive(false);
                return;
            }
            weapon = dropped.data;
            weaponMagazine = dropped.magazine;
            weaponReserve = dropped.reserve;
            RefreshWeaponVisual();
            return;
        }
        TryCollect(who.transform.root.gameObject);
    }

    /// <summary>A weapon the player does not carry while all weapon slots are full.</summary>
    private bool NeedsSwap(Interactor who, out PlayerWeapons arsenal)
    {
        arsenal = null;
        if (kind != PickupKind.Weapon || weapon == null || weapon.melee || who == null) return false;
        arsenal = who.GetComponent<PlayerWeapons>();
        return arsenal != null && arsenal.IsFull && !arsenal.Owns(weapon);
    }
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }
}
