using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Blood and body bits, tuned by HitFeelProfile: directional spray and mist, splatter on the wall or
/// floor behind the victim, pools under corpses, flying chunks and spurting stumps. Pooled.
/// </summary>
public static class Gore
{
    private const int ChunkCount = 48;
    private static ParticleSystem spray, mist, spurt;
    private static Material particleMaterial, chunkMaterial;
    private static readonly Queue<Rigidbody> chunks = new Queue<Rigidbody>();
    private static readonly List<(Rigidbody body, float until)> liveChunks = new List<(Rigidbody, float)>();
    private static readonly List<(Transform at, Vector3 localDirection, float until, float next)> spurts = new List<(Transform, Vector3, float, float)>();

    private static HitFeelProfile P => HitFeelProfile.Active;

    /// <summary>A bullet or blade through flesh: spray out of the exit side, a puff back at the shooter, splatter behind.</summary>
    public static void Bleed(Vector3 point, Vector3 direction, float power)
    {
        if (!Application.isPlaying || P.bloodAmount <= 0f) return;
        Ensure();
        power = Mathf.Clamp(power, 0.1f, 2f);
        if (direction.sqrMagnitude < 1e-4f) direction = Vector3.up;
        direction.Normalize();
        Emit(spray, point, direction, Mathf.RoundToInt((8f + 26f * power) * P.bloodAmount), 1f + power);
        Emit(mist, point, direction, Mathf.RoundToInt((2f + 5f * power) * P.bloodAmount), 1f);
        Emit(spray, point, -direction + Vector3.up * 0.3f, Mathf.RoundToInt(4f * power * P.bloodAmount), 0.6f);
        Splatter(point, direction, power);
    }

    /// <summary>A head coming apart: a big burst of blood and chunks flying with the bullet.</summary>
    public static void Burst(Vector3 point, Vector3 direction, float power)
    {
        if (!Application.isPlaying) return;
        Ensure();
        Vector3 up = (direction + Vector3.up * 0.6f).normalized;
        Emit(spray, point, up, Mathf.RoundToInt(70f * P.bloodAmount * power), 2.2f);
        Emit(mist, point, up, Mathf.RoundToInt(16f * P.bloodAmount), 2f);
        Chunks(point, direction * 4f * power + Vector3.up * 2.5f, P.gibChunks);
        Splatter(point, direction, 1.6f * power);
        Splatter(point, (direction + Random.insideUnitSphere * 0.5f).normalized, power);
    }

    /// <summary>Blood on whatever is behind the hit, plus drips on the floor below.</summary>
    public static void Splatter(Vector3 point, Vector3 direction, float power)
    {
        if (!Application.isPlaying || P.bloodAmount <= 0f) return;
        float reach = P.splatterDistance * Mathf.Lerp(0.6f, 1.2f, Mathf.Clamp01(power));
        Vector3 spread = (direction + Random.insideUnitSphere * 0.15f).normalized;
        if (Physics.Raycast(point, spread, out RaycastHit wall, reach, GameLayers.SightMask, QueryTriggerInteraction.Ignore))
        {
            float size = Mathf.Lerp(0.35f, 1.3f, Mathf.Clamp01(power)) * P.splatterSize * Mathf.Lerp(1.2f, 0.7f, wall.distance / reach);
            Decals.Spawn(DecalKind.BloodSpray, wall.point, wall.normal, size, P.decalLife, Parent(wall));
        }
        if (Random.value < 0.4f + power * 0.4f
            && Physics.Raycast(point + Random.insideUnitSphere * 0.3f, Vector3.down, out RaycastHit floor, 3f, GameLayers.SightMask, QueryTriggerInteraction.Ignore))
            Decals.Spawn(DecalKind.Blood, floor.point, floor.normal, Random.Range(0.2f, 0.45f) * P.splatterSize, P.decalLife, Parent(floor));
    }

