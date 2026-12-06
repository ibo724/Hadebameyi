using UnityEngine;

public enum FireMode
{
    [InspectorName("Tek atış")] Semi,
    [InspectorName("Otomatik")] Auto,
    [InspectorName("Seri (3'lü)")] Burst
}

/// <summary>Everything that makes a gun feel different: rate, damage, spread, pellets, recoil, ammo, sounds.</summary>
[CreateAssetMenu(fileName = "WPN_Yeni", menuName = "Hadebameyi/Silah")]
public sealed class WeaponData : ScriptableObject
{
    public string displayName = "Silah";
    public FireMode mode = FireMode.Auto;
    [Min(0.5f), Tooltip("Saniyedeki atış.")] public float shotsPerSecond = 8f;
    [Min(0f)] public float damage = 20f;
    [Min(1), Tooltip("Bir atıştaki saçma sayısı (pompalı 8).")] public int pellets = 1;
    [Range(0f, 15f), Tooltip("Belden atışta yayılma (derece).")] public float hipSpread = 2.5f;
    [Range(0f, 10f), Tooltip("Nişan alırken yayılma (derece).")] public float aimSpread = 0.4f;
    [Min(1f)] public float range = 80f;
    [Min(0f), Tooltip("İsabetteki itme (m/sn).")] public float force = 2f;

    [Header("Cephane")]
    [Min(1)] public int magazine = 30;
    [Min(0)] public int startReserve = 90;
    [Min(0)] public int maxReserve = 180;
    [Min(0.1f)] public float reloadSeconds = 1.8f;
    [Tooltip("Sonsuz cephane (yakın dövüş, test silahı).")] public bool infiniteAmmo;

    [Header("His")]
    [Range(0f, 8f), Tooltip("Atış başına kameranın yukarı tepmesi (derece).")] public float recoilUp = 0.8f;
    [Range(0f, 4f)] public float recoilSide = 0.3f;
    [Range(-40f, 0f), Tooltip("Nişan alınca görüş açısı değişimi.")] public float aimFov = -18f;
    [Range(0.2f, 1f), Tooltip("Nişan alırken hareket hızı çarpanı.")] public float aimMoveMultiplier = 0.65f;
    [Range(0f, 0.3f), Tooltip("Atış başına kamera sarsıntısı.")] public float shake = 0.06f;
    [Range(0f, 0.15f), Tooltip("Öldürünce hit-stop (sn).")] public float killHitStop = 0.04f;
    [Range(0f, 60f), Tooltip("Atış sesinin duyulduğu mesafe (düşmanlar duyar).")] public float noiseRadius = 30f;

    [Header("Görünüm")]
    [Tooltip("Silahın kodla kurulan görünüşünün boyutları: gövde uzunluğu, namlu uzunluğu.")] public Vector2 modelSize = new Vector2(0.45f, 0.25f);
    public Color bodyColor = new Color(0.17f, 0.2f, 0.23f);
    public Color accentColor = new Color(0.84f, 0.6f, 0.3f);
    public Color tracerColor = new Color(1f, 0.82f, 0.5f);

    [Header("Mermi atan silah (roket, ok, ateş topu)")]
    [Tooltip("Açıksa anlık atış yerine görünen bir mermi fırlatır.")] public bool projectile;
    [Min(1f)] public float projectileSpeed = 25f;
    [Tooltip("Mermiye yerçekimi (eksi değer aşağı çeker; roket 0, bomba -15).")] public float projectileGravity;
    [Min(0f), Tooltip("Patlama yarıçapı (0 = yalnız çarptığına vurur).")] public float explosionRadius = 4f;
    [Range(0.03f, 0.5f)] public float projectileSize = 0.14f;
    [Tooltip("Mermi çarpınca / patlayınca çalar.")] public SoundCue explosionSound;

    [Header("Ses")]
    public SoundCue fireSound, emptySound, reloadSound, readySound;

    public float ShotInterval => 1f / Mathf.Max(0.5f, shotsPerSecond);
}
