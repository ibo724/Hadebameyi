using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>What the viewmodel shows this frame; filled by PlayerWeapons.</summary>
public struct ViewmodelState
{
    public float AimBlend;
    public float Speed;
    public bool Sprinting;
    public bool Grounded;
    public Vector2 LookDelta;
    public float Reload;          // 0..1 progress, 0 when not reloading
    public bool ReloadOneByOne;
    public float RoundPush;       // 0..1 pulse each time a round goes in
    public float Action;          // 0..1 pump / bolt progress, 0 when idle
    public WeaponAction ActionKind;
    public float Switching;       // 1 while the weapon comes up, then 0
    public float HandsBusy;       // 1 while carrying something
    public bool HideWeapon;       // scoped
    public float Knife;           // 0..1 knife swing progress, 0 when idle
    public int KnifeMove;         // 0, 1 alternate slashes, 2 stab
}

/// <summary>
/// The first-person weapon: an overlay camera (no clipping into walls), the weapon model from the
/// AssetPack (or boxes), a spring-driven kick, sway, bob, sprint pose, reload / pump / bolt motion,
/// a randomised muzzle flash with light, world-space ejected shells, tracers and the knife.
/// </summary>
public sealed class WeaponViewmodel
{
    private readonly PlayerMotor motor;
    private Camera overlay;
    private Transform root, grip, model, knife, muzzle, eject;
    private Transform[] flashQuads = new Transform[0];
    private Light flashLight;
    private LineRenderer tracer;
    private ParticleSystem shells;
    private Material flashMaterial;
    private WeaponData data;
    private float flashUntil, tracerUntil;
    private Vector3 kickPos, kickVel;
    private Vector3 kickRot, kickRotVel;
    private Vector2 sway;
    private float bobTime;
    private readonly System.Random random = new System.Random(11);

    public WeaponViewmodel(PlayerMotor motor) => this.motor = motor;

    public bool Ready => root != null;
    public Vector3 MuzzleWorld => muzzle != null && overlay != null ? ToWorld(muzzle.position) : motor.EyePosition;

    public void Build()
    {
        Camera main = motor.ViewCamera;
        if (main == null) return;
        var go = new GameObject("ViewmodelCamera");
        go.transform.SetParent(main.transform, false);
        overlay = go.AddComponent<Camera>();
        overlay.clearFlags = CameraClearFlags.Depth;
        overlay.cullingMask = GameLayers.Bit(GameLayers.Viewmodel);
        overlay.nearClipPlane = 0.01f;
        overlay.farClipPlane = 5f;
        overlay.fieldOfView = 55f;
        var extra = overlay.GetUniversalAdditionalCameraData();
        extra.renderType = CameraRenderType.Overlay;
        extra.renderShadows = false;
        main.GetUniversalAdditionalCameraData().cameraStack.Add(overlay);
        main.cullingMask &= ~GameLayers.Bit(GameLayers.Viewmodel);
        root = new GameObject("Viewmodel").transform;
        root.SetParent(go.transform, false);

        tracer = new GameObject("Iz").AddComponent<LineRenderer>();
        tracer.transform.SetParent(motor.transform, false);
        tracer.positionCount = 2;
        tracer.widthCurve = AnimationCurve.Linear(0f, 0.012f, 1f, 0.03f);
        tracer.material = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.enabled = false;

        flashLight = new GameObject("NamluIsigi").AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.range = 7f;
        flashLight.enabled = false;
        flashLight.transform.SetParent(main.transform, false);
        flashLight.transform.localPosition = new Vector3(0.2f, -0.1f, 0.8f);

        flashMaterial = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        shells = BuildShells();
    }

