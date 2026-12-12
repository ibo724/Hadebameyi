using UnityEngine;

public enum FireMode
{
    [InspectorName("Tek atış")] Semi,
    [InspectorName("Otomatik")] Auto,
    [InspectorName("Seri (3'lü)")] Burst
}

public enum WeaponAction
{
    [InspectorName("Yok")] None,
    [InspectorName("Pompa (pompalı)")] Pump,
    [InspectorName("Sürgü (keskin nişancı)")] Bolt
}

public enum ReloadStyle
{
    [InspectorName("Şarjör")] Magazine,
    [InspectorName("Tek tek (fişek)")] OneByOne
}

/// <summary>
/// Everything that makes a weapon feel different, in sections that can be tuned in Play mode:
/// damage and falloff, fire action, spread, recoil, aiming and scope, ammo, viewmodel, effects,
/// and what a hit does to an enemy. A Melee weapon (the knife) uses only the knife section.
/// </summary>
[CreateAssetMenu(fileName = "WPN_Yeni", menuName = "Hadebameyi/Silah")]
public sealed class WeaponData : ScriptableObject
{
    [DisplayLabel("Ad")] public string displayName = "Silah";
    [DisplayLabel("Bıçak (yakın dövüş)")] [Tooltip("Ateşli silah ya da bıçak (bıçak her zaman V'de, yuva harcamaz).")] public bool melee;

    [Header("Hasar")]
    [DisplayLabel("Hasar")] [Min(0f)] public float damage = 20f;
    [DisplayLabel("Saçma sayısı")] [Min(1), Tooltip("Bir atıştaki saçma sayısı (pompalı 8–9).")] public int pellets = 1;
    [DisplayLabel("Menzil (m)")] [Min(1f)] public float range = 80f;
    [DisplayLabel("Düşüş başlangıcı (m)")] [Min(0f), Tooltip("Hasar bu mesafeden sonra azalmaya başlar (m).")] public float falloffStart = 25f;
    [DisplayLabel("Düşüş sonu (m)")] [Min(0f), Tooltip("Bu mesafede en düşük orana iner (m).")] public float falloffEnd = 60f;
    [DisplayLabel("Uzakta kalan hasar")] [Range(0f, 1f), Tooltip("Uzakta hasarın kalan oranı.")] public float falloffMinimum = 0.65f;
    [DisplayLabel("Kafa çarpanı (ek)")] [Min(1f), Tooltip("Kafa vuruşuna bu silahın ek çarpanı (kafanın kendi ×2'sinin üstüne).")] public float headshotMultiplier = 1f;
    [DisplayLabel("Delme sayısı")] [Min(0), Tooltip("Kaç hedefi ya da ince engeli delip geçer.")] public int penetration;
    [DisplayLabel("Delince kalan hasar")] [Range(0f, 1f), Tooltip("Her delişte kalan hasar oranı.")] public float penetrationDamage = 0.6f;
    [DisplayLabel("Delinen kalınlık (m)")] [Min(0f), Tooltip("Delebileceği en kalın engel (m).")] public float penetrationDepth = 0.3f;
    [DisplayLabel("İtme")] [Min(0f), Tooltip("İsabetteki itme (m/sn).")] public float force = 2f;

    [Header("Atış")]
    [DisplayLabel("Atış türü")] public FireMode mode = FireMode.Auto;
    [DisplayLabel("Saniyede atış")] [Min(0.5f), Tooltip("Saniyedeki atış.")] public float shotsPerSecond = 8f;
    [DisplayLabel("Pompa / sürgü")] [Tooltip("Her atıştan sonra pompa ya da sürgü çekilir.")] public WeaponAction action = WeaponAction.None;
    [DisplayLabel("Pompa / sürgü süresi")] [Min(0f), Tooltip("Pompa / sürgü süresi (sn).")] public float actionSeconds = 0.6f;

    [Header("Yayılma (derece)")]
    [DisplayLabel("Belden yayılma")] [Range(0f, 15f), Tooltip("Belden atışta yayılma.")] public float hipSpread = 2.5f;
    [DisplayLabel("Nişanda yayılma")] [Range(0f, 10f), Tooltip("Nişan alırken yayılma.")] public float aimSpread = 0.4f;
    [DisplayLabel("Atış başına yayılma")] [Range(0f, 3f), Tooltip("Her atışta yayılmaya eklenen.")] public float spreadPerShot = 0.35f;
    [DisplayLabel("En çok büyüme")] [Range(0f, 10f), Tooltip("Atışlarla büyüyen yayılmanın üst sınırı.")] public float maxBloom = 3f;
    [DisplayLabel("Büyümenin sönmesi")] [Min(0f), Tooltip("Ateş kesilince büyümenin sönme hızı (derece/sn).")] public float bloomRecovery = 6f;
    [DisplayLabel("Koşarken çarpan")] [Range(1f, 4f), Tooltip("Koşarken yayılma çarpanı.")] public float moveSpread = 1.7f;
    [DisplayLabel("Çömelikken çarpan")] [Range(0.3f, 1f), Tooltip("Çömelikken yayılma çarpanı.")] public float crouchSpread = 0.75f;
    [DisplayLabel("Havadayken çarpan")] [Range(1f, 5f), Tooltip("Havadayken yayılma çarpanı.")] public float airSpread = 2.2f;

