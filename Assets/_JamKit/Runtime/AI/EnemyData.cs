using UnityEngine;

public enum EnemyAttack
{
    [InspectorName("Ateşli silah (anlık atış)")] Hitscan,
    [InspectorName("Yakın dövüş")] Melee,
    [InspectorName("Yaklaşıp patla")] Explode
}

/// <summary>Tuning for one enemy type. Make a copy and change values to get a new type without code.</summary>
[CreateAssetMenu(fileName = "ENM_Yeni", menuName = "Hadebameyi/Düşman")]
public sealed class EnemyData : ScriptableObject
{
    [DisplayLabel("Ad")] public string displayName = "Asker";
    [DisplayLabel("Can")] [Min(1f)] public float maxHealth = 100f;

    [Header("Hareket")]
    [DisplayLabel("Yürüme hızı")] [Min(0f)] public float walkSpeed = 2.2f;
    [DisplayLabel("Koşma hızı")] [Min(0f)] public float runSpeed = 4.2f;
    [DisplayLabel("Sabit (taret)")] [Tooltip("Hareket etmez (taret).")] public bool stationary;
    [DisplayLabel("Pasif (manken)")] [Tooltip("Saldırmaz, yürümez, yalnız vurulunca tepki verir (atış talimi mankeni).")] public bool passive;

    [Header("Algı")]
    [DisplayLabel("Görüş mesafesi")] [Min(1f)] public float sightRange = 20f;
    [DisplayLabel("Görüş açısı")] [Range(10f, 360f)] public float fieldOfView = 110f;
    [DisplayLabel("Tepki süresi")] [Min(0f), Tooltip("Oyuncuyu görünce tepki süresi (sn). F.E.A.R. hissi için 0,4–0,8.")] public float reaction = 0.6f;
    [DisplayLabel("Arama süresi")] [Min(0f)] public float searchSeconds = 7f;
    [DisplayLabel("Duyma")] [Min(0f), Tooltip("Duyma çarpanı (0 = sağır).")] public float hearing = 1f;
    [DisplayLabel("Haber verme yarıçapı")] [Min(0f), Tooltip("Oyuncuyu görünce bu yarıçaptaki arkadaşlarına haber verir (m).")] public float alertShareRadius = 18f;
    [DisplayLabel("Karanlıkta görme")] [Min(0f), Tooltip("Karanlıkta (Işık Bölgesi) feneri kapalı oyuncuyu ancak bu mesafeden görür (0 = karanlık fark etmez).")] public float darkSightRange = 7f;
    [DisplayLabel("Feneri fark eder")] [Tooltip("Oyuncunun feneri yüzüne tutulursa fark eder, ışığın geldiği yere bakmaya gider.")] public bool noticesFlashlight = true;
    [DisplayLabel("Haykırış: fener")] public string barkLight = "Işık! Kim var orada?";

    [Header("Tepki ve nişan")]
    [DisplayLabel("Nişan gecikmesi")] [Range(0f, 0.4f), Tooltip("Oyuncuyu bu kadar geç görür (sn): durmadan hareket eden oyuncuyu ıskalar, duranı vurur. Seçkin nişancı 0,05, er 0,15. Zorluk ölçekler.")]
    public float aimLag = 0.12f;
    [DisplayLabel("Önden nişan")] [Tooltip("Oyuncunun koşusunu tahmin edip önüne nişan alır: düz koşan vurulur, yön değiştiren kurtulur.")]
    public bool leadTarget;
    [DisplayLabel("Yana kayma")] [Range(0f, 1f), Tooltip("Siper yokken ateş ederken yana kayma isteği (0 = yerinde durur, 1 = hiç durmaz).")]
    public float strafe = 0.6f;
    [DisplayLabel("Dönüş hızı")] [Min(90f), Tooltip("Oyuncuya dönme hızı (derece/sn).")]
    public float turnSpeed = 720f;
    [DisplayLabel("İvme")] [Min(1f), Tooltip("Kalkış ve duruş ivmesi (m/sn²): yüksek = çevik, ani hareket.")]
    public float acceleration = 40f;
    [DisplayLabel("Dipçik vurur")] [Tooltip("Oyuncu dibine girerse silahın dipçiğiyle vurup iter (erimi: yakın dövüş erimi). Kısa bir kalkış hareketinden sonra vurur: geri adım atan kurtulur.")]
    public bool bash = true;
    [DisplayLabel("Dipçik hasarı")] [Min(0f)] public float bashDamage = 16f;
    [DisplayLabel("Dipçik sesi")] public SoundCue bashSound;
    [DisplayLabel("Haykırış: dipçik")] public string barkBash = "Çekil!";

