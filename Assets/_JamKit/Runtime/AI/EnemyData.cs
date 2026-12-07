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

    [Header("Saldırı")]
    public EnemyAttack attack = EnemyAttack.Hitscan;
    [Min(1f)] public float attackRange = 16f;
    [Min(0f), Tooltip("Durmayı tercih ettiği uzaklık (m).")] public float preferredRange = 9f;
    [Min(0f)] public float minRange = 4f;
    [Min(0.1f), Tooltip("İki saldırı arası (sn).")] public float attackInterval = 1.1f;
    [Min(1)] public int burst = 3;
    [Min(0.02f)] public float burstInterval = 0.12f;
    [Min(0f)] public float damage = 7f;
    [Range(0f, 20f), Tooltip("Atış sapması (derece).")] public float spread = 4f;
    [Min(0.5f)] public float meleeRange = 1.8f;
    [Min(0.5f)] public float explodeRadius = 4.5f;

    [Header("Taktik")]
    [Tooltip("Siper noktalarını kullanır (LD aracının ürettiği).")] public bool useCover = true;
    [Tooltip("Kuşatıcı olabilir: arkadaşından farklı açıdan yaklaşır.")] public bool canFlank = true;
    [Min(2f)] public float coverSearchRadius = 16f;

    [Header("Ses ve haykırışlar")]
    public SoundCue alertSound, attackSound, hurtSound, deathSound;
    public string barkSpotted = "Orada!";
    public string barkLost = "Nereye gitti?";
    public string barkFlank = "Yandan dolanıyorum!";
    public string barkCover = "Siperdeyim!";
    public string barkHurt = "Vuruldum!";
    public string barkSearch = "Etrafı tarayın!";
}
