using System;
using UnityEngine;

/// <summary>
/// Difficulty levels in one file (Resources): how hard enemies hit, how well they aim, how fast they
/// react, how many shoot at once, how much they take. The player picks the level in Settings; the
/// numbers are tuned here or in the Silah ve Vuruş Atölyesi.
/// </summary>
[CreateAssetMenu(fileName = "JamKitDifficulty", menuName = "Hadebameyi/Zorluk Profili")]
public sealed class DifficultyProfile : ScriptableObject
{
    public const string ResourcePath = "JamKitDifficulty";

    [Serializable]
    public sealed class Level
    {
        [DisplayLabel("Ad")] public string name = "Normal";
        [DisplayLabel("Düşman hasarı")] [Range(0.1f, 3f), Tooltip("Düşman hasarı çarpanı.")] public float enemyDamage = 1f;
        [DisplayLabel("Düşman sapması")] [Range(0.3f, 3f), Tooltip("Düşman atış sapması çarpanı (küçük = isabetli).")] public float enemySpread = 1f;
        [DisplayLabel("Düşman tepki süresi")] [Range(0.3f, 3f), Tooltip("Düşmanın oyuncuyu görünce tepki süresi çarpanı.")] public float enemyReaction = 1f;
        [DisplayLabel("Keskin nişancı kilitlenme")] [Range(0.3f, 3f), Tooltip("Keskin nişancının lazerle kilitlenme süresi çarpanı.")] public float sniperAim = 1f;
        [DisplayLabel("Düşman canı")] [Range(0.3f, 3f), Tooltip("Düşman canı çarpanı.")] public float enemyHealth = 1f;
        [DisplayLabel("Aynı anda ateş eden")] [Range(1, 6), Tooltip("Aynı anda ateş edebilen en çok düşman.")] public int maxAttackers = 2;
        [DisplayLabel("Bomba ve yetenek bekleme")] [Range(0.3f, 3f), Tooltip("Düşmanın bomba ve özel yetenek (atılma, sıçrama, görünmezlik...) bekleme süresi çarpanı (büyük = seyrek).")] public float grenadeCooldown = 1f;
    }

    public Level[] levels =
    {
        new Level { name = "Kolay", enemyDamage = 0.6f, enemySpread = 1.4f, enemyReaction = 1.35f, sniperAim = 1.4f, enemyHealth = 0.85f, maxAttackers = 1, grenadeCooldown = 1.6f },
        new Level { name = "Normal" },
        new Level { name = "Zor", enemyDamage = 1.35f, enemySpread = 0.75f, enemyReaction = 0.75f, sniperAim = 0.75f, enemyHealth = 1.15f, maxAttackers = 3, grenadeCooldown = 0.7f },
    };

    private static DifficultyProfile active;
    private static readonly Level Fallback = new Level();

    public static DifficultyProfile Active
    {
        get
        {
            if (active != null) return active;
            active = Resources.Load<DifficultyProfile>(ResourcePath);
            if (active == null)
            {
                active = CreateInstance<DifficultyProfile>();
                active.hideFlags = HideFlags.DontSave;
            }
            return active;
        }
    }

    /// <summary>The level chosen in Settings.</summary>
    public static Level Current
    {
        get
        {
            Level[] all = Active.levels;
            if (all == null || all.Length == 0) return Fallback;
            return all[Mathf.Clamp(GameSettings.Difficulty, 0, all.Length - 1)] ?? Fallback;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active = null;
}
