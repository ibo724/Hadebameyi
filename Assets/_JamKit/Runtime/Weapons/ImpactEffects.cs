using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pooled, palette-tinted bullet impacts drawn from plain geometry (a flat mark plus a few chips),
/// the same deliberate look as the Villa prototype. Characters get a short spark instead of a mark.
/// </summary>
public static class ImpactEffects
{
    private const int MarkCount = 48;
    private static readonly Queue<Transform> marks = new Queue<Transform>();
    private static Transform root;
    private static Material markMaterial, sparkMaterial;
    private static ParticleSystem sparks;

    public static Color MarkColor = new Color(0.12f, 0.13f, 0.15f);
    public static Color SparkColor = new Color(1f, 0.8f, 0.45f);

    public static void Hit(RaycastHit hit, bool character)
    {
        if (!Application.isPlaying) return; // edit-mode tests fire bullets too
        Ensure();
        if (character && hit.collider.TryGetComponent(out Hitbox armour) && armour.Armored)
        {
            // Armour and shields ring and spark.
            AudioService.Play(SurfaceAudio.Impact(hit.collider), hit.point);
            EmitSparks(hit.point, hit.normal, 14);
            return;
        }
        AudioService.Play(character ? SurfaceAudio.CharacterImpact : SurfaceAudio.Impact(hit.collider), hit.point);
        if (character && hit.collider.GetComponentInParent<EnemyBody>() != null) return; // flesh: EnemyBody bleeds instead
        EmitSparks(hit.point, hit.normal, character ? 6 : 10);
        if (character) Vfx.Play(VfxKind.Splash, hit.point, hit.normal, 0.7f);
        if (character || hit.collider.attachedRigidbody != null && !hit.collider.attachedRigidbody.isKinematic) return;
        Transform mark = marks.Dequeue();
        if (mark == null) mark = CreateMark();
        marks.Enqueue(mark);
        mark.gameObject.SetActive(true);
        mark.SetParent(hit.collider.transform, true);
        mark.position = hit.point + hit.normal * 0.01f;
        mark.rotation = Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        mark.localScale = Vector3.one;
        float size = Random.Range(0.07f, 0.11f);
        Vector3 scale = mark.lossyScale;
        mark.localScale = new Vector3(size / Mathf.Max(0.001f, scale.x), size / Mathf.Max(0.001f, scale.y), 1f / Mathf.Max(0.001f, scale.z));
    }

    /// <summary>A spray of sparks (armour coming off, a ricochet).</summary>
    public static void Sparks(Vector3 point, Vector3 normal, int count)
    {
        if (!Application.isPlaying) return;
        Ensure();
        EmitSparks(point, normal, count);
    }

    private static void EmitSparks(Vector3 point, Vector3 normal, int count)
    {
        sparks.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));
        var main = sparks.main;
        main.startColor = SparkColor;
        sparks.Emit(count);
    }

    private static void Ensure()
    {
        if (root != null) return;
        var go = new GameObject("[ImpactEffects]");
        Object.DontDestroyOnLoad(go);
        root = go.transform;
        Shader unlit = VfxConfig.Find("Universal Render Pipeline/Unlit");
        markMaterial = new Material(unlit) { color = MarkColor };
        markMaterial.SetColor("_BaseColor", MarkColor);
        markMaterial.SetFloat("_Cull", 0f);
        sparkMaterial = new Material(unlit);
        sparkMaterial.SetColor("_BaseColor", Color.white);
        disc = Disc(8);
        for (int i = 0; i < MarkCount; i++) marks.Enqueue(CreateMark());
        var sparkObject = new GameObject("Kivilcim");
        sparkObject.transform.SetParent(root, false);
        sparks = sparkObject.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.01f;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var renderer = sparkObject.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = sparkMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 3f;
    }

    private static Mesh disc;

    /// <summary>Marks parented to destroyed objects die with them, so the pool refills on demand.</summary>
    private static Transform CreateMark()
    {
        var mark = new GameObject("Iz");
        mark.transform.SetParent(root, false);
        mark.AddComponent<MeshFilter>().sharedMesh = disc;
        var r = mark.AddComponent<MeshRenderer>();
        r.sharedMaterial = markMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mark.SetActive(false);
        return mark.transform;
    }

    private static Mesh Disc(int sides)
    {
        var mesh = new Mesh { name = "ImpactDisc" };
        var vertices = new Vector3[sides + 1];
        var triangles = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            vertices[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i == sides - 1 ? 1 : i + 2;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        marks.Clear();
        root = null;
        sparks = null;
    }
}
