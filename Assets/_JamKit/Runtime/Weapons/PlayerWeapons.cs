using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The player's guns: up to four slots (1–4, wheel, shoulder buttons), hitscan fire with spread
/// and pellets, reload, aim (FOV and slower movement), recoil, muzzle flash, tracers, impacts,
/// hit markers and noise for AI. The viewmodel is built from boxes on an overlay camera so it
/// never clips into walls.
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Silahları")]
public sealed class PlayerWeapons : MonoBehaviour
{
    [Tooltip("Başlangıç silahları (en fazla 4).")] public List<WeaponData> loadout = new List<WeaponData>();

    [Header("Yakın dövüş (V)")]
    [Min(0f)] public float meleeDamage = 35f;
    [Min(0.5f)] public float meleeRange = 1.9f;
    [Min(0.1f)] public float meleeCooldown = 0.7f;
    public SoundCue meleeSound;

    [Header("El bombası (Q)")]
    [Min(0)] public int grenades = 2;
    [Min(0)] public int maxGrenades = 4;
    [Min(0f)] public float grenadeDamage = 90f;
    [Min(0.5f)] public float grenadeRadius = 4.5f;
    [Min(0.2f)] public float grenadeFuse = 2.2f;
    [Min(1f)] public float throwSpeed = 14f;
    [Tooltip("Patlama sesi.")] public SoundCue grenadeSound;
    public SoundCue grenadeBounceSound;

    [Serializable]
    public sealed class Slot
    {
        public WeaponData data;
        public int magazine, reserve;
    }

    public static PlayerWeapons Current { get; private set; }
    public event Action<WeaponData> Fired;
    public event Action<Health> Killed;

    public Slot Active => index >= 0 && index < slots.Count ? slots[index] : null;
    public bool Reloading => reloadUntil > Time.time;
    public bool Aiming { get; private set; }
    public IReadOnlyList<Slot> Slots => slots;

