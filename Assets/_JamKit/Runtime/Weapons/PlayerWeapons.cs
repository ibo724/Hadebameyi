using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's arms: up to three guns (1–3, wheel, shoulder buttons; a fourth is swapped in with F),
/// the knife on V (tap: slash combo, hold and release: stab, unaware enemy from behind: backstab)
/// and grenades on G. Guns: hitscan with falloff and penetration (WeaponBallistics) or projectiles,
/// pump / bolt actions, magazine or one-by-one reloads, patterned recoil that recovers, spread bloom,
/// smooth aiming and a swaying scope with hold-breath. All numbers live in WeaponData.
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Oyuncu/Oyuncu Silahları")]
public sealed class PlayerWeapons : MonoBehaviour
{
    [Tooltip("Başlangıç silahları.")] public List<WeaponData> loadout = new List<WeaponData>();
    [Min(1), Tooltip("Aynı anda taşınan ateşli silah sayısı.")] public int maxWeapons = 3;
    [Tooltip("Her zaman elde olan bıçak (V).")] public WeaponData knife;

    [Header("El bombası (G)")]
    [Min(0)] public int grenades = 2;
    [Min(0)] public int maxGrenades = 4;
    [Min(0f)] public float grenadeDamage = 90f;
    [Min(0.5f)] public float grenadeRadius = 4.5f;
    [Min(0.2f)] public float grenadeFuse = 2.2f;
    [Min(1f)] public float throwSpeed = 14f;
    [Tooltip("Patlama sesi.")] public SoundCue grenadeSound;
    public SoundCue grenadeBounceSound;
    [Tooltip("Atılan bombanın görünüşü (AssetPack AP_EQP_ElBombasi). Boşsa küre.")] public GameObject grenadeModel;

    [Header("Vuruş geri bildirimi")]
    [Tooltip("Bıçak yokken yakın dövüş sesi.")] public SoundCue meleeSound;
    public SoundCue hitSound, headshotSound, killSound;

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
    public IReadOnlyList<Slot> Slots => slots;
    public bool Reloading { get; private set; }
    public bool Aiming => aimBlend > 0.5f;
    public float AimBlend => aimBlend;
    public bool Scoped => Active != null && Active.data.scoped && aimBlend > 0.9f;
    public bool IsFull => slots.Count >= maxWeapons;
    /// <summary>Current spread cone in degrees (crosshair, tests).</summary>
    public float CurrentSpread { get; private set; }
    /// <summary>Hold-breath left while scoped, 0..1.</summary>
    public float Breath => breath;
    public bool KnifeBusy => knifeT > 0f || knifeCharging;

    private readonly List<Slot> slots = new List<Slot>();
    private int index = -1;
    private PlayerMotor motor;
    private Carrier carrier;
    private WeaponViewmodel view;
    private readonly object aimOwner = new object(), punchOwner = new object();
    private readonly System.Random random = new System.Random(7);
    private readonly RaycastHit[] hits = new RaycastHit[16];
    private readonly Dictionary<WeaponData, GameObject> projectileTemplates = new Dictionary<WeaponData, GameObject>();
    private GameObject grenadeTemplate;