    [Header("Saldırı")]
    [DisplayLabel("Silahı")] [Tooltip("Elindeki silah (oyuncunun silahlarından): elinde onun modeli görünür, ölünce yere düşer. Atış değerleri yine aşağıdakiler. Boşsa kitin kendi modeli.")]
    public WeaponData weapon;
    [DisplayLabel("Silah seçenekleri")] [Tooltip("Her düşman doğarken silahını bunlarla yukarıdaki arasından rastgele seçer (aynı sınıftan silahlar: tüfekçiye tüfekler).")]
    public WeaponData[] weaponChoices = new WeaponData[0];
    [DisplayLabel("Silahı düşürür")] [Tooltip("Ölünce silahı yere düşer: şarjörü dolu, yedek mermisi yok.")] public bool dropsWeapon = true;
    [DisplayLabel("Saldırı türü")] public EnemyAttack attack = EnemyAttack.Hitscan;
    [DisplayLabel("Saldırı menzili")] [Min(1f)] public float attackRange = 16f;
    [DisplayLabel("Tercih edilen mesafe")] [Min(0f), Tooltip("Durmayı tercih ettiği uzaklık (m).")] public float preferredRange = 9f;
    [DisplayLabel("En yakın mesafe")] [Min(0f)] public float minRange = 4f;
    [DisplayLabel("Saldırı arası")] [Min(0.1f), Tooltip("İki saldırı arası (sn).")] public float attackInterval = 1.1f;
    [DisplayLabel("Seri")] [Min(1)] public int burst = 3;
    [DisplayLabel("Seri aralığı")] [Min(0.02f)] public float burstInterval = 0.12f;
    [DisplayLabel("Hasar")] [Min(0f), Tooltip("Mermi (saçma) başına hasar.")] public float damage = 7f;
    [DisplayLabel("Saçma")] [Min(1), Tooltip("Atış başına mermi: pompalı için 6–8 saçma.")] public int pellets = 1;
    [DisplayLabel("Sapma")] [Range(0f, 20f), Tooltip("Atış sapması (derece).")] public float spread = 4f;
    [DisplayLabel("Şarjör")] [Min(0), Tooltip("Şarjör (0 = sonsuz). Boşalınca siperde doldurur ve 'Şarjör!' diye bağırır.")] public int magazine = 24;
    [DisplayLabel("Doldurma süresi")] [Min(0.1f)] public float reloadSeconds = 2.2f;
    [DisplayLabel("Yakın dövüş erimi")] [Min(0.5f)] public float meleeRange = 1.8f;
    [DisplayLabel("Patlama yarıçapı")] [Min(0.5f)] public float explodeRadius = 4.5f;

    [Header("Nişan lazeri (keskin nişancı)")]
    [DisplayLabel("Lazer nişan süresi")] [Min(0f), Tooltip("Ateşten önce lazerle nişan süresi (sn). 0 = lazer yok. Lazer oyuncuya yaklaşarak kilitlenir.")] public float aimTime;
    [DisplayLabel("Lazer rengi")] public Color laserColor = new Color(1f, 0.1f, 0.05f, 0.85f);
    [DisplayLabel("Yer değiştirme (atış)")] [Min(0), Tooltip("Bu kadar atıştan sonra yer değiştirir (0 = değiştirmez).")] public int relocateAfterShots;

    [Header("El bombası")]
    [DisplayLabel("Bomba sayısı")] [Min(0), Tooltip("Taşıdığı bomba sayısı (0 = atmaz).")] public int grenades;
    [DisplayLabel("Bomba bekleme")] [Min(0f)] public float grenadeCooldown = 7f;
    [DisplayLabel("Bomba hasarı")] [Min(0f)] public float grenadeDamage = 70f;
    [DisplayLabel("Bomba yarıçapı")] [Min(0.5f)] public float grenadeRadius = 4f;
    [DisplayLabel("Bomba fitili")] [Min(0.5f)] public float grenadeFuse = 2f;
    [DisplayLabel("Bomba patlama sesi")] public SoundCue grenadeSound;
    [DisplayLabel("Bomba sekme sesi")] public SoundCue grenadeBounceSound;
    [DisplayLabel("Bomba görünüşü")] [Tooltip("Atılan bombanın modeli (AssetPack AP_EQP_ElBombasi). Boşsa küre.")] public GameObject grenadeModel;
    [DisplayLabel("Seri bomba")] [Min(1), Tooltip("Bir seferde üst üste atılan bomba (1 = tek). İlki oyuncunun gideceği yere, sonrakiler kaçış yollarına düşer.")]
    public int grenadeVolley = 1;
    [DisplayLabel("Seri bomba aralığı")] [Min(0.1f), Tooltip("Seri bombalar arası (sn).")] public float grenadeVolleyInterval = 0.45f;
    [DisplayLabel("Bomba hevesi")] [Range(0f, 1f), Tooltip("Oyuncu bir yerde oyalanınca bomba için beklemekten vazgeçtiği oran (0 = takımın varsayılan sabrı, 1 = hiç beklemez).")]
    public float grenadeEagerness;