    /// <summary>Builds the model for a weapon (and keeps the knife model ready).</summary>
    public void SetWeapon(WeaponData d, WeaponData knifeData)
    {
        if (root == null) return;
        data = d;
        if (grip != null) Object.Destroy(grip.gameObject);
        grip = new GameObject("Kabza").transform;
        grip.SetParent(root, false);
        grip.localPosition = new Vector3(0f, -0.4f, 0.3f);
        model = d != null && d.model != null ? Instantiate(d.model, grip) : BuildBoxes(d, grip);
        muzzle = new GameObject("Namlu").transform;
        muzzle.SetParent(grip, false);
        muzzle.localPosition = d != null && d.model != null ? d.muzzlePoint : new Vector3(0f, 0.02f, (d != null ? d.modelSize.x * 0.5f + d.modelSize.y : 0.5f) + 0.05f);
        eject = new GameObject("Kovan").transform;
        eject.SetParent(grip, false);
        eject.localPosition = d != null ? d.ejectPoint : Vector3.zero;
        BuildFlash(d);
        Color tint = d != null ? d.tracerColor : Color.white;
        flashLight.color = tint;
        tracer.startColor = tracer.endColor = tint;
        tracer.material.SetColor("_BaseColor", tint * 1.5f);

        if (knife == null && knifeData != null && knifeData.model != null)
        {
            knife = new GameObject("Bicak").transform;
            knife.SetParent(root, false);
            Instantiate(knifeData.model, knife);
            knife.gameObject.SetActive(false);
        }
    }