    [Header("Geri tepme")]
    [DisplayLabel("Yukarı tepme")] [Range(0f, 10f), Tooltip("Atış başına nişanın yukarı kayması (derece).")] public float recoilUp = 0.8f;
    [DisplayLabel("Yana tepme")] [Range(0f, 4f), Tooltip("Atış başına yana kayma (derece).")] public float recoilSide = 0.3f;
    [DisplayLabel("Tepme deseni")] [Tooltip("Uzun seride yana kaymanın yönü: x = şarjörde ilerleme (0–1), y = -1 sol .. 1 sağ.")]
    public AnimationCurve recoilPattern = AnimationCurve.Linear(0f, 0f, 1f, 0f);
    [DisplayLabel("İlk atış tepmesi")] [Range(0f, 3f), Tooltip("İlk atışın tepme çarpanı.")] public float firstShotRecoil = 1f;
    [DisplayLabel("Nişanda tepme")] [Range(0f, 1.5f), Tooltip("Nişan alırken tepme çarpanı.")] public float aimRecoil = 0.7f;
    [DisplayLabel("Geri dönüş oranı")] [Range(0f, 1f), Tooltip("Ateş kesilince nişanın geri dönen oranı.")] public float recoilRecovery = 0.6f;
    [DisplayLabel("Geri dönüş hızı")] [Min(0.5f), Tooltip("Geri dönüş hızı (derece/sn).")] public float recoilReturnSpeed = 10f;
    [DisplayLabel("Görsel sıçrama")] [Range(0f, 12f), Tooltip("Kameranın görsel sıçraması (geri döner, nişanı kaydırmaz).")] public float viewPunch = 1.5f;
    [DisplayLabel("Görüş açısı vuruşu")] [Range(0f, 10f), Tooltip("Atışta görüş açısının anlık açılması (derece).")] public float fovPunch;

    [Header("Nişan ve dürbün")]
    [DisplayLabel("Nişan görüş açısı")] [Range(-40f, 0f), Tooltip("Nişan alınca görüş açısı değişimi.")] public float aimFov = -18f;
    [DisplayLabel("Nişanda hız")] [Range(0.2f, 1f), Tooltip("Nişan alırken hareket hızı çarpanı.")] public float aimMoveMultiplier = 0.65f;
    [DisplayLabel("Nişana geçiş (sn)")] [Range(0.05f, 0.6f), Tooltip("Nişana geçiş süresi (sn).")] public float aimSeconds = 0.18f;
    [DisplayLabel("Dürbün")] [Tooltip("Nişan alınca dürbün görüntüsü açılır.")] public bool scoped;
    [DisplayLabel("Dürbün görüş açısı")] [Range(-70f, 0f), Tooltip("Dürbünde görüş açısı değişimi.")] public float scopeFov = -55f;
    [DisplayLabel("Dürbün salınımı")] [Range(0f, 3f), Tooltip("Dürbünde nefesle salınım (derece).")] public float scopeSway = 0.6f;
    [DisplayLabel("Nefes tutma (sn)")] [Min(0f), Tooltip("Shift ile nefes tutma süresi (sn).")] public float holdBreathSeconds = 3f;

    [Header("Cephane")]
    [DisplayLabel("Şarjör")] [Min(1)] public int magazine = 30;
    [DisplayLabel("Başta yedek")] [Min(0)] public int startReserve = 90;
    [DisplayLabel("En çok yedek")] [Min(0)] public int maxReserve = 180;
    [DisplayLabel("Doldurma türü")] public ReloadStyle reloadStyle = ReloadStyle.Magazine;
    [DisplayLabel("Doldurma süresi")] [Min(0.1f), Tooltip("Şarjör: toplam süre. Tek tek: başlama süresi.")] public float reloadSeconds = 1.8f;
    [DisplayLabel("Fişek başına süre")] [Min(0.05f), Tooltip("Tek tek doldururken fişek başına süre (sn).")] public float reloadRoundSeconds = 0.45f;
    [DisplayLabel("Boşken ek süre")] [Min(0f), Tooltip("Şarjör tamamen boşken eklenen süre (sürgü / pompa çekme).")] public float emptyReloadExtra = 0.35f;
    [DisplayLabel("Sonsuz cephane")] [Tooltip("Sonsuz cephane (test silahı).")] public bool infiniteAmmo;