    /// <summary>A pool of blood under a corpse; the caller grows its size.</summary>
    public static DecalProjector Pool(Vector3 point)
    {
        if (!Application.isPlaying || P.bloodAmount <= 0f) return null;
        if (!Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 2.5f, GameLayers.SightMask, QueryTriggerInteraction.Ignore))
            return null;
        return Decals.Spawn(DecalKind.BloodPool, floor.point, floor.normal, 0.1f, P.decalLife, Parent(floor));
    }

    /// <summary>Bits of flesh with physics; they rest on the floor for HitFeelProfile.gibLife seconds.</summary>
    public static void Chunks(Vector3 point, Vector3 velocity, int count)
    {
        if (!Application.isPlaying) return;
        Ensure();
        for (int i = 0; i < count; i++)
        {
            Rigidbody body = chunks.Dequeue();
            chunks.Enqueue(body);
            liveChunks.RemoveAll(c => c.body == body);
            body.gameObject.SetActive(true);
            body.transform.SetPositionAndRotation(point + Random.insideUnitSphere * 0.12f, Random.rotation);
            body.transform.localScale = Vector3.one * Random.Range(0.04f, 0.11f);
            body.linearVelocity = velocity + Random.insideUnitSphere * 3.5f;
            body.angularVelocity = Random.insideUnitSphere * 20f;
            liveChunks.Add((body, Time.time + P.gibLife));
        }
    }

    /// <summary>Blood pumping out of a stump in short spurts for a few seconds; follows the transform.</summary>
    public static void Spurt(Transform at, Vector3 localDirection, float seconds)
    {
        if (!Application.isPlaying || at == null || P.bloodAmount <= 0f) return;
        Ensure();
        spurts.Add((at, localDirection.normalized, Time.time + seconds, 0f));
    }

    /// <summary>Called every frame by VfxHost.</summary>
    public static void Tick()
    {
        for (int i = liveChunks.Count - 1; i >= 0; i--)
        {
            if (liveChunks[i].body == null) { liveChunks.RemoveAt(i); continue; }
            if (Time.time < liveChunks[i].until) continue;
            liveChunks[i].body.gameObject.SetActive(false);
            liveChunks.RemoveAt(i);
        }
        for (int i = spurts.Count - 1; i >= 0; i--)
        {
            (Transform at, Vector3 local, float until, float next) = spurts[i];
            if (at == null || Time.time > until) { spurts.RemoveAt(i); continue; }
            if (Time.time < next) continue;
            // Heartbeat rhythm, weaker as it bleeds out.
            float left = (until - Time.time) / 3f;
            Emit(spurt, at.position, at.TransformDirection(local), Mathf.RoundToInt(Mathf.Lerp(3f, 12f, left) * P.bloodAmount), Mathf.Lerp(0.6f, 1.4f, left));
            spurts[i] = (at, local, until, Time.time + Random.Range(0.18f, 0.32f));
        }
    }

    private static void Emit(ParticleSystem ps, Vector3 point, Vector3 direction, int count, float speed)
    {
        if (ps == null || count <= 0) return;
        ps.transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction));
        var main = ps.main;
        Color c = P.bloodColor;
        main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.black, 0.45f));
        var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
        for (int i = 0; i < count; i++)
        {
            emit.velocity = (direction + Random.insideUnitSphere * 0.45f).normalized * Random.Range(1.5f, 6f) * speed;
            ps.Emit(emit, 1);
        }
    }

    private static Transform Parent(RaycastHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        return body != null && !body.isKinematic ? hit.collider.transform : null;
    }

    private static void Ensure()
    {
        if (spray != null) return;
        particleMaterial = new Material(VfxConfig.Find("Universal Render Pipeline/Particles/Unlit"));
        particleMaterial.SetFloat("_Surface", 1f);
        particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        particleMaterial.SetOverrideTag("RenderType", "Transparent");
        particleMaterial.renderQueue = 3000;
        particleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        particleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        particleMaterial.SetInt("_ZWrite", 0);
        spray = Make("Kan_Damla", 0.35f, 0.8f, 0.02f, 0.06f, 1.6f, true);
        mist = Make("Kan_Sis", 0.15f, 0.35f, 0.12f, 0.35f, 0.15f, false);
        spurt = Make("Kan_Fiskirma", 0.4f, 0.7f, 0.025f, 0.05f, 1.4f, true);

        chunkMaterial = new Material(VfxConfig.Find("Jam/Matte"));
        chunkMaterial.SetColor("_BaseColor", Color.Lerp(P.bloodColor, new Color(0.55f, 0.3f, 0.28f), 0.35f));
        for (int i = 0; i < ChunkCount; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Et_Parcasi";
            go.layer = GameLayers.Ragdoll;
            go.transform.SetParent(VfxHost.Root, false);
            go.GetComponent<Renderer>().sharedMaterial = chunkMaterial;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.linearDamping = 0.4f;
            body.angularDamping = 1f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            go.SetActive(false);
            chunks.Enqueue(body);
        }
    }

    private static ParticleSystem Make(string name, float lifeMin, float lifeMax, float sizeMin, float sizeMax, float gravity, bool stretch)
    {
        var go = new GameObject("Vfx_" + name);
        go.transform.SetParent(VfxHost.Root, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1200;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.04f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, stretch ? AnimationCurve.Linear(0f, 1f, 1f, 0.5f) : AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(stretch ? 1f : 0.7f, 0f), new GradientAlphaKey(stretch ? 1f : 0.4f, 0.5f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var collision = ps.collision;
        if (stretch)
        {
            // Droplets stop on the floor and walls instead of falling through.
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.collidesWith = GameLayers.SightMask;
            collision.dampen = 0.9f;
            collision.bounce = 0.05f;
            collision.lifetimeLoss = 0.6f;
        }
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (stretch)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.04f;
            renderer.lengthScale = 1.2f;
        }
        return ps;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        spray = mist = spurt = null;
        chunks.Clear();
        liveChunks.Clear();
        spurts.Clear();
    }
}