    public void OnFire(WeaponData d, Vector3 end, bool showTracer)
    {
        // Spring impulses: the kick is fast and returns by itself.
        kickVel += new Vector3(0f, d.kickBack * 4f, -d.kickBack * 70f);
        kickRotVel += new Vector3(-d.kickRotation * 30f, ((float)random.NextDouble() * 2f - 1f) * d.kickRotation * 6f,
            ((float)random.NextDouble() * 2f - 1f) * d.kickRotation * 9f);
        flashUntil = Time.time + 0.045f;
        foreach (Transform q in flashQuads)
        {
            q.localRotation = Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 360f) * q.localRotation;
            float s = d.flashScale * (0.8f + (float)random.NextDouble() * 0.5f);
            q.localScale = new Vector3(0.12f * s, 0.12f * s, 1f);
        }
        flashLight.intensity = 4f * d.flashScale;
        if (d.shellEject && shells != null && eject != null)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = ToWorld(eject.position),
                velocity = motor.ViewCamera.transform.right * (2f + (float)random.NextDouble()) + Vector3.up * (1.5f + (float)random.NextDouble()) + motor.Velocity,
                rotation3D = new Vector3((float)random.NextDouble() * 360f, (float)random.NextDouble() * 360f, 0f),
                angularVelocity3D = new Vector3(720f, 360f, 0f),
            };
            shells.Emit(emit, 1);
        }
        if (showTracer)
        {
            tracer.SetPosition(0, MuzzleWorld);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            tracerUntil = Time.time + d.tracerLife;
        }
    }

    public void Animate(ViewmodelState s, float dt)
    {
        if (grip == null || data == null) return;
        // Critically damped springs pull the kick back to rest.
        Spring(ref kickPos, ref kickVel, 220f, 0.7f, dt);
        Spring(ref kickRot, ref kickRotVel, 180f, 0.6f, dt);
        sway = Vector2.Lerp(sway, -s.LookDelta * data.swayAmount * 0.0025f, 1f - Mathf.Exp(-10f * dt));
        float aim = s.AimBlend;
        float bob = s.Grounded ? Mathf.Clamp01(s.Speed / 6f) * data.bobAmount : 0f;
        bobTime += dt * (s.Sprinting ? 11f : 8f) * (bob > 0.01f ? 1f : 0f);

        Vector3 pos = Vector3.Lerp(data.hipPosition, data.aimPosition, aim);
        pos += new Vector3(Mathf.Sin(bobTime) * 0.012f, -Mathf.Abs(Mathf.Cos(bobTime)) * 0.012f, 0f) * bob * (1f - aim * 0.75f);
        pos += new Vector3(sway.x, sway.y, 0f) * (1f - aim * 0.7f);
        pos += kickPos * (1f - aim * 0.6f);
        float reloadArc = Mathf.Sin(s.Reload * Mathf.PI);
        float actionArc = Mathf.Sin(s.Action * Mathf.PI);
        float knifeOut = s.Knife > 0f ? Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(s.Knife * 1.2f) * Mathf.PI) * 2f) : 0f;
        pos += Vector3.down * (0.10f * reloadArc + 0.35f * s.Switching + 0.45f * s.HandsBusy + 0.4f * knifeOut);
        if (s.ActionKind == WeaponAction.Pump) pos += new Vector3(0f, -0.01f, -0.05f) * actionArc;
        if (s.ReloadOneByOne) pos += new Vector3(-0.02f, 0.01f, 0.03f) * s.RoundPush;

        // Aiming, the kick barely lifts the sights (it would hide the target) and stays a small shiver.
        Vector3 euler = new Vector3(kickRot.x * (1f - aim * 0.8f), kickRot.y, kickRot.z);
        euler += new Vector3(sway.y * 300f, -sway.x * 300f, -sway.x * 200f) * (1f - aim * 0.7f);
        euler += s.ReloadOneByOne ? new Vector3(-10f, 0f, 35f) * reloadArc : new Vector3(25f, 0f, 15f) * reloadArc;
        if (s.ActionKind == WeaponAction.Bolt) euler += new Vector3(-6f, 8f, 25f) * actionArc;
        if (s.ActionKind == WeaponAction.Pump) euler += new Vector3(-4f, 0f, 6f) * actionArc;
        if (s.Sprinting && aim < 0.1f) euler += new Vector3(8f, -28f, 12f);
        grip.localPosition = Vector3.Lerp(grip.localPosition, pos, 1f - Mathf.Exp(-20f * dt));
        grip.localRotation = Quaternion.Slerp(grip.localRotation, Quaternion.Euler(euler), 1f - Mathf.Exp(-20f * dt));
        model.gameObject.SetActive(!s.HideWeapon);

        AnimateKnife(s);
        bool flash = Time.time < flashUntil && !s.HideWeapon;
        foreach (Transform q in flashQuads) q.gameObject.SetActive(flash);
        flashLight.enabled = Time.time < flashUntil;
        if (tracer.enabled)
        {
            if (Time.time > tracerUntil) tracer.enabled = false;
            else tracer.widthMultiplier = Mathf.Clamp01((tracerUntil - Time.time) / Mathf.Max(0.02f, data.tracerLife)) * 1.6f;
        }
    }

    private void AnimateKnife(ViewmodelState s)
    {
        if (knife == null) return;
        bool on = s.Knife > 0f;
        if (knife.gameObject.activeSelf != on) knife.gameObject.SetActive(on);
        if (!on) return;
        float t = Mathf.Clamp01(s.Knife);
        float strike = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.55f, t));
        if (s.KnifeMove == 2)
        {
            // Stab: draw back, then thrust straight ahead.
            float back = Mathf.Sin(Mathf.InverseLerp(0f, 0.3f, t) * Mathf.PI * 0.5f) * (1f - strike);
            knife.localPosition = new Vector3(0.12f, -0.16f, 0.25f) + new Vector3(0f, 0f, -0.12f * back + 0.32f * strike);
            knife.localRotation = Quaternion.Euler(8f - 10f * strike, -4f, -15f);
        }
        else
        {
            // Slash across the screen, alternating direction.
            float dir = s.KnifeMove == 0 ? 1f : -1f;
            float sweep = Mathf.Lerp(55f, -55f, strike) * dir;
            knife.localPosition = new Vector3(0.1f * dir * (1f - 2f * strike), -0.14f + 0.05f * Mathf.Sin(strike * Mathf.PI), 0.38f);
            knife.localRotation = Quaternion.Euler(10f, sweep, -70f * dir + 40f * strike * dir);
        }
    }

    private static void Spring(ref Vector3 x, ref Vector3 v, float stiffness, float damping, float dt)
    {
        float c = 2f * Mathf.Sqrt(stiffness) * damping;
        v += (-stiffness * x - c * v) * dt;
        x += v * dt;
    }

    /// <summary>Viewmodel-camera space position to the world point under it at the same screen spot.</summary>
    private Vector3 ToWorld(Vector3 viewmodelPosition)
    {
        Vector3 vp = overlay.WorldToViewportPoint(viewmodelPosition);
        return motor.ViewCamera.ViewportToWorldPoint(new Vector3(vp.x, vp.y, Mathf.Max(0.3f, vp.z)));
    }

    private Transform Instantiate(GameObject prefab, Transform parent)
    {
        GameObject go = Object.Instantiate(prefab, parent, false);
        go.name = prefab.name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        foreach (MonoBehaviour b in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.Destroy(b);
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = GameLayers.Viewmodel;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        return go.transform;
    }

    private Transform BuildBoxes(WeaponData d, Transform parent)
    {
        var holder = new GameObject("Kutular").transform;
        holder.SetParent(parent, false);
        Color bodyColor = d != null ? d.bodyColor : Color.gray, accentColor = d != null ? d.accentColor : Color.white;
        float length = d != null ? d.modelSize.x : 0.45f, barrel = d != null ? d.modelSize.y : 0.25f;
        Material body = Flat(bodyColor), accent = Flat(accentColor);
        Part(holder, new Vector3(0f, 0.04f, length * 0.25f), new Vector3(0.07f, 0.1f, length), body);
        Part(holder, new Vector3(0f, 0.06f, length * 0.75f + barrel * 0.5f), new Vector3(0.035f, 0.035f, barrel), body);
        Part(holder, new Vector3(0f, -0.04f, 0f), new Vector3(0.055f, 0.13f, 0.06f), accent).localRotation = Quaternion.Euler(-15f, 0f, 0f);
        Part(holder, new Vector3(0f, -0.04f, length * 0.35f), new Vector3(0.045f, 0.12f, 0.07f), accent);
        return holder;
    }

    private static Transform Part(Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(go.GetComponent<Collider>());
        go.layer = GameLayers.Viewmodel;
        go.transform.SetParent(parent, false);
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

    private void BuildFlash(WeaponData d)
    {
        Color c = d != null ? d.tracerColor : Color.white;
        flashMaterial.SetColor("_BaseColor", c * 2.5f);
        var list = new Transform[3];
        for (int i = 0; i < list.Length; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.layer = GameLayers.Viewmodel;
            q.transform.SetParent(muzzle, false);
            // Three crossed quads read as a star from the front and as a flame from the side.
            q.transform.localRotation = i == 0 ? Quaternion.identity : Quaternion.Euler(0f, 90f, i * 60f);
            q.transform.localPosition = new Vector3(0f, 0f, i == 0 ? 0f : 0.05f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = flashMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.SetActive(false);
            list[i] = q.transform;
        }
        flashQuads = list;
    }

    private ParticleSystem BuildShells()
    {
        var go = new GameObject("Kovanlar");
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = 1.6f;
        main.startSpeed = 0f;
        main.startSize3D = true;
        main.startSizeX = 0.012f;
        main.startSizeY = 0.012f;
        main.startSizeZ = 0.035f;
        main.startRotation3D = true;
        main.gravityModifier = 1.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;
        Palette p = Palette.Active;
        main.startColor = p != null && p.Has("Vurgu") ? p.Get("Vurgu") : new Color(0.85f, 0.7f, 0.35f);
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.bounce = 0.35f;
        collision.dampen = 0.4f;
        collision.lifetimeLoss = 0f;
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        renderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(cube);
        var m = new Material(VfxConfig.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", Color.white);
        renderer.sharedMaterial = m;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }
}
