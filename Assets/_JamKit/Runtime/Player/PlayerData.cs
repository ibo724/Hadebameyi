using UnityEngine;

/// <summary>Movement and camera tuning for the first-person player. Safe to edit in Play mode.</summary>
[CreateAssetMenu(fileName = "PlayerData_Yeni", menuName = "Hadebameyi/Oyuncu Ayarları")]
public sealed class PlayerData : ScriptableObject
{
    [Header("Hareket")]
    [Min(0.1f), Tooltip("Yürüme hızı (m/sn).")] public float walkSpeed = 3.5f;
    [Min(0.1f), Tooltip("Koşma hızı (m/sn).")] public float sprintSpeed = 6f;
    [Min(0.1f), Tooltip("Çömelik yürüme hızı (m/sn).")] public float crouchSpeed = 1.8f;
    [Min(0.1f), Tooltip("Yerde hızlanma (m/sn²). Büyük değer = daha keskin dönüş.")] public float groundAcceleration = 45f;
    [Min(0f), Tooltip("Havada hızlanma (m/sn²). 0 = havada yön değişmez.")] public float airAcceleration = 12f;

    [Header("Zıplama ve yerçekimi")]
    [Range(0f, 3f), Tooltip("Zıplama yüksekliği (m). Kütüphanedeki 1 m bloklara çıkmak için en az 1,05.")] public float jumpHeight = 1.1f;
    [Range(-60f, -1f), Tooltip("Yerçekimi (m/sn²).")] public float gravity = -22f;
    [Range(0f, 0.4f), Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre (sn).")] public float coyoteTime = 0.12f;
    [Range(0f, 0.4f), Tooltip("Yere değmeden basılan zıplamanın hatırlandığı süre (sn).")] public float jumpBuffer = 0.12f;

    [Header("Gövde")]
    [Range(1.2f, 2.4f), Tooltip("Ayaktayken boy (m).")] public float standHeight = 1.8f;
    [Range(0.6f, 1.6f), Tooltip("Çömelikken boy (m). Kütüphane tünelleri 1,1 m.")] public float crouchHeight = 1.0f;
    [Range(0.15f, 0.6f), Tooltip("Gövde yarıçapı (m).")] public float radius = 0.3f;
    [Range(0.5f, 0.98f), Tooltip("Göz yüksekliği / boy oranı.")] public float eyeRatio = 0.9f;
    [Min(1f), Tooltip("Çömelme geçiş hızı.")] public float crouchLerp = 10f;
    [Range(0f, 0.6f), Tooltip("Basamak yüksekliği (m).")] public float stepOffset = 0.3f;
    [Range(20f, 60f), Tooltip("Çıkılabilen en dik eğim (derece).")] public float slopeLimit = 45f;

    [Header("Kamera")]
    [Range(50f, 100f), Tooltip("Dikey görüş açısı (derece).")] public float fieldOfView = 75f;
    [Range(0f, 15f), Tooltip("Koşarken görüş açısı artışı.")] public float sprintFovKick = 6f;
    [Range(0f, 0.1f), Tooltip("Kafa sallanması genliği (m).")] public float headBobAmount = 0.035f;
    [Range(0.5f, 4f), Tooltip("Metre başına adım sayısı (kafa sallanması ve ayak sesi).")] public float stepsPerMeter = 1.4f;
    [Range(0f, 0.3f), Tooltip("Sert inişte kameranın çökmesi (m).")] public float landingDip = 0.08f;
    [Range(0f, 30f), Tooltip("Geri tepme ne hızla toparlanır (derece/sn).")] public float kickRecovery = 12f;
    [Range(-89f, -30f)] public float minPitch = -85f;
    [Range(30f, 89f)] public float maxPitch = 85f;

    [Header("Güvenlik")]
    [Tooltip("Doğma noktasının bu kadar altına düşen oyuncu geri döner (m).")] public float fallResetDepth = 25f;

    private static PlayerData fallback;

    /// <summary>Default values for players without an assigned asset.</summary>
    public static PlayerData Default
    {
        get
        {
            if (fallback == null)
            {
                fallback = CreateInstance<PlayerData>();
                fallback.hideFlags = HideFlags.HideAndDontSave;
            }
            return fallback;
        }
    }
}
