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
    public string displayName = "Asker";
    [Min(1f)] public float maxHealth = 100f;

    [Header("Hareket")]
    [Min(0f)] public float walkSpeed = 2.2f;
    [Min(0f)] public float runSpeed = 4.2f;
    [Tooltip("Hareket etmez (taret).")] public bool stationary;
    [Tooltip("Saldırmaz, yürümez, yalnız vurulunca tepki verir (atış talimi mankeni).")] public bool passive;

    [Header("Algı")]
    [Min(1f)] public float sightRange = 20f;
    [Range(10f, 360f)] public float fieldOfView = 110f;
    [Min(0f), Tooltip("Oyuncuyu görünce tepki süresi (sn). F.E.A.R. hissi için 0,4–0,8.")] public float reaction = 0.6f;
    [Min(0f)] public float searchSeconds = 7f;
    [Min(0f), Tooltip("Duyma çarpanı (0 = sağır).")] public float hearing = 1f;
    [Min(0f), Tooltip("Oyuncuyu görünce bu yarıçaptaki arkadaşlarına haber verir (m).")] public float alertShareRadius = 18f;
    [Min(0f), Tooltip("Karanlıkta (Işık Bölgesi) feneri kapalı oyuncuyu ancak bu mesafeden görür (0 = karanlık fark etmez).")] public float darkSightRange = 7f;
    [Tooltip("Oyuncunun feneri yüzüne tutulursa fark eder, ışığın geldiği yere bakmaya gider.")] public bool noticesFlashlight = true;
    public string barkLight = "Işık! Kim var orada?";

    [Header("Saldırı")]
    public EnemyAttack attack = EnemyAttack.Hitscan;
    [Min(1f)] public float attackRange = 16f;
    [Min(0f), Tooltip("Durmayı tercih ettiği uzaklık (m).")] public float preferredRange = 9f;
    [Min(0f)] public float minRange = 4f;
    [Min(0.1f), Tooltip("İki saldırı arası (sn).")] public float attackInterval = 1.1f;
    [Min(1)] public int burst = 3;
    [Min(0.02f)] public float burstInterval = 0.12f;
    [Min(0f), Tooltip("Mermi (saçma) başına hasar.")] public float damage = 7f;
    [Min(1), Tooltip("Atış başına mermi: pompalı için 6–8 saçma.")] public int pellets = 1;
    [Range(0f, 20f), Tooltip("Atış sapması (derece).")] public float spread = 4f;
    [Min(0), Tooltip("Şarjör (0 = sonsuz). Boşalınca siperde doldurur ve 'Şarjör!' diye bağırır.")] public int magazine = 24;
    [Min(0.1f)] public float reloadSeconds = 2.2f;
    [Min(0.5f)] public float meleeRange = 1.8f;
    [Min(0.5f)] public float explodeRadius = 4.5f;

    [Header("Nişan lazeri (keskin nişancı)")]
    [Min(0f), Tooltip("Ateşten önce lazerle nişan süresi (sn). 0 = lazer yok. Lazer oyuncuya yaklaşarak kilitlenir.")] public float aimTime;
    public Color laserColor = new Color(1f, 0.1f, 0.05f, 0.85f);
    [Min(0), Tooltip("Bu kadar atıştan sonra yer değiştirir (0 = değiştirmez).")] public int relocateAfterShots;

    [Header("El bombası")]
    [Min(0), Tooltip("Taşıdığı bomba sayısı (0 = atmaz).")] public int grenades;
    [Min(0f)] public float grenadeCooldown = 7f;
    [Min(0f)] public float grenadeDamage = 70f;
    [Min(0.5f)] public float grenadeRadius = 4f;
    [Min(0.5f)] public float grenadeFuse = 2f;
    public SoundCue grenadeSound, grenadeBounceSound;

    [Header("Taktik")]
    [Tooltip("Siper noktalarını kullanır (LD aracının ürettiği).")] public bool useCover = true;
    [Tooltip("Kuşatıcı olabilir: arkadaşından farklı açıdan yaklaşır.")] public bool canFlank = true;
    [Tooltip("Oyuncu siperdeyken onu baskı ateşiyle orada tutabilir.")] public bool canSuppress = true;
    [Tooltip("Takımda baskı ateşi rolüne önce bu seçilir (ağır silahlı).")] public bool prefersSuppress;
    [Tooltip("Siperden sipere oyuncuya doğru ilerler (hücumcu).")] public bool advances;
    [Tooltip("Baskı altındayken siperden başını çıkarmadan kör ateş eder.")] public bool blindFire = true;
    [Range(0f, 1f), Tooltip("Can bu oranın altına inince bir kez daha geri bir sipere çekilir (0 = çekilmez).")] public float retreatHealth = 0.35f;
    [Range(0f, 2f), Tooltip("Sendeleme çarpanı: ağır düşman için düşük.")] public float staggerScale = 1f;
    [Range(0f, 1f), Tooltip("Mermi yakından geçince ne kadar sinip eğilir (0 = hiç, 1 = çok).")] public float suppressible = 1f;
    [Min(2f)] public float coverSearchRadius = 16f;

    [Header("Ses ve haykırışlar")]
    public SoundCue alertSound, attackSound, hurtSound, deathSound, reloadSound;
    [Tooltip("Haykırırken çalar (telsiz cızırtısı): planı oyuncu kulağıyla da duyar.")] public SoundCue barkSound;
    [Tooltip("Mermisi oyuncunun yakınından geçince çalar (vızıltı).")] public SoundCue whizSound;
    public string barkSpotted = "Orada!";
    public string barkLost = "Nereye gitti?";
    public string barkFlank = "Yandan dolanıyorum!";
    public string barkCover = "Siperdeyim!";
    public string barkHurt = "Vuruldum!";
    public string barkSearch = "Etrafı tarayın!";
    public string barkSuppress = "Baskı ateşi!";
    public string barkGrenade = "El bombası!";
    public string barkGrenadeWarn = "Bomba! Dağılın!";
    public string barkRetreat = "Geri çekiliyorum!";
    public string barkReload = "Şarjör!";
    public string barkAdvance = "İlerliyorum!";
    public string barkManDown = "Adam vuruldu!";
    public string barkRelocate = "Görüldüm, yer değiştiriyorum!";
    public string barkPlayerReloading = "Şarjör değiştiriyor! Üstüne!";
    public string barkPlayerWounded = "Yaralandı! Bitirin onu!";

    /// <summary>Kit builder bookkeeping: which kit version last filled in this file's defaults.</summary>
    [HideInInspector] public int kitVersion;
}