    private float nextShot, switchUntil, actionStart, actionUntil, handsBusy;
    private bool actionSoundPending;
    private int burstLeft, shotsInSpray, tracerCount;
    private float lastShotTime = float.NegativeInfinity, bloom, aimBlend, fovPunch;
    private Vector2 recoilDebt, recoverLeft;
    private bool recovering;
    // Reload
    private float reloadStart, reloadEnd, insertAt, nextRoundAt, roundPush;
    private bool reloadWasEmpty, insertPlayed;
    // Scope
    private float breath = 1f;
    private bool breathTired;
    private Vector2 sway;
    // Knife
    private float knifeT, knifeDuration, knifeHitAt, meleePressedAt, nextMelee, comboUntil;
    private bool knifeCharging, knifeHeavy, knifeHitDone;
    private int knifeMove, comboStep;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        carrier = GetComponent<Carrier>();
        view = new WeaponViewmodel(motor);
        foreach (WeaponData w in loadout) Give(w);
    }

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
        HudController.HideAmmo();
        HudController.SetScope(false);
        if (motor != null)
        {
            motor.ViewSway = Vector2.zero;
            motor.SprintBlocked = false;
        }
    }

    private void Start()
    {
        view.Build();
        if (slots.Count > 0) Equip(Mathf.Max(0, index));
        else view.SetWeapon(null, knife);
    }

    // ---- Inventory ----

    public bool Owns(WeaponData data)
    {
        foreach (Slot s in slots) if (s.data == data) return true;
        return false;
    }

    /// <summary>Adds a weapon (or its ammo if already owned). False when the hands are full (swap with F instead).</summary>
    public bool Give(WeaponData data, int extraAmmo = -1)
    {
        if (data == null) return false;
        if (data.melee)
        {
            knife = data;
            return true;
        }
        foreach (Slot s in slots)
            if (s.data == data) return AddAmmo(data, extraAmmo < 0 ? data.magazine : extraAmmo);
        if (IsFull) return false;
        slots.Add(new Slot { data = data, magazine = data.magazine, reserve = data.startReserve });
        if (view != null && view.Ready) Equip(slots.Count - 1);
        else index = slots.Count - 1;
        RefreshHud();
        return true;
    }

    /// <summary>Puts a weapon into the active slot and returns what was in it (to leave on the ground).</summary>
    public Slot Swap(WeaponData data, int magazine = -1, int reserve = -1)
    {
        if (data == null) return null;
        // Already carried: switch to it and keep the ammo instead of holding two copies.
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].data != data) continue;
            Slot own = slots[i];
            own.reserve = Mathf.Min(data.maxReserve, own.reserve + Mathf.Max(0, magazine) + Mathf.Max(0, reserve));
            Equip(i);
            RefreshHud();
            return null;
        }
        var incoming = new Slot
        {
            data = data,
            magazine = magazine >= 0 ? Mathf.Min(magazine, data.magazine) : data.magazine,
            reserve = reserve >= 0 ? reserve : data.startReserve,
        };
        if (slots.Count < maxWeapons)
        {
            slots.Add(incoming);
            Equip(slots.Count - 1);
            return null;
        }
        int at = Mathf.Clamp(index, 0, slots.Count - 1);
        Slot dropped = slots[at];
        slots[at] = incoming;
        Equip(at);
        return dropped;
    }

    /// <summary>
    /// Replaces every carried gun, in order, with its ammo (a new level that carries the last one's weapons over;
    /// the starting loadout does not come back). 'active' is the slot in hand.
    /// </summary>
    public void SetSlots(IEnumerable<Slot> carried, int active = 0)
    {
        slots.Clear();
        foreach (Slot s in carried)
        {
            if (s == null || s.data == null || s.data.melee || Owns(s.data) || IsFull) continue;
            slots.Add(new Slot { data = s.data, magazine = Mathf.Max(0, s.magazine), reserve = Mathf.Max(0, s.reserve) });
        }
        int at = slots.Count == 0 ? -1 : Mathf.Clamp(active, 0, slots.Count - 1);
        if (at >= 0 && view != null && view.Ready)
        {
            Equip(at);
            return;
        }
        index = at;
        if (at < 0 && view != null && view.Ready) view.SetWeapon(null, knife);
        RefreshHud();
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

    public bool AddGrenades(int amount)
    {
        if (grenades >= maxGrenades) return false;
        grenades = Mathf.Min(maxGrenades, grenades + amount);
        RefreshHud();
        return true;
    }

    // ---- Frame ----

    private void Update()
    {
        float dt = Time.deltaTime;
        bool busy = carrier != null && carrier.BlocksWeapons;
        handsBusy = Mathf.MoveTowards(handsBusy, busy ? 1f : 0f, dt * 5f);
        bool control = GameInput.GameplayEnabled && !motor.ExternalControl && !busy;

        UpdateKnife(control, dt);
        if (control && knifeT <= 0f && GameInput.UsePressed && grenades > 0) ThrowGrenade();

        Slot slot = Active;
        motor.SprintBlocked = false;
        if (slot != null)
        {
            if (control && !KnifeBusy) HandleSwitching();
            slot = Active;
            WeaponData d = slot.data;
            bool canAct = control && !KnifeBusy && Time.time >= switchUntil;
            UpdateReload(slot, canAct);
            // Aiming wins over sprinting: Shift in the scope holds breath.
            motor.SprintBlocked = canAct && !Reloading && GameInput.AimHeld;
            UpdateAim(d, canAct && !Reloading && !motor.IsSprinting && GameInput.AimHeld, dt);
            if (canAct) HandleFire(slot);
            UpdateAction(d);
            UpdateRecoil(d, dt);
            UpdateScope(d, dt);
            CurrentSpread = Spread(d);
            HudController.SetSpread(CurrentSpread, motor.ViewCamera != null ? motor.ViewCamera.fieldOfView : 70f);
            HudController.SetScope(Scoped);
        }
        else
        {
            UpdateAim(null, false, dt);
        }

        fovPunch = Mathf.MoveTowards(fovPunch, 0f, dt * 40f);
        if (fovPunch > 0.01f) motor.SetFovOffset(punchOwner, fovPunch);
        else motor.ClearFovOffset(punchOwner);
        roundPush = Mathf.MoveTowards(roundPush, 0f, dt * 5f);
        if (view != null) view.Animate(ViewState(slot), dt); // null only after a script reload during Play
    }

    private ViewmodelState ViewState(Slot slot)
    {
        WeaponData d = slot != null ? slot.data : null;
        float reload = 0f;
        if (Reloading && d != null)
            reload = d.reloadStyle == ReloadStyle.OneByOne ? 0.5f : Mathf.InverseLerp(reloadStart, reloadEnd, Time.time);
        float action = Time.time >= actionStart && Time.time < actionUntil ? Mathf.InverseLerp(actionStart, actionUntil, Time.time) : 0f;
        return new ViewmodelState
        {
            AimBlend = aimBlend,
            Speed = motor.HorizontalSpeed,
            Sprinting = motor.IsSprinting,
            Grounded = motor.Grounded,
            LookDelta = GameInput.LookDelta,
            Reload = reload,
            ReloadOneByOne = Reloading && d != null && d.reloadStyle == ReloadStyle.OneByOne,
            RoundPush = roundPush,
            Action = action,
            ActionKind = d != null ? d.action : WeaponAction.None,
            Switching = Mathf.Clamp01((switchUntil - Time.time) / 0.35f),
            HandsBusy = handsBusy,
            HideWeapon = Scoped,
            Knife = knifeT,
            KnifeMove = knifeMove,
        };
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

    private void Equip(int newIndex)
    {
        if (newIndex < 0 || newIndex >= slots.Count) return;
        index = newIndex;
        Reloading = false;
        burstLeft = 0;
        actionUntil = 0f;
        actionSoundPending = false;
        shotsInSpray = 0;
        recoilDebt = recoverLeft = Vector2.zero;
        bloom = 0f;
        switchUntil = Time.time + 0.35f;
        view?.SetWeapon(slots[index].data, knife);
        AudioService.Play2D(slots[index].data.equipSound);
        RefreshHud();
    }

    // ---- Firing ----

    private void HandleFire(Slot slot)
    {
        WeaponData d = slot.data;
        if (Time.time < actionUntil) return;
        bool pressed = GameInput.AttackPressed;
        if (Reloading)
        {
            // A shotgun can stop loading shells and fire what it has.
            if (d.reloadStyle == ReloadStyle.OneByOne && slot.magazine > 0 && pressed) Reloading = false;
            else return;
        }
        bool trigger = d.mode == FireMode.Auto ? GameInput.AttackHeld : pressed;
        if (d.mode == FireMode.Burst && pressed && burstLeft == 0) burstLeft = 3;
        if (d.mode == FireMode.Burst) trigger = burstLeft > 0;
        if (!trigger || Time.time < nextShot) return;
        if (slot.magazine <= 0 && !d.infiniteAmmo)
        {
            burstLeft = 0;
            if (pressed)
            {
                AudioService.Play2D(d.emptySound);
                if (slot.reserve > 0) StartReload(slot);
            }
            return;
        }
        nextShot = Time.time + d.ShotInterval / Mathf.Max(0.1f, PlayerModifiers.FireRate);
        if (burstLeft > 0) burstLeft--;
        if (!d.infiniteAmmo) slot.magazine--;
        Shoot(d);
        if (d.action != WeaponAction.None && (slot.magazine > 0 || d.infiniteAmmo))
        {
            actionStart = Time.time + 0.1f;
            actionUntil = actionStart + d.actionSeconds;
            actionSoundPending = true;
        }
        RefreshHud();
    }

    private void Shoot(WeaponData d)
    {
        Transform eye = motor.ViewCamera.transform;
        float spread = Spread(d);
        Vector3 end = eye.position + eye.forward * d.range;
        bool anyHit = false, head = false, kill = false;
        for (int p = 0; p < d.pellets; p++)
        {
            Vector3 dir = SpreadDirection(eye.forward, eye.up, eye.right, spread, (float)random.NextDouble(), (float)random.NextDouble());
            if (d.projectile)
            {
                FireProjectile(d, eye, dir);
                continue;
            }
            ShotResult r = WeaponBallistics.Fire(d, gameObject, eye.position, dir, PlayerModifiers.Damage, PlayerModifiers.Headshot);
            if (p == 0) end = r.End;
            if (r.Hits > 0)
            {
                anyHit = true;
                head |= r.Headshot;
                if (r.Killed)
                {
                    kill = true;
                    Killed?.Invoke(r.Victim);
                }
            }
        }
        if (anyHit) HitFeedback(d, head, kill);

        AudioService.Play2D(d.fireSound);
        NoiseSystem.Emit(transform.position, d.noiseRadius, gameObject);
        CameraShake.Add(d.shake);
        ApplyRecoil(d);
        bloom = Mathf.Min(d.maxBloom, bloom + d.spreadPerShot);
        fovPunch = Mathf.Max(fovPunch, d.fovPunch);
        bool tracer = !d.projectile && d.tracerEvery > 0 && (tracerCount++ % d.tracerEvery) == 0;
        view.OnFire(d, end, tracer);
        Fired?.Invoke(d);
    }

    private void HitFeedback(WeaponData d, bool head, bool kill)
    {
        HudController.ShowHitMarker(head, kill);
        AudioService.Play2D(kill ? killSound : head ? headshotSound : hitSound);
        float stop = (kill ? d.killHitStop : d.hitStop) * HitFeelProfile.Active.hitStopScale;
        if (stop > 0f) HitStop.Do(stop);
    }

    private void ApplyRecoil(WeaponData d)
    {
        if (Time.time - lastShotTime > Mathf.Max(0.35f, d.ShotInterval * 2.5f)) shotsInSpray = 0;
        Vector2 kick = RecoilKick(d, shotsInSpray, aimBlend, motor.IsCrouching, (float)random.NextDouble() * 2f - 1f);
        float up = kick.x, side = kick.y;
        motor.AddAim(up, side);
        motor.AddLookKick(d.viewPunch, side * 0.4f);
        recoilDebt += new Vector2(up, side);
        recovering = false;
        shotsInSpray++;
        lastShotTime = Time.time;
    }

    /// <summary>Degrees (up, right) one shot moves the aim: the pattern sets the side drift over the magazine, noise is -1..1.</summary>
    public static Vector2 RecoilKick(WeaponData d, int shotInSpray, float aimBlend, bool crouched, float noise)
    {
        float progress = d.magazine > 1 ? Mathf.Clamp01(shotInSpray / (float)(d.magazine - 1)) : 0f;
        float pattern = d.recoilPattern != null && d.recoilPattern.length > 0 ? d.recoilPattern.Evaluate(progress) : 0f;
        float side = (pattern + noise * 0.35f) * d.recoilSide;
        float up = d.recoilUp * (shotInSpray == 0 ? d.firstShotRecoil : 1f) * Mathf.Lerp(1f, d.aimRecoil, aimBlend) * (crouched ? 0.85f : 1f);
        return new Vector2(up, side);
    }

    /// <summary>After a burst the aim drifts back part of the way, unless the player already pulled it down.</summary>
    private void UpdateRecoil(WeaponData d, float dt)
    {
        bool firing = Time.time - lastShotTime < Mathf.Max(0.12f, d.ShotInterval * 1.6f);
        if (!firing)
        {
            bloom = Mathf.MoveTowards(bloom, 0f, d.bloomRecovery * dt);
            if (!recovering && recoilDebt.sqrMagnitude > 0f)
            {
                recoverLeft = recoilDebt * d.recoilRecovery;
                recoilDebt = Vector2.zero;
                recovering = true;
            }
        }
        if (!recovering || recoverLeft.sqrMagnitude < 1e-6f) return;
        if (GameInput.LookDelta.sqrMagnitude > 0.25f)
        {
            recoverLeft = Vector2.zero; // the player is aiming by hand: do not fight the mouse
            return;
        }
        Vector2 next = Vector2.MoveTowards(recoverLeft, Vector2.zero, d.recoilReturnSpeed * dt);
        Vector2 step = recoverLeft - next;
        motor.AddAim(-step.x, -step.y);
        recoverLeft = next;
    }

    private float Spread(WeaponData d)
    {
        float baseSpread = Mathf.Lerp(d.hipSpread, d.aimSpread, aimBlend);
        if (Scoped) baseSpread = d.aimSpread;
        float run = motor.Data.sprintSpeed > 0.1f ? Mathf.Clamp01(motor.HorizontalSpeed / motor.Data.sprintSpeed) : 0f;
        float factor = Mathf.Lerp(1f, d.moveSpread, run) * (motor.IsCrouching ? d.crouchSpread : 1f) * (motor.Grounded ? 1f : d.airSpread);
        return baseSpread * factor + bloom;
    }

    private void FireProjectile(WeaponData d, Transform eye, Vector3 direction)
    {
        if (!projectileTemplates.TryGetValue(d, out GameObject template) || template == null)
            projectileTemplates[d] = template = Projectile.Template(d.name, d.tracerColor, d.projectileSize, d.projectileModel);
        // Aim from the muzzle at the point under the crosshair, so shots land where the player looks.
        Vector3 muzzle = eye.position + eye.forward * 0.5f + eye.right * 0.15f - eye.up * 0.12f;
        Vector3 target = Physics.Raycast(eye.position, direction, out RaycastHit hit, d.range, GameLayers.ShotMask, QueryTriggerInteraction.Ignore)
            ? hit.point : eye.position + direction * d.range;
        var projectile = Pool.Spawn(template, muzzle, Quaternion.identity).GetComponent<Projectile>();
        projectile.speed = d.projectileSpeed;
        projectile.gravity = d.projectileGravity;
        projectile.explosionRadius = d.explosionRadius;
        projectile.damage = d.damage * PlayerModifiers.Damage;
        projectile.force = d.force;
        projectile.radius = d.projectileSize * 0.5f;
        projectile.fuse = 0f;
        projectile.bounce = false;
        projectile.impactSound = d.explosionSound;
        projectile.bounceSound = null;
        projectile.Launch(muzzle, (target - muzzle).normalized, gameObject);
    }

    private void UpdateAction(WeaponData d)
    {
        if (actionSoundPending && Time.time >= actionStart)
        {
            actionSoundPending = false;
            AudioService.Play2D(d.actionSound);
        }
    }

    // ---- Aim and scope ----

    private void UpdateAim(WeaponData d, bool want, float dt)
    {
        float seconds = d != null ? d.aimSeconds : 0.15f;
        aimBlend = Mathf.MoveTowards(aimBlend, want ? 1f : 0f, dt / Mathf.Max(0.02f, seconds));
        if (d == null || aimBlend <= 0.001f)
        {
            motor.ClearFovOffset(aimOwner);
            motor.ClearSpeedMultiplier(aimOwner);
            return;
        }
        float fov = d.scoped && aimBlend > 0.9f ? d.scopeFov : d.aimFov * aimBlend;
        motor.SetFovOffset(aimOwner, fov);
        motor.SetSpeedMultiplier(aimOwner, Mathf.Lerp(1f, d.aimMoveMultiplier, aimBlend));
    }

    private void UpdateScope(WeaponData d, float dt)
    {
        if (!Scoped)
        {
            breath = Mathf.MoveTowards(breath, 1f, dt / Mathf.Max(0.5f, d.holdBreathSeconds));
            sway = Vector2.Lerp(sway, Vector2.zero, 1f - Mathf.Exp(-8f * dt));
            motor.ViewSway = sway;
            return;
        }
        bool holding = GameInput.SprintHeld && !breathTired && breath > 0f;
        if (holding) breath = Mathf.Max(0f, breath - dt / Mathf.Max(0.5f, d.holdBreathSeconds));
        else breath = Mathf.Min(1f, breath + dt / Mathf.Max(0.5f, d.holdBreathSeconds * 1.5f));
        if (breath <= 0f) breathTired = true;
        if (breathTired && breath >= 0.5f) breathTired = false;
        float amp = d.scopeSway * (holding ? 0.12f : breathTired ? 2.2f : 1f);
        float t = Time.time;
        Vector2 target = new Vector2(Mathf.PerlinNoise(t * 0.55f, 1.3f) - 0.5f, Mathf.PerlinNoise(4.1f, t * 0.42f) - 0.5f) * 2f * amp;
        sway = Vector2.Lerp(sway, target, 1f - Mathf.Exp(-6f * dt));
        motor.ViewSway = sway;
    }

    // ---- Reload ----

    private void UpdateReload(Slot slot, bool canAct)
    {
        WeaponData d = slot.data;
        if (!Reloading)
        {
            if (canAct && GameInput.ReloadPressed) StartReload(slot);
            return;
        }
        if (d.reloadStyle == ReloadStyle.Magazine)
        {
            if (!insertPlayed && Time.time >= insertAt)
            {
                insertPlayed = true;
                AudioService.Play2D(d.reloadInsertSound);
            }
            if (Time.time < reloadEnd) return;
            int take = d.infiniteAmmo ? d.magazine - slot.magazine : Mathf.Min(d.magazine - slot.magazine, slot.reserve);
            slot.magazine += take;
            if (!d.infiniteAmmo) slot.reserve -= take;
            Reloading = false;
            if (reloadWasEmpty) AudioService.Play2D(d.readySound);
            RefreshHud();
            return;
        }
        // One by one: shells go in until full, out of reserve, or the player fires.
        if (Time.time < nextRoundAt) return;
        if (slot.magazine < d.magazine && (slot.reserve > 0 || d.infiniteAmmo))
        {
            slot.magazine++;
            if (!d.infiniteAmmo) slot.reserve--;
            roundPush = 1f;
            AudioService.Play2D(d.reloadInsertSound);
            nextRoundAt = Time.time + d.reloadRoundSeconds / ReloadSpeed;
            RefreshHud();
        }
        if (slot.magazine >= d.magazine || (slot.reserve <= 0 && !d.infiniteAmmo))
        {
            Reloading = false;
            if (reloadWasEmpty)
            {
                AudioService.Play2D(d.readySound);
                actionStart = Time.time;
                actionUntil = Time.time + Mathf.Max(0.2f, d.emptyReloadExtra);
            }
        }
    }

    private static float ReloadSpeed => Mathf.Max(0.1f, PlayerModifiers.ReloadSpeed);

    private void StartReload(Slot slot)
    {
        WeaponData d = slot.data;
        if (Reloading || slot.magazine >= d.magazine || (slot.reserve <= 0 && !d.infiniteAmmo)) return;
        Reloading = true;
        burstLeft = 0;
        reloadWasEmpty = slot.magazine == 0;
        reloadStart = Time.time;
        float duration = (d.reloadSeconds + (reloadWasEmpty && d.reloadStyle == ReloadStyle.Magazine ? d.emptyReloadExtra : 0f)) / ReloadSpeed;
        reloadEnd = Time.time + duration;
        insertAt = Time.time + d.reloadSeconds * 0.62f / ReloadSpeed;
        insertPlayed = false;
        nextRoundAt = Time.time + d.reloadSeconds / ReloadSpeed;
        AudioService.Play2D(d.reloadSound);
        HudController.SetAmmo(slot.magazine, slot.reserve, "DOLDURULUYOR");
    }

    // ---- Knife ----

    private void UpdateKnife(bool control, float dt)
    {
        if (knifeT > 0f)
        {
            knifeT += dt / Mathf.Max(0.05f, knifeDuration);
            if (!knifeHitDone && knifeT >= knifeHitAt)
            {
                knifeHitDone = true;
                KnifeHit();
            }
            if (knifeT >= 1f) knifeT = 0f;
        }
        if (!control)
        {
            knifeCharging = false;
            return;
        }
        if (GameInput.MeleePressed && knifeT <= 0f && Time.time >= nextMelee)
        {
            knifeCharging = true;
            meleePressedAt = Time.time;
        }
        if (!knifeCharging) return;
        float charge = knife != null ? knife.heavyChargeSeconds : 0.35f;
        float held = Time.time - meleePressedAt;
        // Tap: slash on release. Hold: a stab on release, or by itself if held much longer.
        if (!GameInput.MeleeHeld || held > charge + 0.5f)
        {
            knifeCharging = false;
            StartKnife(held >= charge);
        }
    }

    private void StartKnife(bool heavy)
    {
        if (Time.time > comboUntil) comboStep = 0;
        knifeHeavy = heavy;
        knifeMove = heavy ? 2 : comboStep % 2;
        comboStep++;
        comboUntil = Time.time + 0.9f;
        knifeDuration = heavy ? 0.5f : 0.3f;
        knifeHitAt = heavy ? 0.45f : 0.38f;
        knifeHitDone = false;
        knifeT = 0.0001f;
        nextMelee = Time.time + (heavy ? 0.75f : knife != null ? knife.meleeCooldown : 0.45f);
        AudioService.Play2D(knife != null && knife.swingSound != null ? knife.swingSound : meleeSound);
        if (knife != null && knife.lunge > 0f && FindMeleeTarget(knife.meleeRange + 1.2f, out RaycastHit near) && Damage.Find(near.collider) != null)
        {
            Vector3 flat = motor.ViewCamera.transform.forward;
            flat.y = 0f;
            motor.AddImpulse(flat.normalized * knife.lunge);
        }
    }

    private void KnifeHit()
    {
        float range = knife != null ? knife.meleeRange : 1.9f;
        if (!FindMeleeTarget(range, out RaycastHit hit)) return;
        Transform eye = motor.ViewCamera.transform;
        IDamageable target = Damage.Find(hit.collider);
        if (target == null)
        {
            // Steel on a wall: sparks and a jolt.
            ImpactEffects.Hit(hit, false);
            CameraShake.Add(0.12f);
            return;
        }
        float damage = knife != null ? (knifeHeavy ? knife.meleeHeavyDamage : knife.meleeDamage * (comboStep % 3 == 0 ? 1.4f : 1f)) : 35f;
        damage *= PlayerModifiers.Knife * PlayerModifiers.Damage;
        var enemy = hit.collider.GetComponentInParent<EnemyBrain>();
        bool backstab = enemy != null && IsBackstab(enemy);
        if (backstab && knife != null) damage *= knife.backstabMultiplier;
        bool wasAlive = target.Alive;
        var info = new DamageInfo(damage, DamageType.Melee, gameObject, hit.point, eye.forward, knifeHeavy ? 6f : 3f)
        {
            Stagger = knifeHeavy || backstab ? 1f : 0.6f,
            Gore = knifeHeavy || backstab ? 0.9f : 0.45f,
        };
        if (Damage.Apply(hit.collider, info) <= 0f) return;
        bool kill = wasAlive && !target.Alive;
        HudController.ShowHitMarker(hit.collider.TryGetComponent(out Hitbox hb) && hb.weakPoint, kill);
        AudioService.Play2D(knife != null && knife.meleeHitSound != null ? knife.meleeHitSound : hitSound);
        if (kill) AudioService.Play2D(killSound);
        CameraShake.Add(knifeHeavy ? 0.35f : 0.22f);
        HitStop.Do(knifeHeavy || kill ? 0.09f : 0.05f);
        Vfx.Play(VfxKind.Splash, hit.point, -eye.forward, knifeHeavy ? 1f : 0.7f);
        if (kill) Killed?.Invoke(hit.collider.GetComponentInParent<Health>());
    }

    private bool FindMeleeTarget(float range, out RaycastHit best)
    {
        best = default;
        Transform eye = motor.ViewCamera.transform;
        float radius = knife != null ? knife.meleeRadius : 0.35f;
        int count = Physics.SphereCastNonAlloc(eye.position, radius, eye.forward, hits, range, GameLayers.ShotMask, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(transform) || hits[i].distance >= nearest) continue;
            // Prefer bodies over the wall behind them at the same reach.
            float score = hits[i].distance - (Damage.Find(hits[i].collider) != null ? 0.3f : 0f);
            if (score >= nearest) continue;
            nearest = score;
            best = hits[i];
        }
        return nearest < float.MaxValue;
    }

    /// <summary>An enemy that has not noticed the player, or is hit from well behind, dies to the knife.</summary>
    private bool IsBackstab(EnemyBrain enemy) =>
        IsBackstab(enemy.State, enemy.transform.forward, transform.position - enemy.transform.position);

    /// <summary>An enemy that has not spotted the player, attacked from more than 110 degrees off its facing.</summary>
    public static bool IsBackstab(EnemyState state, Vector3 enemyForward, Vector3 toAttacker)
    {
        bool unaware = state == EnemyState.Patrol || state == EnemyState.Investigate || state == EnemyState.Search;
        enemyForward.y = 0f;
        toAttacker.y = 0f;
        return unaware && Vector3.Angle(enemyForward, toAttacker) > 110f;
    }

    // ---- Grenade ----

    private void ThrowGrenade()
    {
        grenades--;
        if (grenadeTemplate == null)
        {
            Palette palette = Palette.Active;
            grenadeTemplate = Projectile.Template("Bomba", palette != null && palette.Has("Tehlike") ? palette.Get("Tehlike") : Color.red, 0.18f, grenadeModel);
        }
        Transform eye = motor.ViewCamera.transform;
        Vector3 start = eye.position + eye.forward * 0.5f + eye.right * 0.1f;
        var g = Pool.Spawn(grenadeTemplate, start, Quaternion.identity).GetComponent<Projectile>();
        g.speed = throwSpeed;
        g.gravity = -15f;
        g.explosionRadius = grenadeRadius;
        g.damage = grenadeDamage * PlayerModifiers.Damage;
        g.force = 10f;
        g.radius = 0.09f;
        g.fuse = grenadeFuse;
        g.bounce = true;
        g.impactSound = grenadeSound;
        g.bounceSound = grenadeBounceSound;
        g.Launch(start, (eye.forward + eye.up * 0.18f).normalized, gameObject, motor.Velocity * 0.5f);
        RefreshHud();
    }

    // ---- HUD ----

    /// <summary>Fills the HUD's ammo panel, slots and crosshair again (a HUD that starts late calls this).</summary>
    public void ShowOnHud() => RefreshHud();

    /// <summary>A kill made some other way (a slide kick) counts as the player's own: reflex, kill effects.</summary>
    public void ReportKill(Health victim) => Killed?.Invoke(victim);

    private void RefreshHud()
    {
        Slot slot = Active;
        if (slot == null)
        {
            HudController.HideAmmo();
            HudController.SetCrosshairGlyph(null, false);
            return;
        }
        HudController.SetCrosshairGlyph(slot.data.crosshairGlyph, slot.data.glyphFollowsSpread);
        HudController.SetWeaponIcon(slot.data.hudIcon);
        string label = slot.data.displayName.ToUpperInvariant() + (grenades > 0 ? $"   BOMBA {grenades}" : "");
        HudController.SetAmmo(slot.magazine, slot.data.infiniteAmmo ? 0 : slot.reserve, label);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < maxWeapons; i++)
        {
            if (i > 0) sb.Append("    ");
            string name = i < slots.Count ? slots[i].data.displayName : "—";
            sb.Append(i == index ? $"<b>[{i + 1}] {name}</b>" : $"{i + 1} {name}");
        }
        HudController.SetSlots(sb.ToString());
    }

    /// <summary>Random direction inside a cone of 'degrees' around forward (uniform over the disc).</summary>
    public static Vector3 SpreadDirection(Vector3 forward, Vector3 up, Vector3 right, float degrees, float u, float v)
    {
        if (degrees <= 0f) return forward;
        float angle = u * Mathf.PI * 2f;
        float radius = Mathf.Sqrt(v) * Mathf.Tan(degrees * Mathf.Deg2Rad);
        return (forward + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius).normalized;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}
