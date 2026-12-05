using UnityEngine;

/// <summary>
/// Trauma-based shake on the player camera (local rotation and offset). Add trauma 0..1;
/// it decays on its own. Players can turn shake off in the settings (Enabled).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/His/Kamera Sarsıntısı")]
public sealed class CameraShake : MonoBehaviour
{
    [Range(0f, 15f), Tooltip("En büyük dönme (derece).")] public float maxAngle = 4f;
    [Range(0f, 0.3f), Tooltip("En büyük kayma (m).")] public float maxOffset = 0.06f;
    [Range(0.1f, 5f), Tooltip("Sarsıntının sönme hızı (saniyede).")] public float decay = 1.6f;
    [Range(1f, 40f)] public float frequency = 18f;

    /// <summary>Global switch (settings: "Kamera sarsıntısı").</summary>
    public static bool Enabled = true;
    public static CameraShake Current { get; private set; }

    public float Trauma { get; private set; }
    private float seed;

    private void Awake() => seed = Random.value * 100f;
    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    /// <summary>Adds trauma (0..1) to the active camera.</summary>
    public static void Add(float trauma)
    {
        if (Current != null) Current.AddTrauma(trauma);
    }

    public void AddTrauma(float amount) => Trauma = Mathf.Clamp01(Trauma + Mathf.Max(0f, amount));

    private void LateUpdate()
    {
        Trauma = Mathf.Max(0f, Trauma - decay * Time.unscaledDeltaTime);
        float shake = Enabled ? Trauma * Trauma : 0f;
        float t = Time.unscaledTime * frequency;
        transform.localRotation = Quaternion.Euler(
            maxAngle * shake * Noise(seed, t),
            maxAngle * shake * Noise(seed + 1f, t),
            maxAngle * 0.5f * shake * Noise(seed + 2f, t));
        transform.localPosition = new Vector3(Noise(seed + 3f, t), Noise(seed + 4f, t), 0f) * (maxOffset * shake);
    }

    private static float Noise(float s, float t) => Mathf.PerlinNoise(s, t) * 2f - 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        Enabled = true;
    }
}
