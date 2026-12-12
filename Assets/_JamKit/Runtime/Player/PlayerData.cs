using UnityEngine;

/// <summary>Movement and camera tuning for the first-person player. Safe to edit in Play mode.</summary>
[CreateAssetMenu(fileName = "PlayerData_Yeni", menuName = "Hadebameyi/Oyuncu Ayarları")]
public sealed class PlayerData : ScriptableObject
{
    [Header("Hareket")]
    [DisplayLabel("Yürüme hızı")] [Min(0.1f), Tooltip("Yürüme hızı (m/sn).")] public float walkSpeed = 3.5f;
    [DisplayLabel("Koşma hızı")] [Min(0.1f), Tooltip("Koşma hızı (m/sn).")] public float sprintSpeed = 6f;
    [DisplayLabel("Çömelik hız")] [Min(0.1f), Tooltip("Çömelik yürüme hızı (m/sn).")] public float crouchSpeed = 1.8f;
    [DisplayLabel("Yerde hızlanma")] [Min(0.1f), Tooltip("Yerde hızlanma (m/sn²). Büyük değer = daha keskin dönüş.")] public float groundAcceleration = 45f;
    [DisplayLabel("Havada hızlanma")] [Min(0f), Tooltip("Havada hızlanma (m/sn²). 0 = havada yön değişmez.")] public float airAcceleration = 12f;

    [Header("Zıplama ve yerçekimi")]
    [DisplayLabel("Zıplama yüksekliği")] [Range(0f, 3f), Tooltip("Zıplama yüksekliği (m). Kütüphanedeki 1 m bloklara çıkmak için en az 1,05.")] public float jumpHeight = 1.1f;
    [DisplayLabel("Yerçekimi")] [Range(-60f, -1f), Tooltip("Yerçekimi (m/sn²).")] public float gravity = -22f;
    [DisplayLabel("Kenar affı (sn)")] [Range(0f, 0.4f), Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre (sn).")] public float coyoteTime = 0.12f;
    [DisplayLabel("Zıplama hafızası (sn)")] [Range(0f, 0.4f), Tooltip("Yere değmeden basılan zıplamanın hatırlandığı süre (sn).")] public float jumpBuffer = 0.12f;

    [Header("Kayma (koşarken çömel)")]
    [DisplayLabel("Kayma itişi")] [Range(0f, 6f), Tooltip("Koşarken çömelince hıza eklenen itiş (m/sn). 0 = kayma yok.")] public float slideBoost = 2.5f;
    [DisplayLabel("Kayma sürtünmesi")] [Min(0.5f), Tooltip("Kayarken yavaşlama (m/sn²). Büyük değer = kısa kayma.")] public float slideFriction = 7f;
    [DisplayLabel("Kayma bitiş hızı")] [Min(0.5f), Tooltip("Hız bunun altına inince kayma biter (m/sn).")] public float slideEndSpeed = 2.6f;
    [DisplayLabel("Kayma en uzun süre")] [Min(0.2f), Tooltip("Kayma en çok bu kadar sürer (sn).")] public float slideMaxSeconds = 1.1f;
    [DisplayLabel("Kayarken dönüş")] [Range(0f, 180f), Tooltip("Kayarken bakılan yöne dönme hızı (derece/sn).")] public float slideSteer = 50f;
    [DisplayLabel("Kayma bekleme")] [Range(0f, 3f), Tooltip("İki kayma arasındaki en az süre (sn).")] public float slideCooldown = 0.6f;
    [DisplayLabel("Kayma görüş artışı")] [Range(0f, 15f), Tooltip("Kayarken görüş açısı artışı.")] public float slideFovKick = 8f;
    [DisplayLabel("Kayma yatışı")] [Range(0f, 10f), Tooltip("Kayarken kameranın yana yatışı (derece).")] public float slideRoll = 3f;

    [Header("Gövde")]
    [DisplayLabel("Boy")] [Range(1.2f, 2.4f), Tooltip("Ayaktayken boy (m).")] public float standHeight = 1.8f;
    [DisplayLabel("Çömelik boy")] [Range(0.6f, 1.6f), Tooltip("Çömelikken boy (m). Kütüphane tünelleri 1,1 m.")] public float crouchHeight = 1.0f;
    [DisplayLabel("Gövde yarıçapı")] [Range(0.15f, 0.6f), Tooltip("Gövde yarıçapı (m).")] public float radius = 0.3f;
    [DisplayLabel("Göz yüksekliği oranı")] [Range(0.5f, 0.98f), Tooltip("Göz yüksekliği / boy oranı.")] public float eyeRatio = 0.9f;
    [DisplayLabel("Çömelme geçiş hızı")] [Min(1f), Tooltip("Çömelme geçiş hızı.")] public float crouchLerp = 10f;
    [DisplayLabel("Basamak yüksekliği")] [Range(0f, 0.6f), Tooltip("Basamak yüksekliği (m).")] public float stepOffset = 0.3f;
    [DisplayLabel("En dik eğim")] [Range(20f, 60f), Tooltip("Çıkılabilen en dik eğim (derece).")] public float slopeLimit = 45f;

    [Header("Kamera")]
    [DisplayLabel("Görüş açısı")] [Range(50f, 100f), Tooltip("Dikey görüş açısı (derece).")] public float fieldOfView = 75f;
    [DisplayLabel("Koşu görüş artışı")] [Range(0f, 15f), Tooltip("Koşarken görüş açısı artışı.")] public float sprintFovKick = 6f;
    [DisplayLabel("Kafa sallanması")] [Range(0f, 0.1f), Tooltip("Kafa sallanması genliği (m).")] public float headBobAmount = 0.035f;
    [DisplayLabel("Metre başına adım")] [Range(0.5f, 4f), Tooltip("Metre başına adım sayısı (kafa sallanması ve ayak sesi).")] public float stepsPerMeter = 1.4f;
    [DisplayLabel("İniş çökmesi")] [Range(0f, 0.3f), Tooltip("Sert inişte kameranın çökmesi (m).")] public float landingDip = 0.08f;
    [DisplayLabel("Tepme toparlanması")] [Range(0f, 30f), Tooltip("Geri tepme ne hızla toparlanır (derece/sn).")] public float kickRecovery = 12f;
    [DisplayLabel("En aşağı bakış")] [Range(-89f, -30f)] public float minPitch = -85f;
    [DisplayLabel("En yukarı bakış")] [Range(30f, 89f)] public float maxPitch = 85f;

    [Header("Güvenlik")]
    [DisplayLabel("Düşünce geri dönme derinliği")] [Tooltip("Doğma noktasının bu kadar altına düşen oyuncu geri döner (m).")] public float fallResetDepth = 25f;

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