    [Header("Görünüş")]
    [DisplayLabel("Model")] [Tooltip("Elde görünen model (AssetPack AP_WPN_*). Boşsa kodla kutulardan kurulur.")] public GameObject model;
    [DisplayLabel("Bel konumu")] [Tooltip("Kabzanın belden atışta kameraya göre yeri.")] public Vector3 hipPosition = new Vector3(0.2f, -0.2f, 0.48f);
    [DisplayLabel("Nişan konumu")] [Tooltip("Nişanda yeri: x = 0 ve y = -(gez yüksekliği) olursa gez ekranın ortasına gelir.")] public Vector3 aimPosition = new Vector3(0f, -0.085f, 0.36f);
    [DisplayLabel("Namlu ucu")] [Tooltip("Namlu ucunun modeldeki yeri (alev ve mermi izi buradan çıkar).")] public Vector3 muzzlePoint = new Vector3(0f, 0.06f, 0.5f);
    [DisplayLabel("Kovan çıkışı")] [Tooltip("Kovanın çıktığı yer (modelde).")] public Vector3 ejectPoint = new Vector3(0.035f, 0.06f, 0.05f);
    [DisplayLabel("Kovan atar")] [Tooltip("Kovan atar.")] public bool shellEject = true;
    [DisplayLabel("Geri itilme (m)")] [Range(0f, 0.3f), Tooltip("Atışta modelin geri itilmesi (m).")] public float kickBack = 0.06f;
    [DisplayLabel("Yukarı kalkma")] [Range(0f, 40f), Tooltip("Atışta modelin yukarı kalkması (derece).")] public float kickRotation = 8f;
    [DisplayLabel("Salınım")] [Range(0f, 3f), Tooltip("Fareyle bakınca modelin gecikerek salınması.")] public float swayAmount = 1f;
    [DisplayLabel("Sallanma")] [Range(0f, 3f), Tooltip("Yürürken modelin sallanması.")] public float bobAmount = 1f;
    [DisplayLabel("Kod modeli boyu")] [Tooltip("Kodla kurulan görünüşün boyutları (model yoksa): gövde uzunluğu, namlu uzunluğu.")] public Vector2 modelSize = new Vector2(0.45f, 0.25f);
    [DisplayLabel("Gövde rengi")] public Color bodyColor = new Color(0.17f, 0.2f, 0.23f);
    [DisplayLabel("Vurgu rengi")] public Color accentColor = new Color(0.84f, 0.6f, 0.3f);
    [DisplayLabel("İz rengi")] public Color tracerColor = new Color(1f, 0.82f, 0.5f);
    [DisplayLabel("Nişangâh simgesi")] [Tooltip("Nişangâhın ortasındaki simge (AssetPack UI_Nisangah_*). Boşsa yalnız yayılma çizgileri.")] public Sprite crosshairGlyph;
    [DisplayLabel("HUD ikonu")] [Tooltip("Cephane panelinde görünen silah ikonu (AssetPack UI_Ikon_*).")] public Sprite hudIcon;
    [DisplayLabel("Simge yayılmayla büyür")] [Tooltip("Pompalı halkası gibi: simge saçmanın yayıldığı alanı gösterir.")] public bool glyphFollowsSpread;

    [Header("Efekt")]
    [DisplayLabel("Sarsıntı")] [Range(0f, 0.6f), Tooltip("Atış başına kamera sarsıntısı.")] public float shake = 0.06f;
    [DisplayLabel("İsabet duraklaması")] [Range(0f, 0.1f), Tooltip("Her isabette hit-stop (sn): ağır silahlarda 0,02–0,04.")] public float hitStop;
    [DisplayLabel("Öldürme duraklaması")] [Range(0f, 0.2f), Tooltip("Öldürünce hit-stop (sn).")] public float killHitStop = 0.04f;
    [DisplayLabel("Alev boyu")] [Range(0.2f, 3f), Tooltip("Namlu alevinin boyu.")] public float flashScale = 1f;
    [DisplayLabel("İz sıklığı")] [Range(0, 5), Tooltip("Kaç atışta bir mermi izi (0 = hiç).")] public int tracerEvery = 1;
    [DisplayLabel("İz süresi")] [Range(0.02f, 1.5f), Tooltip("Mermi izinin ekranda kalma süresi (sn).")] public float tracerLife = 0.05f;
    [DisplayLabel("Ses menzili")] [Range(0f, 80f), Tooltip("Atış sesinin duyulduğu mesafe (düşmanlar duyar).")] public float noiseRadius = 30f;

