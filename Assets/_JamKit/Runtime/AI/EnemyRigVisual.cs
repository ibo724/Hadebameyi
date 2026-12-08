using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses the jointed puppet (EnemyBody) in an AssetPack rigged character (CHR_AP_*): every frame
/// the character's bones copy the puppet's pose: walking, aiming, crouching, flinching, stagger and,
/// after death, the ragdoll. Hitboxes, physics and gore stay on the puppet, whose body boxes are hidden;
/// a part torn off shows its puppet box flying and hides the character's part. Turn "Karakter
/// görünümü" off to see the plain puppet.
/// </summary>
[DefaultExecutionOrder(200)] // after EnemyBody has posed the puppet
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Karakter Görünümü")]
public sealed class EnemyRigVisual : MonoBehaviour
{
    [Tooltip("Kuklayı giydiren rig'li karakter (CHR_AP_*); kemik adları Hips, Spine, Head, UpperArm_L...")] public Transform rig;
    [DisplayLabel("Karakter görünümü")] [Tooltip("Kapalıysa kutu kukla görünür, karakter gizlenir.")] public bool useRig = true;
    [Tooltip("Karakter görünürken gizlenen kukla gövde parçaları.")] public Renderer[] puppetParts = new Renderer[0];

    private EnemyBody body;
    private Transform rigHips, puppetHips;
    private Vector3 hipsOffset;
    private readonly List<(Transform puppet, Transform rig)> bones = new List<(Transform, Transform)>();

    private void Awake()
    {
        body = GetComponent<EnemyBody>();
        if (body == null || rig == null) return;
        Map(body.hips, "Hips");
        Map(body.spine, "Spine");
        Map(body.head, "Head");
        Map(body.upperArmLeft, "UpperArm_L");
        Map(body.lowerArmLeft, "LowerArm_L");
        Map(body.upperArmRight, "UpperArm_R");
        Map(body.lowerArmRight, "LowerArm_R");
        Map(body.thighLeft, "Thigh_L");
        Map(body.shinLeft, "Shin_L");
        Map(body.thighRight, "Thigh_R");
        Map(body.shinRight, "Shin_R");
        puppetHips = body.hips;
        rigHips = Find(rig, "Hips");
        if (puppetHips != null && rigHips != null) hipsOffset = Quaternion.Inverse(puppetHips.rotation) * (rigHips.position - puppetHips.position);
        foreach (Animator a in rig.GetComponentsInChildren<Animator>(true)) a.enabled = false; // the puppet drives the pose
        Show(useRig);
        body.PartLost += OnPartLost;
    }

    private void OnDestroy()
    {
        if (body != null) body.PartLost -= OnPartLost;
    }

    private void OnValidate()
    {
        if (Application.isPlaying) Show(useRig);
    }

    private void Map(Transform puppet, string rigName)
    {
        Transform r = Find(rig, rigName);
        if (puppet != null && r != null) bones.Add((puppet, r));
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    private void Show(bool on)
    {
        if (rig != null) rig.gameObject.SetActive(on);
        foreach (Renderer r in puppetParts) if (r != null) r.enabled = !on;
    }

    private void LateUpdate()
    {
        if (!useRig || rig == null || rigHips == null || puppetHips == null) return;
        // The hips follow the puppet in the world (the ragdoll carries them); the rest copy local turns.
        rigHips.SetPositionAndRotation(puppetHips.position + puppetHips.rotation * hipsOffset, puppetHips.rotation);
        foreach ((Transform puppet, Transform r) in bones)
        {
            if (puppet == puppetHips || r.localScale.x < 0.01f) continue;
            r.localRotation = puppet.localRotation;
        }
    }

    /// <summary>A part came off the puppet: hide the character's part, show the puppet box that flies away.</summary>
    private void OnPartLost(Transform puppetBone)
    {
        foreach ((Transform puppet, Transform r) in bones)
            if (puppet == puppetBone) r.localScale = Vector3.zero;
        foreach (Renderer part in puppetParts)
            if (part != null && part.transform.IsChildOf(puppetBone)) part.enabled = true;
    }
}