    private readonly List<Slot> slots = new List<Slot>();
    private int index = -1;
    private PlayerMotor motor;
    private float nextShot, reloadUntil, switchUntil, kick, flashUntil;
    private int burstLeft;
    private Camera viewmodelCamera;
    private Transform viewmodelRoot, model, magazine;
    private Light flashLight;
    private GameObject flashMesh;
    private LineRenderer tracer;
    private float tracerUntil;
    private readonly object aimOwner = new object();
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private System.Random random = new System.Random(7);
    private float nextMelee, meleeSwing;
    private readonly Dictionary<WeaponData, GameObject> projectileTemplates = new Dictionary<WeaponData, GameObject>();
    private GameObject grenadeTemplate;
    private Carrier carrier;
    private float handsBusy;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        carrier = GetComponent<Carrier>();
        foreach (WeaponData w in loadout) Give(w);
    }

    private void OnEnable() => Current = this;
    private void OnDisable() { if (Current == this) Current = null; HudController.HideAmmo(); }

    private void Start()
    {
        BuildViewmodelCamera();
        if (slots.Count > 0) Equip(0);
    }

    /// <summary>Adds a weapon (or its ammo if already owned). Returns true if anything changed.</summary>
    public bool Give(WeaponData data, int extraAmmo = -1)
    {
        if (data == null) return false;
        foreach (Slot s in slots)
            if (s.data == data) return AddAmmo(data, extraAmmo < 0 ? data.magazine : extraAmmo);
        if (slots.Count >= 4) return false;
        slots.Add(new Slot { data = data, magazine = data.magazine, reserve = data.startReserve });
        if (index < 0 && viewmodelRoot != null) Equip(slots.Count - 1);
        else if (viewmodelRoot != null) Equip(slots.Count - 1);
        return true;
    }

    public bool AddAmmo(WeaponData data, int amount)
    {
        foreach (Slot s in slots)
        {
            if (s.data != data && data != null) continue;
            if (s.reserve >= s.data.maxReserve) return false;
            s.reserve = Mathf.Min(s.data.maxReserve, s.reserve + amount);
            RefreshHud();
            return true;
        }
        return false;
    }

    private void Update()
    {
        bool busy = carrier != null && carrier.BlocksWeapons;
        handsBusy = Mathf.MoveTowards(handsBusy, busy ? 1f : 0f, Time.deltaTime * 5f);
        if (GameInput.GameplayEnabled && !motor.ExternalControl && !busy)
        {
            if (GameInput.MeleePressed && Time.time >= nextMelee) Melee();
            if (GameInput.UsePressed && grenades > 0) ThrowGrenade();
        }
        meleeSwing = Mathf.MoveTowards(meleeSwing, 0f, Time.deltaTime * 4f);
        Slot slot = Active;
        if (slot == null || !GameInput.GameplayEnabled || motor.ExternalControl)
        {
            SetAim(false);
            AnimateViewmodel(slot);
            return;
        }
        HandleSwitching();
        slot = Active;
        if (busy)
        {
            // Carrying something: the gun is lowered and does not fire.
            SetAim(false);
            AnimateViewmodel(slot);
            return;
        }
        if (Reloading)
        {
            if (reloadUntil - Time.time <= Time.deltaTime) FinishReload(slot);
        }
        else if (GameInput.ReloadPressed && slot.magazine < slot.data.magazine && (slot.reserve > 0 || slot.data.infiniteAmmo))
        {
            StartReload(slot);
        }
        SetAim(GameInput.AimHeld && !Reloading && !motor.IsSprinting);
        HandleFire(slot);
        AnimateViewmodel(slot);
    }

    private void HandleSwitching()
    {
        int target = index;
        int pressed = GameInput.SlotPressed;
        if (pressed >= 0 && pressed < slots.Count) target = pressed;
        float scroll = GameInput.Scroll;
        if (GameInput.NextPressed || scroll < -0.1f) target = (index + 1) % slots.Count;
        if (GameInput.PreviousPressed || scroll > 0.1f) target = (index - 1 + slots.Count) % slots.Count;
        if (target != index) Equip(target);
    }

    private void HandleFire(Slot slot)
    {
        WeaponData d = slot.data;
        if (Time.time < switchUntil || Reloading || motor.IsSprinting) return;
        bool trigger = d.mode == FireMode.Auto ? GameInput.AttackHeld : GameInput.AttackPressed;
        if (d.mode == FireMode.Burst && GameInput.AttackPressed && burstLeft == 0) burstLeft = 3;
        if (d.mode == FireMode.Burst) trigger = burstLeft > 0;
        if (!trigger || Time.time < nextShot) return;
        if (slot.magazine <= 0 && !d.infiniteAmmo)
        {
            burstLeft = 0;
            if (GameInput.AttackPressed)
            {
                AudioService.Play2D(d.emptySound);
                if (slot.reserve > 0) StartReload(slot);
            }
            return;
        }
        nextShot = Time.time + d.ShotInterval;
        if (burstLeft > 0) burstLeft--;
        if (!d.infiniteAmmo) slot.magazine--;
        Shoot(d);
        RefreshHud();
    }

    private void Shoot(WeaponData d)
    {
        Transform eye = motor.ViewCamera.transform;
        float spread = Aiming ? d.aimSpread : d.hipSpread * (motor.Grounded ? 1f : 1.6f);
        Vector3 lastEnd = eye.position + eye.forward * d.range;
        if (d.projectile)
        {
            for (int p = 0; p < d.pellets; p++)
                FireProjectile(d, eye, SpreadDirection(eye.forward, eye.up, eye.right, spread, (float)random.NextDouble(), (float)random.NextDouble()));
        }
        else
        {
            for (int p = 0; p < d.pellets; p++)
            {
                Vector3 direction = SpreadDirection(eye.forward, eye.up, eye.right, spread,
                    (float)random.NextDouble(), (float)random.NextDouble());
                lastEnd = FireRay(d, eye.position, direction);
            }
        }
        AudioService.Play2D(d.fireSound);
        NoiseSystem.Emit(transform.position, d.noiseRadius, gameObject);
        CameraShake.Add(d.shake);
        motor.AddLookKick(d.recoilUp, ((float)random.NextDouble() * 2f - 1f) * d.recoilSide);
        kick = 1f;
        flashUntil = Time.time + 0.05f;
        if (!d.projectile) ShowTracer(lastEnd);
        Fired?.Invoke(d);
    }

    private Vector3 FireRay(WeaponData d, Vector3 origin, Vector3 direction)
    {
        int count = Physics.RaycastNonAlloc(origin, direction, hits, d.range, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
        RaycastHit best = default;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance < bestDistance && !hits[i].transform.IsChildOf(transform))
            {
                best = hits[i];
                bestDistance = hits[i].distance;
            }
        }
        if (bestDistance == float.MaxValue) return origin + direction * d.range;

        IDamageable target = Damage.Find(best.collider);
        bool character = target != null;
        var info = new DamageInfo(d.damage, DamageType.Bullet, gameObject, best.point, direction, d.force);
        bool wasAlive = target != null && target.Alive;
        float applied = Damage.Apply(best.collider, info);
        ImpactEffects.Hit(best, character);
        if (applied > 0f)
        {
            bool weak = best.collider.TryGetComponent(out Hitbox hb) && hb.weakPoint;
            HudController.ShowHitMarker(weak);
            if (wasAlive && !target.Alive)
            {
                if (d.killHitStop > 0f) HitStop.Do(d.killHitStop);
                Killed?.Invoke(best.collider.GetComponentInParent<Health>());
            }
        }
        return best.point;
    }

    private void FireProjectile(WeaponData d, Transform eye, Vector3 direction)
    {
        if (!projectileTemplates.TryGetValue(d, out GameObject template) || template == null)
            projectileTemplates[d] = template = Projectile.Template(d.name, d.tracerColor, d.projectileSize);
        // Aim from the muzzle at the point under the crosshair, so shots land where the player looks.
        Vector3 muzzle = eye.position + eye.forward * 0.5f + eye.right * 0.15f - eye.up * 0.12f;
        Vector3 target = Physics.Raycast(eye.position, direction, out RaycastHit hit, d.range, GameLayers.ShotMask, QueryTriggerInteraction.Ignore)
            ? hit.point : eye.position + direction * d.range;
        var projectile = Pool.Spawn(template, muzzle, Quaternion.identity).GetComponent<Projectile>();
        projectile.speed = d.projectileSpeed;
        projectile.gravity = d.projectileGravity;
        projectile.explosionRadius = d.explosionRadius;
        projectile.damage = d.damage;
        projectile.force = d.force;
        projectile.radius = d.projectileSize * 0.5f;
        projectile.fuse = 0f;
        projectile.bounce = false;
        projectile.impactSound = d.explosionSound;
        projectile.bounceSound = null;
        projectile.Launch(muzzle, (target - muzzle).normalized, gameObject);
    }

    private void Melee()
    {
        nextMelee = Time.time + meleeCooldown;
        meleeSwing = 1f;
        AudioService.Play2D(meleeSound);
        Transform eye = motor.ViewCamera.transform;
        int count = Physics.SphereCastNonAlloc(eye.position, 0.35f, eye.forward, hits, meleeRange, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform)) continue;
            IDamageable target = Damage.Find(hits[i].collider);
            bool wasAlive = target != null && target.Alive;
            float applied = Damage.Apply(hits[i].collider, new DamageInfo(meleeDamage, DamageType.Melee, gameObject,
                hits[i].point, eye.forward, 6f));
            if (applied <= 0f) continue;
            HudController.ShowHitMarker(false);
            CameraShake.Add(0.25f);
            HitStop.Do(0.05f);
            Vfx.Play(VfxKind.Splash, hits[i].point, -eye.forward, 0.6f);
            if (wasAlive && !target.Alive) Killed?.Invoke(hits[i].collider.GetComponentInParent<Health>());
            break;
        }
    }

    private void ThrowGrenade()
    {
        grenades--;
        if (grenadeTemplate == null)
        {
            Palette palette = Palette.Active;
            grenadeTemplate = Projectile.Template("Bomba", palette != null && palette.Has("Tehlike") ? palette.Get("Tehlike") : Color.red, 0.18f);
        }
        Transform eye = motor.ViewCamera.transform;
        Vector3 start = eye.position + eye.forward * 0.5f + eye.right * 0.1f;
        var g = Pool.Spawn(grenadeTemplate, start, Quaternion.identity).GetComponent<Projectile>();
        g.speed = throwSpeed;
        g.gravity = -15f;
        g.explosionRadius = grenadeRadius;
        g.damage = grenadeDamage;
        g.force = 10f;
        g.radius = 0.09f;
        g.fuse = grenadeFuse;
        g.bounce = true;
        g.impactSound = grenadeSound;
        g.bounceSound = grenadeBounceSound;
        g.Launch(start, (eye.forward + eye.up * 0.18f).normalized, gameObject, motor.Velocity * 0.5f);
        RefreshHud();
    }

    public bool AddGrenades(int amount)
    {
        if (grenades >= maxGrenades) return false;
        grenades = Mathf.Min(maxGrenades, grenades + amount);
        RefreshHud();
        return true;
    }

    /// <summary>Random direction inside a cone of 'degrees' around forward (uniform over the disc).</summary>
    public static Vector3 SpreadDirection(Vector3 forward, Vector3 up, Vector3 right, float degrees, float u, float v)
    {
        if (degrees <= 0f) return forward;
        float angle = u * Mathf.PI * 2f;
        float radius = Mathf.Sqrt(v) * Mathf.Tan(degrees * Mathf.Deg2Rad);
        return (forward + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius).normalized;
    }

    private void StartReload(Slot slot)
    {
        reloadUntil = Time.time + slot.data.reloadSeconds;
        burstLeft = 0;
        AudioService.Play2D(slot.data.reloadSound);
        HudController.SetAmmo(slot.magazine, slot.reserve, "DOLDURULUYOR");
    }

    private void FinishReload(Slot slot)
    {
        reloadUntil = 0f;
        int need = slot.data.magazine - slot.magazine;
        int take = slot.data.infiniteAmmo ? need : Mathf.Min(need, slot.reserve);
        slot.magazine += take;
        if (!slot.data.infiniteAmmo) slot.reserve -= take;
        AudioService.Play2D(slot.data.readySound);
        RefreshHud();
    }

    private void Equip(int newIndex)
    {
        if (newIndex < 0 || newIndex >= slots.Count) return;
        index = newIndex;
        reloadUntil = 0f;
        burstLeft = 0;
        switchUntil = Time.time + 0.35f;
        BuildModel(slots[index].data);
        RefreshHud();
    }

    private void RefreshHud()
    {
        Slot slot = Active;
        if (slot == null) return;
        string label = slot.data.displayName.ToUpperInvariant() + (grenades > 0 ? $"   BOMBA {grenades}" : "");
        HudController.SetAmmo(slot.magazine, slot.data.infiniteAmmo ? 0 : slot.reserve, label);
    }

    private void SetAim(bool aim)
    {
        if (aim == Aiming) return;
        Aiming = aim;
        WeaponData d = Active != null ? Active.data : null;
        if (aim && d != null)
        {
            motor.SetFovOffset(aimOwner, d.aimFov);
            motor.SetSpeedMultiplier(aimOwner, d.aimMoveMultiplier);
        }
        else
        {
            motor.ClearFovOffset(aimOwner);
            motor.ClearSpeedMultiplier(aimOwner);
        }
    }

    // ---- Viewmodel ----

    private void BuildViewmodelCamera()
    {
        Camera main = motor.ViewCamera;
        if (main == null) return;
        var go = new GameObject("ViewmodelCamera");
        go.transform.SetParent(main.transform, false);
        viewmodelCamera = go.AddComponent<Camera>();
        viewmodelCamera.clearFlags = CameraClearFlags.Depth;
        viewmodelCamera.cullingMask = GameLayers.Bit(GameLayers.Viewmodel);
        viewmodelCamera.nearClipPlane = 0.01f;
        viewmodelCamera.farClipPlane = 5f;
        viewmodelCamera.fieldOfView = 55f;
        var data = viewmodelCamera.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.renderShadows = false;
        main.GetUniversalAdditionalCameraData().cameraStack.Add(viewmodelCamera);
        main.cullingMask &= ~GameLayers.Bit(GameLayers.Viewmodel);

        viewmodelRoot = new GameObject("Viewmodel").transform;
        viewmodelRoot.SetParent(go.transform, false);
        tracer = new GameObject("Iz").AddComponent<LineRenderer>();
        tracer.transform.SetParent(transform, false);
        tracer.positionCount = 2;
        tracer.widthMultiplier = 0.02f;
        tracer.material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.enabled = false;
    }

    private void BuildModel(WeaponData d)
    {
        if (viewmodelRoot == null) return;
        if (model != null) Destroy(model.gameObject);
        model = new GameObject("Model").transform;
        model.SetParent(viewmodelRoot, false);
        Material body = Flat(d.bodyColor), accent = Flat(d.accentColor);
        float length = d.modelSize.x, barrel = d.modelSize.y;
        Part("Govde", new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.1f, length), body);
        Part("Namlu", new Vector3(0f, 0.02f, length * 0.5f + barrel * 0.5f), new Vector3(0.035f, 0.035f, barrel), body);
        Part("Kabza", new Vector3(0f, -0.09f, -length * 0.25f), new Vector3(0.055f, 0.13f, 0.06f), accent).localRotation = Quaternion.Euler(-15f, 0f, 0f);
        magazine = Part("Sarjor", new Vector3(0f, -0.1f, length * 0.12f), new Vector3(0.045f, 0.12f, 0.07f), accent);
        Part("Gez", new Vector3(0f, 0.065f, length * 0.3f), new Vector3(0.015f, 0.03f, 0.02f), accent);
        flashMesh = Part("Alev", new Vector3(0f, 0.02f, length * 0.5f + barrel + 0.05f), new Vector3(0.09f, 0.09f, 0.12f), Emissive(d.tracerColor)).gameObject;
        flashMesh.SetActive(false);
        if (flashLight == null)
        {
            flashLight = new GameObject("NamluIsigi").AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.range = 6f;
            flashLight.intensity = 3f;
            flashLight.enabled = false;
        }
        flashLight.color = d.tracerColor;
        flashLight.transform.SetParent(motor.ViewCamera.transform, false);
        flashLight.transform.localPosition = new Vector3(0.2f, -0.1f, 0.8f);
        tracer.startColor = tracer.endColor = d.tracerColor;
        tracer.material.SetColor("_BaseColor", d.tracerColor);
        model.localPosition = new Vector3(0f, -0.4f, 0f);
    }

    private Transform Part(string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.layer = GameLayers.Viewmodel;
        go.transform.SetParent(model, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    private static Material Flat(Color color)
    {
        Shader shader = VfxConfig.Find("Jam/Matte") ?? Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(shader);
        m.SetColor("_BaseColor", color);
        m.SetColor("_ShadeColor", new Color(color.r * 0.62f, color.g * 0.7f, color.b * 0.78f));
        return m;
    }

    private static Material Emissive(Color color)
    {
        var m = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", color * 2f);
        return m;
    }

    private void ShowTracer(Vector3 end)
    {
        if (tracer == null || model == null) return;
        Vector3 muzzleScreen = viewmodelCamera.WorldToViewportPoint(flashMesh.transform.position);
        Vector3 start = motor.ViewCamera.ViewportToWorldPoint(new Vector3(muzzleScreen.x, muzzleScreen.y, 0.6f));
        tracer.SetPosition(0, start);
        tracer.SetPosition(1, end);
        tracer.enabled = true;
        tracerUntil = Time.time + 0.04f;
    }

    private void AnimateViewmodel(Slot slot)
    {
        if (model == null) return;
        float dt = Time.deltaTime;
        kick = Mathf.MoveTowards(kick, 0f, dt * 8f);
        float speed = motor.HorizontalSpeed;
        float bobT = Time.time * (motor.IsSprinting ? 11f : 8f);
        float bob = motor.Grounded ? Mathf.Clamp01(speed / 6f) : 0f;
        Vector3 hip = new Vector3(0.2f, -0.2f, 0.48f);
        Vector3 aim = new Vector3(0f, -0.085f, 0.36f);
        Vector3 target = Aiming ? aim : hip;
        target += new Vector3(Mathf.Sin(bobT) * 0.012f, -Mathf.Abs(Mathf.Cos(bobT)) * 0.012f, 0f) * bob * (Aiming ? 0.3f : 1f);
        target += new Vector3(0f, 0f, -0.06f) * kick;
        float reload = Reloading ? Mathf.Sin(Mathf.Clamp01(1f - (reloadUntil - Time.time) / slot.data.reloadSeconds) * Mathf.PI) : 0f;
        float switching = Mathf.Clamp01((switchUntil - Time.time) / 0.35f);
        target += Vector3.down * (0.12f * reload + 0.3f * switching + 0.45f * handsBusy);
        model.localPosition = Vector3.Lerp(model.localPosition, target, 1f - Mathf.Exp(-18f * dt));
        float swing = Mathf.Sin(meleeSwing * Mathf.PI);
        target += new Vector3(-0.12f, 0.05f, 0.12f) * swing;
        model.localRotation = Quaternion.Euler(-8f * kick + 25f * reload - 20f * swing, (motor.IsSprinting ? -25f : 0f) - 35f * swing, motor.IsSprinting ? 10f : 0f);
        if (magazine != null) magazine.localPosition = new Vector3(0f, -0.1f - 0.12f * reload, slot.data.modelSize.x * 0.12f);
        bool flash = Time.time < flashUntil;
        if (flashMesh != null) flashMesh.SetActive(flash);
        if (flashLight != null) flashLight.enabled = flash;
        if (tracer != null && Time.time > tracerUntil) tracer.enabled = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}
