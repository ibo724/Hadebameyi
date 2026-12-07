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
    public string displayName = "Silah";
    [Tooltip("Ateşli silah ya da bıçak (bıçak her zaman V'de, yuva harcamaz).")] public bool melee;

    [Header("Hasar")]
    [Min(0f)] public float damage = 20f;
    [Min(1), Tooltip("Bir atıştaki saçma sayısı (pompalı 8–9).")] public int pellets = 1;
    [Min(1f)] public float range = 80f;
    [Min(0f), Tooltip("Hasar bu mesafeden sonra azalmaya başlar (m).")] public float falloffStart = 25f;
    [Min(0f), Tooltip("Bu mesafede en düşük orana iner (m).")] public float falloffEnd = 60f;
    [Range(0f, 1f), Tooltip("Uzakta hasarın kalan oranı.")] public float falloffMinimum = 0.65f;
    [Min(1f), Tooltip("Kafa vuruşuna bu silahın ek çarpanı (kafanın kendi ×2'sinin üstüne).")] public float headshotMultiplier = 1f;
    [Min(0), Tooltip("Kaç hedefi ya da ince engeli delip geçer.")] public int penetration;
    [Range(0f, 1f), Tooltip("Her delişte kalan hasar oranı.")] public float penetrationDamage = 0.6f;
    [Min(0f), Tooltip("Delebileceği en kalın engel (m).")] public float penetrationDepth = 0.3f;
    [Min(0f), Tooltip("İsabetteki itme (m/sn).")] public float force = 2f;

    [Header("Atış")]
    public FireMode mode = FireMode.Auto;
    [Min(0.5f), Tooltip("Saniyedeki atış.")] public float shotsPerSecond = 8f;
    [Tooltip("Her atıştan sonra pompa ya da sürgü çekilir.")] public WeaponAction action = WeaponAction.None;
    [Min(0f), Tooltip("Pompa / sürgü süresi (sn).")] public float actionSeconds = 0.6f;

    [Header("Yayılma (derece)")]
    [Range(0f, 15f), Tooltip("Belden atışta yayılma.")] public float hipSpread = 2.5f;
    [Range(0f, 10f), Tooltip("Nişan alırken yayılma.")] public float aimSpread = 0.4f;
    [Range(0f, 3f), Tooltip("Her atışta yayılmaya eklenen.")] public float spreadPerShot = 0.35f;
    [Range(0f, 10f), Tooltip("Atışlarla büyüyen yayılmanın üst sınırı.")] public float maxBloom = 3f;
    [Min(0f), Tooltip("Ateş kesilince büyümenin sönme hızı (derece/sn).")] public float bloomRecovery = 6f;
    [Range(1f, 4f), Tooltip("Koşarken yayılma çarpanı.")] public float moveSpread = 1.7f;
    [Range(0.3f, 1f), Tooltip("Çömelikken yayılma çarpanı.")] public float crouchSpread = 0.75f;
    [Range(1f, 5f), Tooltip("Havadayken yayılma çarpanı.")] public float airSpread = 2.2f;

    [Header("Geri tepme")]
    [Range(0f, 10f), Tooltip("Atış başına nişanın yukarı kayması (derece).")] public float recoilUp = 0.8f;
    [Range(0f, 4f), Tooltip("Atış başına yana kayma (derece).")] public float recoilSide = 0.3f;
    [Tooltip("Uzun seride yana kaymanın yönü: x = şarjörde ilerleme (0–1), y = -1 sol .. 1 sağ.")]
    public AnimationCurve recoilPattern = AnimationCurve.Linear(0f, 0f, 1f, 0f);
    [Range(0f, 3f), Tooltip("İlk atışın tepme çarpanı.")] public float firstShotRecoil = 1f;
    [Range(0f, 1.5f), Tooltip("Nişan alırken tepme çarpanı.")] public float aimRecoil = 0.7f;
    [Range(0f, 1f), Tooltip("Ateş kesilince nişanın geri dönen oranı.")] public float recoilRecovery = 0.6f;
    [Min(0.5f), Tooltip("Geri dönüş hızı (derece/sn).")] public float recoilReturnSpeed = 10f;
    [Range(0f, 12f), Tooltip("Kameranın görsel sıçraması (geri döner, nişanı kaydırmaz).")] public float viewPunch = 1.5f;
    [Range(0f, 10f), Tooltip("Atışta görüş açısının anlık açılması (derece).")] public float fovPunch;

    [Header("Nişan ve dürbün")]
    [Range(-40f, 0f), Tooltip("Nişan alınca görüş açısı değişimi.")] public float aimFov = -18f;
    [Range(0.2f, 1f), Tooltip("Nişan alırken hareket hızı çarpanı.")] public float aimMoveMultiplier = 0.65f;
    [Range(0.05f, 0.6f), Tooltip("Nişana geçiş süresi (sn).")] public float aimSeconds = 0.18f;
    [Tooltip("Nişan alınca dürbün görüntüsü açılır.")] public bool scoped;
    [Range(-70f, 0f), Tooltip("Dürbünde görüş açısı değişimi.")] public float scopeFov = -55f;
    [Range(0f, 3f), Tooltip("Dürbünde nefesle salınım (derece).")] public float scopeSway = 0.6f;
    [Min(0f), Tooltip("Shift ile nefes tutma süresi (sn).")] public float holdBreathSeconds = 3f;

    [Header("Cephane")]
    [Min(1)] public int magazine = 30;
    [Min(0)] public int startReserve = 90;
    [Min(0)] public int maxReserve = 180;
    public ReloadStyle reloadStyle = ReloadStyle.Magazine;
    [Min(0.1f), Tooltip("Şarjör: toplam süre. Tek tek: başlama süresi.")] public float reloadSeconds = 1.8f;
    [Min(0.05f), Tooltip("Tek tek doldururken fişek başına süre (sn).")] public float reloadRoundSeconds = 0.45f;
    [Min(0f), Tooltip("Şarjör tamamen boşken eklenen süre (sürgü / pompa çekme).")] public float emptyReloadExtra = 0.35f;
    [Tooltip("Sonsuz cephane (test silahı).")] public bool infiniteAmmo;

    [Header("Görünüş")]
    [Tooltip("Elde görünen model (AssetPack AP_WPN_*). Boşsa kodla kutulardan kurulur.")] public GameObject model;
    [Tooltip("Kabzanın belden atışta kameraya göre yeri.")] public Vector3 hipPosition = new Vector3(0.2f, -0.2f, 0.48f);
    [Tooltip("Nişanda yeri: x = 0 ve y = -(gez yüksekliği) olursa gez ekranın ortasına gelir.")] public Vector3 aimPosition = new Vector3(0f, -0.085f, 0.36f);
    [Tooltip("Namlu ucunun modeldeki yeri (alev ve mermi izi buradan çıkar).")] public Vector3 muzzlePoint = new Vector3(0f, 0.06f, 0.5f);
    [Tooltip("Kovanın çıktığı yer (modelde).")] public Vector3 ejectPoint = new Vector3(0.035f, 0.06f, 0.05f);
    [Tooltip("Kovan atar.")] public bool shellEject = true;
    [Range(0f, 0.3f), Tooltip("Atışta modelin geri itilmesi (m).")] public float kickBack = 0.06f;
    [Range(0f, 40f), Tooltip("Atışta modelin yukarı kalkması (derece).")] public float kickRotation = 8f;
    [Range(0f, 3f), Tooltip("Fareyle bakınca modelin gecikerek salınması.")] public float swayAmount = 1f;
    [Range(0f, 3f), Tooltip("Yürürken modelin sallanması.")] public float bobAmount = 1f;
    [Tooltip("Kodla kurulan görünüşün boyutları (model yoksa): gövde uzunluğu, namlu uzunluğu.")] public Vector2 modelSize = new Vector2(0.45f, 0.25f);
    public Color bodyColor = new Color(0.17f, 0.2f, 0.23f);
    public Color accentColor = new Color(0.84f, 0.6f, 0.3f);
    public Color tracerColor = new Color(1f, 0.82f, 0.5f);

    [Header("Efekt")]
    [Range(0f, 0.6f), Tooltip("Atış başına kamera sarsıntısı.")] public float shake = 0.06f;
    [Range(0f, 0.1f), Tooltip("Her isabette hit-stop (sn): ağır silahlarda 0,02–0,04.")] public float hitStop;
    [Range(0f, 0.2f), Tooltip("Öldürünce hit-stop (sn).")] public float killHitStop = 0.04f;
    [Range(0.2f, 3f), Tooltip("Namlu alevinin boyu.")] public float flashScale = 1f;
    [Range(0, 5), Tooltip("Kaç atışta bir mermi izi (0 = hiç).")] public int tracerEvery = 1;
    [Range(0.02f, 1.5f), Tooltip("Mermi izinin ekranda kalma süresi (sn).")] public float tracerLife = 0.05f;
    [Range(0f, 80f), Tooltip("Atış sesinin duyulduğu mesafe (düşmanlar duyar).")] public float noiseRadius = 30f;

    [Header("Düşmana etki")]
    [Range(0f, 1f), Tooltip("Sendeletme gücü: 1 her vuruşta sendeletir, saldırısını keser.")] public float stagger = 0.2f;
    [Range(0f, 1f), Tooltip("Parçalama gücü: kafa patlatma, uzuv koparma olasılığı.")] public float gore = 0.2f;

    [Header("Bıçak (yakın dövüş)")]
    [Min(0f), Tooltip("Hızlı kesik hasarı (V'ye bas).")] public float meleeDamage = 55f;
    [Min(0f), Tooltip("Saplama hasarı (V'yi basılı tut, bırak).")] public float meleeHeavyDamage = 130f;
    [Min(0.5f)] public float meleeRange = 2f;
    [Range(0.05f, 0.8f)] public float meleeRadius = 0.35f;
    [Min(0.1f), Tooltip("İki kesik arası (sn).")] public float meleeCooldown = 0.42f;
    [Min(0.1f), Tooltip("Basılı tutunca saplamaya geçme süresi (sn).")] public float heavyChargeSeconds = 0.35f;
    [Min(1f), Tooltip("Habersiz düşmana arkadan vurunca çarpan.")] public float backstabMultiplier = 10f;
    [Min(0f), Tooltip("Hedefe doğru atılma hızı (m/sn).")] public float lunge = 3f;

    [Header("Mermi atan silah (roket, ok, ateş topu)")]
    [Tooltip("Açıksa anlık atış yerine görünen bir mermi fırlatır.")] public bool projectile;
    [Min(1f)] public float projectileSpeed = 25f;
    [Tooltip("Mermiye yerçekimi (eksi değer aşağı çeker; roket 0, bomba -15).")] public float projectileGravity;
    [Min(0f), Tooltip("Patlama yarıçapı (0 = yalnız çarptığına vurur).")] public float explosionRadius = 4f;
    [Range(0.03f, 0.5f)] public float projectileSize = 0.14f;
    [Tooltip("Mermi çarpınca / patlayınca çalar.")] public SoundCue explosionSound;

    [Header("Ses")]
    public SoundCue fireSound;
    public SoundCue emptySound;
    [Tooltip("Doldurmaya başlarken (şarjör çıkar).")] public SoundCue reloadSound;
    [Tooltip("Şarjör takılınca ya da her fişekte.")] public SoundCue reloadInsertSound;
    [Tooltip("Doldurma bitince (sürgü / pompa).")] public SoundCue readySound;
    [Tooltip("Atıştan sonra pompa ya da sürgü.")] public SoundCue actionSound;
    [Tooltip("Bıçak savurma.")] public SoundCue swingSound;
    [Tooltip("Bıçak isabeti.")] public SoundCue meleeHitSound;

    public float ShotInterval => 1f / Mathf.Max(0.5f, shotsPerSecond);

    /// <summary>Damage left at a distance after falloff (1 up to falloffStart, falloffMinimum from falloffEnd).</summary>
    public float FalloffAt(float distance)
    {
        if (falloffEnd <= falloffStart) return distance <= falloffStart ? 1f : falloffMinimum;
        return Mathf.Lerp(1f, falloffMinimum, Mathf.InverseLerp(falloffStart, falloffEnd, distance));
    }
}