    [Header("Düşmana etki")]
    [DisplayLabel("Sendeletme")] [Range(0f, 1f), Tooltip("Sendeletme gücü: 1 her vuruşta sendeletir, saldırısını keser.")] public float stagger = 0.2f;
    [DisplayLabel("Parçalama")] [Range(0f, 1f), Tooltip("Parçalama gücü: kafa patlatma, uzuv koparma olasılığı.")] public float gore = 0.2f;

    [Header("Bıçak (yakın dövüş)")]
    [DisplayLabel("Kesik hasarı")] [Min(0f), Tooltip("Hızlı kesik hasarı (V'ye bas).")] public float meleeDamage = 55f;
    [DisplayLabel("Saplama hasarı")] [Min(0f), Tooltip("Saplama hasarı (V'yi basılı tut, bırak).")] public float meleeHeavyDamage = 130f;
    [DisplayLabel("Erim")] [Min(0.5f)] public float meleeRange = 2f;
    [DisplayLabel("Genişlik")] [Range(0.05f, 0.8f)] public float meleeRadius = 0.35f;
    [DisplayLabel("Kesik arası")] [Min(0.1f), Tooltip("İki kesik arası (sn).")] public float meleeCooldown = 0.42f;
    [DisplayLabel("Saplamaya geçiş")] [Min(0.1f), Tooltip("Basılı tutunca saplamaya geçme süresi (sn).")] public float heavyChargeSeconds = 0.35f;
    [DisplayLabel("Arkadan çarpan")] [Min(1f), Tooltip("Habersiz düşmana arkadan vurunca çarpan.")] public float backstabMultiplier = 10f;
    [DisplayLabel("Atılma")] [Min(0f), Tooltip("Hedefe doğru atılma hızı (m/sn).")] public float lunge = 3f;

    [Header("Mermi atan silah (roket, ok, ateş topu)")]
    [DisplayLabel("Mermi atar")] [Tooltip("Açıksa anlık atış yerine görünen bir mermi fırlatır.")] public bool projectile;
    [DisplayLabel("Mermi hızı")] [Min(1f)] public float projectileSpeed = 25f;
    [DisplayLabel("Mermi yerçekimi")] [Tooltip("Mermiye yerçekimi (eksi değer aşağı çeker; roket 0, bomba -15).")] public float projectileGravity;
    [DisplayLabel("Patlama yarıçapı")] [Min(0f), Tooltip("Patlama yarıçapı (0 = yalnız çarptığına vurur).")] public float explosionRadius = 4f;
    [DisplayLabel("Mermi görünüşü")] [Tooltip("Uçan merminin modeli (AssetPack AP_EQP_Roket). Boşsa parlayan küre.")] public GameObject projectileModel;
    [DisplayLabel("Mermi boyu")] [Range(0.03f, 0.5f)] public float projectileSize = 0.14f;
    [DisplayLabel("Patlama sesi")] [Tooltip("Mermi çarpınca / patlayınca çalar.")] public SoundCue explosionSound;

    [Header("Ses")]
    [DisplayLabel("Atış sesi")] public SoundCue fireSound;
    [DisplayLabel("Boş tetik sesi")] public SoundCue emptySound;
    [DisplayLabel("Şarjör çıkarma sesi")] [Tooltip("Doldurmaya başlarken (şarjör çıkar).")] public SoundCue reloadSound;
    [DisplayLabel("Şarjör takma sesi")] [Tooltip("Şarjör takılınca ya da her fişekte.")] public SoundCue reloadInsertSound;
    [DisplayLabel("Hazır sesi")] [Tooltip("Doldurma bitince (sürgü / pompa).")] public SoundCue readySound;
    [DisplayLabel("Çekme sesi")] [Tooltip("Silah değiştirince, silah ele alınırken. Boşsa sessiz.")] public SoundCue equipSound;
    [DisplayLabel("Pompa / sürgü sesi")] [Tooltip("Atıştan sonra pompa ya da sürgü.")] public SoundCue actionSound;
    [DisplayLabel("Savurma sesi")] [Tooltip("Bıçak savurma.")] public SoundCue swingSound;
    [DisplayLabel("Bıçak isabet sesi")] [Tooltip("Bıçak isabeti.")] public SoundCue meleeHitSound;

    public float ShotInterval => 1f / Mathf.Max(0.5f, shotsPerSecond);

    /// <summary>Damage left at a distance after falloff (1 up to falloffStart, falloffMinimum from falloffEnd).</summary>
    public float FalloffAt(float distance)
    {
        if (falloffEnd <= falloffStart) return distance <= falloffStart ? 1f : falloffMinimum;
        return Mathf.Lerp(1f, falloffMinimum, Mathf.InverseLerp(falloffStart, falloffEnd, distance));
    }
}
