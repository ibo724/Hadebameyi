using UnityEngine;

/// <summary>
/// One place for how hits feel on bodies: flinch, stagger, knockback, ragdoll, blood, gibs, corpses
/// and the player's own pain feedback. Lives in Resources so every enemy reads the same file;
/// values change live in Play.
/// </summary>
[CreateAssetMenu(fileName = "JamKitHitFeel", menuName = "Hadebameyi/Vuruş Hissi Profili")]
public sealed class HitFeelProfile : ScriptableObject
{
    public const string ResourcePath = "JamKitHitFeel";

    [Header("Vurulunca tepki")]
    [Range(0f, 3f), Tooltip("Vurulan parçanın mermi yönünde savrulma gücü.")] public float flinch = 1f;
    [Range(1f, 30f), Tooltip("Savrulan parçanın geri dönme hızı (yay sertliği).")] public float flinchSpring = 14f;
    [Range(0f, 1f), Tooltip("Yay sönümü: 0 sallanır, 1 sallanmadan döner.")] public float flinchDamping = 0.45f;
    [Min(0f), Tooltip("Silahın sendeletme gücü bu eşiğe birikince düşman sendeler ve saldırısı kesilir.")] public float staggerThreshold = 1f;
    [Min(0f), Tooltip("Sendeleme birikiminin saniyede sönmesi.")] public float staggerRecovery = 0.8f;
    [Min(0f), Tooltip("Sendeleme süresi (sn).")] public float staggerSeconds = 0.7f;
    [Min(0f), Tooltip("Geri itme çarpanı (silah kuvveti × bu, m/sn).")] public float knockback = 0.35f;

    [Header("Ölüm ve ceset")]
    [Min(0f), Tooltip("Öldüren vuruşun cesede verdiği itki çarpanı (pompalı ve magnum fırlatır).")] public float ragdollForce = 1f;
    [Min(0f), Tooltip("Her cesede eklenen en küçük itki (m/sn).")] public float ragdollMinPush = 1.5f;
    [Min(1), Tooltip("Sahnede kalan en çok ceset; fazlası eskiden başlayarak çözülür.")] public int maxCorpses = 14;
    [Min(0f), Tooltip("Ceset bu kadar saniye sonra çözülür (0 = kalır).")] public float corpseLife;

    [Header("Kan")]
    public Color bloodColor = new Color(0.42f, 0.02f, 0.03f);
    [Range(0f, 3f), Tooltip("Fışkıran damla miktarı çarpanı (0 = kan yok).")] public float bloodAmount = 1f;
    [Min(0f), Tooltip("Mermi bu kadar metre içinde duvara ya da yere değerse arkasına kan sıçrar.")] public float splatterDistance = 3.5f;
    [Range(0f, 3f), Tooltip("Duvar ve yer lekelerinin boyut çarpanı.")] public float splatterSize = 1f;
    [Min(0f), Tooltip("Kan lekesi ömrü (sn; 0 = havuz dolana kadar kalır).")] public float decalLife;
    [Min(0f), Tooltip("Ceset altındaki kan gölünün en büyük çapı (m).")] public float poolSize = 1.6f;

    [Header("Parçalanma")]
    [Range(0f, 1.01f), Tooltip("Öldüren kafa vuruşu bu kan gücündeyse kafa parçalanır (1,01 = hiç). Silahların 'kan' değeriyle karşılaştırılır.")]
    public float headGibGore = 0.7f;
    [Range(0f, 1.01f), Tooltip("Öldüren kol / bacak vuruşu bu kan gücündeyse uzuv kopar.")] public float limbSeverGore = 0.85f;
    [Range(0, 4), Tooltip("Patlamada kopabilecek en çok uzuv.")] public int explosionLimbs = 2;
    [Range(0, 40), Tooltip("Kafa parçalanınca saçılan parça sayısı.")] public int gibChunks = 12;
    [Min(0f), Tooltip("Parçaların yerde kalma süresi (sn).")] public float gibLife = 25f;
    [Tooltip("Kafa parçalanınca ya da uzuv kopunca çalan ses.")] public SoundCue gibSound;

    [Header("Oyuncu")]
    [Range(0f, 1f), Tooltip("Yaralanınca ekran kenarındaki kanın gücü.")] public float damageVignette = 0.75f;
    [Range(0f, 1f), Tooltip("Can bu oranın altına inince kalp atışı ve nabız gibi kızaran kenar.")] public float lowHealth = 0.3f;
    public SoundCue heartbeat;
    [Range(0f, 3f), Tooltip("Silahların isabet / öldürme zaman durmasının çarpanı.")] public float hitStopScale = 1f;

    private static HitFeelProfile active;

    /// <summary>The project profile from Resources, or built-in defaults when the file is missing.</summary>
    public static HitFeelProfile Active
    {
        get
        {
            if (active != null) return active;
            active = Resources.Load<HitFeelProfile>(ResourcePath);
            if (active == null)
            {
                active = CreateInstance<HitFeelProfile>();
                active.hideFlags = HideFlags.DontSave;
            }
            return active;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active = null;
}
