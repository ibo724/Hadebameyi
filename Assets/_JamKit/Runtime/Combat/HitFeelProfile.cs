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
    [DisplayLabel("Savrulma")] [Range(0f, 3f), Tooltip("Vurulan parçanın mermi yönünde savrulma gücü.")] public float flinch = 1f;
    [DisplayLabel("Yay sertliği")] [Range(1f, 30f), Tooltip("Savrulan parçanın geri dönme hızı (yay sertliği).")] public float flinchSpring = 14f;
    [DisplayLabel("Yay sönümü")] [Range(0f, 1f), Tooltip("Yay sönümü: 0 sallanır, 1 sallanmadan döner.")] public float flinchDamping = 0.45f;
    [DisplayLabel("Sendeleme eşiği")] [Min(0f), Tooltip("Silahın sendeletme gücü bu eşiğe birikince düşman sendeler ve saldırısı kesilir.")] public float staggerThreshold = 1f;
    [DisplayLabel("Sendelemenin sönmesi")] [Min(0f), Tooltip("Sendeleme birikiminin saniyede sönmesi.")] public float staggerRecovery = 0.8f;
    [DisplayLabel("Sendeleme süresi")] [Min(0f), Tooltip("Sendeleme süresi (sn).")] public float staggerSeconds = 0.7f;
    [DisplayLabel("Geri itme")] [Min(0f), Tooltip("Geri itme çarpanı (silah kuvveti × bu, m/sn).")] public float knockback = 0.35f;

    [Header("Ölüm ve ceset")]
    [DisplayLabel("Ceset itkisi")] [Min(0f), Tooltip("Öldüren vuruşun cesede verdiği itki çarpanı (pompalı ve magnum fırlatır).")] public float ragdollForce = 1f;
    [DisplayLabel("En az itki")] [Min(0f), Tooltip("Her cesede eklenen en küçük itki (m/sn).")] public float ragdollMinPush = 1.5f;
    [DisplayLabel("En çok ceset")] [Min(1), Tooltip("Sahnede kalan en çok ceset; fazlası eskiden başlayarak çözülür.")] public int maxCorpses = 14;
    [DisplayLabel("Ceset ömrü")] [Min(0f), Tooltip("Ceset bu kadar saniye sonra çözülür (0 = kalır).")] public float corpseLife;

    [Header("Kan")]
    [DisplayLabel("Kan rengi")] public Color bloodColor = new Color(0.42f, 0.02f, 0.03f);
    [DisplayLabel("Kan miktarı")] [Range(0f, 3f), Tooltip("Fışkıran damla miktarı çarpanı (0 = kan yok).")] public float bloodAmount = 1f;
    [DisplayLabel("Leke mesafesi")] [Min(0f), Tooltip("Mermi bu kadar metre içinde duvara ya da yere değerse arkasına kan sıçrar.")] public float splatterDistance = 3.5f;
    [DisplayLabel("Leke boyu")] [Range(0f, 3f), Tooltip("Duvar ve yer lekelerinin boyut çarpanı.")] public float splatterSize = 1f;
    [DisplayLabel("Leke ömrü")] [Min(0f), Tooltip("Kan lekesi ömrü (sn; 0 = havuz dolana kadar kalır).")] public float decalLife;
    [DisplayLabel("Kan gölü çapı")] [Min(0f), Tooltip("Ceset altındaki kan gölünün en büyük çapı (m).")] public float poolSize = 1.6f;

    [Header("Parçalanma")]
    [DisplayLabel("Kafa parçalanma eşiği")] [Range(0f, 1.01f), Tooltip("Öldüren kafa vuruşu bu kan gücündeyse kafa parçalanır (1,01 = hiç). Silahların 'kan' değeriyle karşılaştırılır.")]
    public float headGibGore = 0.7f;
    [DisplayLabel("Uzuv kopma eşiği")] [Range(0f, 1.01f), Tooltip("Öldüren kol / bacak vuruşu bu kan gücündeyse uzuv kopar.")] public float limbSeverGore = 0.85f;
    [DisplayLabel("Patlamada kopan uzuv")] [Range(0, 4), Tooltip("Patlamada kopabilecek en çok uzuv.")] public int explosionLimbs = 2;
    [DisplayLabel("Parça sayısı")] [Range(0, 40), Tooltip("Kafa parçalanınca saçılan parça sayısı.")] public int gibChunks = 12;
    [DisplayLabel("Parça ömrü")] [Min(0f), Tooltip("Parçaların yerde kalma süresi (sn).")] public float gibLife = 25f;
    [DisplayLabel("Parçalanma sesi")] [Tooltip("Kafa parçalanınca ya da uzuv kopunca çalan ses.")] public SoundCue gibSound;

    [Header("Oyuncu")]
    [DisplayLabel("Kanlı ekran gücü")] [Range(0f, 1f), Tooltip("Yaralanınca ekran kenarındaki kanın gücü.")] public float damageVignette = 0.75f;
    [DisplayLabel("Düşük can eşiği")] [Range(0f, 1f), Tooltip("Can bu oranın altına inince kalp atışı ve nabız gibi kızaran kenar.")] public float lowHealth = 0.3f;
    [DisplayLabel("Kalp atışı sesi")] public SoundCue heartbeat;
    [DisplayLabel("Hit-stop çarpanı")] [Range(0f, 3f), Tooltip("Silahların isabet / öldürme zaman durmasının çarpanı.")] public float hitStopScale = 1f;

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