    [Header("Taktik")]
    [DisplayLabel("Siper kullanır")] [Tooltip("Siper noktalarını kullanır (LD aracının ürettiği).")] public bool useCover = true;
    [DisplayLabel("Kuşatabilir")] [Tooltip("Kuşatıcı olabilir: arkadaşından farklı açıdan yaklaşır.")] public bool canFlank = true;
    [DisplayLabel("Baskı ateşi açar")] [Tooltip("Oyuncu siperdeyken onu baskı ateşiyle orada tutabilir.")] public bool canSuppress = true;
    [DisplayLabel("Baskıyı tercih eder")] [Tooltip("Takımda baskı ateşi rolüne önce bu seçilir (ağır silahlı).")] public bool prefersSuppress;
    [DisplayLabel("İlerler (hücum)")] [Tooltip("Siperden sipere oyuncuya doğru ilerler (hücumcu).")] public bool advances;
    [DisplayLabel("Kör ateş")] [Tooltip("Baskı altındayken siperden başını çıkarmadan kör ateş eder.")] public bool blindFire = true;
    [DisplayLabel("Geri çekilme canı")] [Range(0f, 1f), Tooltip("Can bu oranın altına inince bir kez daha geri bir sipere çekilir (0 = çekilmez).")] public float retreatHealth = 0.35f;
    [DisplayLabel("Sendeleme çarpanı")] [Range(0f, 2f), Tooltip("Sendeleme çarpanı: ağır düşman için düşük.")] public float staggerScale = 1f;
    [DisplayLabel("Sinme")] [Range(0f, 1f), Tooltip("Mermi yakından geçince ne kadar sinip eğilir (0 = hiç, 1 = çok).")] public float suppressible = 1f;
    [DisplayLabel("Siper arama yarıçapı")] [Min(2f)] public float coverSearchRadius = 16f;
    [DisplayLabel("Ayak sesi")] [Range(0f, 2f), Tooltip("Adım sesinin gücü (0 = sessiz). Zemin türüne göre çalar; koşarken daha yüksek.")] public float footstepVolume = 1f;

    [Header("Ses ve haykırışlar")]
    [DisplayLabel("Fark etme sesi")] public SoundCue alertSound;
    [DisplayLabel("Saldırı sesi")] public SoundCue attackSound;
    [DisplayLabel("Vurulma sesi")] public SoundCue hurtSound;
    [DisplayLabel("Ölüm sesi")] public SoundCue deathSound;
    [DisplayLabel("Doldurma sesi")] public SoundCue reloadSound;
    [DisplayLabel("Haykırış sesi")] [Tooltip("Haykırırken çalar (telsiz cızırtısı): planı oyuncu kulağıyla da duyar.")] public SoundCue barkSound;
    [DisplayLabel("Vızıltı sesi")] [Tooltip("Mermisi oyuncunun yakınından geçince çalar (vızıltı).")] public SoundCue whizSound;
    [DisplayLabel("Haykırış: görünce")] public string barkSpotted = "Orada!";
    [DisplayLabel("Haykırış: kaybedince")] public string barkLost = "Nereye gitti?";
    [DisplayLabel("Haykırış: kuşatma")] public string barkFlank = "Yandan dolanıyorum!";
    [DisplayLabel("Haykırış: siper")] public string barkCover = "Siperdeyim!";
    [DisplayLabel("Haykırış: vurulunca")] public string barkHurt = "Vuruldum!";
    [DisplayLabel("Haykırış: arama")] public string barkSearch = "Etrafı tarayın!";
    [DisplayLabel("Haykırış: baskı")] public string barkSuppress = "Baskı ateşi!";
    [DisplayLabel("Haykırış: bomba")] public string barkGrenade = "El bombası!";
    [DisplayLabel("Haykırış: bomba uyarısı")] public string barkGrenadeWarn = "Bomba! Dağılın!";
    [DisplayLabel("Haykırış: geri çekilme")] public string barkRetreat = "Geri çekiliyorum!";
    [DisplayLabel("Haykırış: şarjör")] public string barkReload = "Şarjör!";
    [DisplayLabel("Haykırış: ilerleme")] public string barkAdvance = "İlerliyorum!";
    [DisplayLabel("Haykırış: adam vuruldu")] public string barkManDown = "Adam vuruldu!";
    [DisplayLabel("Haykırış: yer değiştirme")] public string barkRelocate = "Görüldüm, yer değiştiriyorum!";
    [DisplayLabel("Haykırış: oyuncu dolduruyor")] public string barkPlayerReloading = "Şarjör değiştiriyor! Üstüne!";
    [DisplayLabel("Haykırış: oyuncu yaralı")] public string barkPlayerWounded = "Yaralandı! Bitirin onu!";

    /// <summary>Kit builder bookkeeping: which kit version last filled in this file's defaults.</summary>
    [HideInInspector] public int kitVersion;
}
