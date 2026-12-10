using System;
using System.Collections.Generic;
using UnityEngine;

public enum Tactic
{
    [InspectorName("Sipere geç")] TakeCover,
    [InspectorName("Bakıp ateş et")] Engage,
    [InspectorName("Baskı ateşi")] Suppress,
    [InspectorName("Kör ateş")] BlindFire,
    [InspectorName("Kuşat")] Flank,
    [InspectorName("İlerle")] Advance,
    [InspectorName("Yer değiştir")] Relocate,
    [InspectorName("Geri çekil")] Retreat,
    [InspectorName("Şarjör değiştir")] Reload,
    [InspectorName("Bombadan kaç")] EvadeGrenade,
    [InspectorName("Bomba at")] ThrowGrenade,
    [InspectorName("Saldır")] Charge,
    [InspectorName("Özel yetenek")] Ability,
}

/// <summary>What one enemy knows about its situation when it picks its next tactic.</summary>
public struct TacticContext
{
    public SquadRole Role;
    public Tactic Current;
    public bool CanSee, UsesCover, HasCover, InCover, CoverExposed, Flanked;
    public bool MagazineEmpty, GrenadeThreat, GrenadeReady, WantsFlank, Retreated, Advancer, BlindFire;
    /// <summary>The player is reloading or badly hurt: the moment to push.</summary>
    public bool PlayerVulnerable;
    public float Health01, RetreatHealth, Suppression01, SecondsInCover, SecondsSinceSeen, Distance, PreferredRange;
    public int ShotsSinceMove, RelocateAfterShots;
    /// <summary>How long the player's crosshair has been on this enemy (s); 0 = not aimed at.</summary>
    public float AimedSeconds;
    /// <summary>The player is behind cover (by the squad's knowledge).</summary>
    public bool PlayerHidden;
    /// <summary>Squadmates fighting right now, this one included.</summary>
    public int SquadSize;
}

/// <summary>Which way a cover search leans.</summary>
public enum CoverMode { Normal, Flank, Advance, Retreat }

/// <summary>A cover point as an enemy weighs it.</summary>
public struct CoverOption
{
    public Vector3 Position, Facing;
    public bool Exposed, Occupied, FacesPlayer;
}

/// <summary>
/// How much each tactic is worth, in points: the highest score wins. Higher "siper" numbers make
/// enemies hug cover, higher "ilerleme" and "kuşatma" make them aggressive. All enemies share these
/// (Resources/JamKitTactics, tuned in the Silah ve Vuruş Atölyesi); the defaults are the kit's tuning.
/// </summary>
[Serializable]
public sealed class TacticWeights
{
    [Header("Siper")]
    [DisplayLabel("Sipere geçme")] [Tooltip("Açıktayken sipere geçme puanı.")] public float takeCover = 45f;
    [DisplayLabel("+ görülüyorsa")] [Tooltip("Oyuncu onu görüyorsa sipere geçmeye eklenir.")] public float coverWhenSeen = 15f;
    [DisplayLabel("+ baskı altındaysa")] [Tooltip("Baskı altındayken (0..1) sipere geçmeye eklenen en çok.")] public float coverWhenSuppressed = 20f;
    [DisplayLabel("+ şarjör boşsa")] [Tooltip("Şarjör boşken sipere geçmeye eklenir.")] public float coverWhenEmpty = 35f;
    [DisplayLabel("+ nişan alınınca")] [Tooltip("Oyuncu nişangâhını üstünde tutuyorsa sipere geçmeye eklenir.")] public float coverWhenAimed = 15f;
    [DisplayLabel("Nişan alınma eşiği (sn)")] [Min(0f), Tooltip("Oyuncu bu kadar süre nişan alırsa 'nişan alındım' sayılır (sn).")] public float aimedThreshold = 0.35f;
    [DisplayLabel("Oyuncu zayıfken siper isteği")] [Range(0f, 1f), Tooltip("Oyuncu şarjör değiştirirken ya da canı azken siper isteği bu orana iner.")] public float vulnerableCoverFactor = 0.3f;
    [DisplayLabel("Kuşatılınca yer değiştir")] [Tooltip("Yandan dolanıldıysa yer değiştirme.")] public float relocateFlanked = 70f;
    [DisplayLabel("Görülünce yer değiştir")] [Tooltip("Oyuncu siperin arkasını görüyorsa yer değiştirme.")] public float relocateExposed = 62f;
    [DisplayLabel("Atıştan sonra yer değiştir")] [Tooltip("Keskin nişancı birkaç atıştan sonra yer değiştirme.")] public float relocateAfterShots = 68f;
    [DisplayLabel("Sıkılınca yer değiştir")] [Tooltip("Uzun süre aynı siperde kalınca yer değiştirme.")] public float relocateBored = 40f;
    [DisplayLabel("Siperde en çok kalma (sn)")] [Min(1f), Tooltip("Bu kadar saniye aynı siperde kalınca sıkılır (sn).")] public float maxCoverSeconds = 9f;

    [Header("Ateş")]
    [DisplayLabel("Görürken ateş")] [Tooltip("Oyuncuyu görüyorken bakıp ateş etme.")] public float engageSeen = 50f;
    [DisplayLabel("Görmezken bekle")] [Tooltip("Görmüyorken yerinde bekleme / bakma.")] public float engageUnseen = 22f;
    [DisplayLabel("+ siperdeyken")] [Tooltip("Siperdeyken ateş etmeye eklenir.")] public float engageInCover = 8f;
    [DisplayLabel("Baskı ateşi")] [Tooltip("Baskıcı rolündeyken görmediği oyuncuya ateş.")] public float suppress = 56f;
    [DisplayLabel("Baskı hafızası (sn)")] [Min(0f), Tooltip("Oyuncu bu kadar saniyedir görülmüyorsa baskı ateşi biter (sn).")] public float suppressMemory = 5f;
    [DisplayLabel("Kör ateş")] [Tooltip("Baskı altında başını çıkarmadan kör ateş.")] public float blindFire = 48f;
    [DisplayLabel("+ baskı başına")] [Tooltip("Kör ateşe baskı başına (0..1) eklenen.")] public float blindFirePerSuppression = 20f;
    [DisplayLabel("Kör ateş eşiği")] [Range(0f, 1f), Tooltip("Kör ateş için gereken en az baskı.")] public float blindFireThreshold = 0.5f;

    [Header("Hareket")]
    [DisplayLabel("Kuşatma")] [Tooltip("Kuşatıcı rolündeyken dolanma.")] public float flank = 58f;
    [DisplayLabel("İlerleme")] [Tooltip("Hücumcunun siperden sipere ilerlemesi.")] public float advance = 52f;
    [DisplayLabel("+ görünmezken")] [Tooltip("Oyuncu görünmüyorken ilerlemeye eklenir.")] public float advanceUnseen = 12f;
    [DisplayLabel("- baskı altında")] [Tooltip("Baskı altında (0..1) ilerlemeden düşülen en çok.")] public float advanceSuppressed = 25f;
    [DisplayLabel("+ oyuncu zayıfken")] [Tooltip("Oyuncu zayıfken (şarjör, yaralı) ilerlemeye eklenir.")] public float advanceVulnerable = 25f;
    [DisplayLabel("Kuşatma + oyuncu zayıfken")] [Tooltip("Oyuncu zayıfken kuşatmaya eklenir.")] public float flankVulnerable = 10f;
    [DisplayLabel("Avlanmaya çıkma (sn)")] [Min(0f), Tooltip("Kimse oyuncuyu bu kadar saniye görmezse siper yerine avlanmaya çıkılır (sn).")] public float huntAfter = 4f;

    [Header("Diğer")]
    [DisplayLabel("Geri çekilme")] [Tooltip("Can azken bir kez geri çekilme.")] public float retreat = 85f;
    [DisplayLabel("Siperde doldurma")] [Tooltip("Siperde şarjör değiştirme.")] public float reloadInCover = 80f;
    [DisplayLabel("Açıkta doldurma")] [Tooltip("Açıkta şarjör değiştirme (siper yoksa ya da kullanmıyorsa siperdeki gibi sayılır).")] public float reloadInOpen = 55f;
    [DisplayLabel("Bomba atma")] [Tooltip("Bombacı rolündeyken bomba atma.")] public float throwGrenade = 75f;
    [DisplayLabel("Bombadan kaçma")] [Tooltip("Ayağının dibindeki bombadan kaçma.")] public float evadeGrenade = 95f;
    [DisplayLabel("Kararlılık (aynı taktiğe ek)")] [Tooltip("Şu anki taktiğe eklenen puan: düşmanlar bir o yana bir bu yana gitmesin.")] public float stickiness = 8f;
}

/// <summary>
/// The enemy's individual decisions as utility scores, free of scene objects so they can be tested:
/// every tactic gets a score from the situation and the squad role; the highest wins, the current
/// one gets a small bonus so enemies do not flip-flop. The numbers are TacticWeights.
/// </summary>
public static class EnemyTactics
{
    public const float FlankAngle = 60f;
    /// <summary>The kit's tuning (also what tests use).</summary>
    public static readonly TacticWeights Defaults = new TacticWeights();

    public static float Score(Tactic tactic, in TacticContext c) => Score(tactic, c, TacticsProfile.Active);

    public static float Score(Tactic tactic, in TacticContext c, TacticWeights w)
    {
        const float No = float.NegativeInfinity;
        switch (tactic)
        {
            case Tactic.Charge:
                return c.Role == SquadRole.Rush ? 100f : No;
            case Tactic.EvadeGrenade:
                return c.GrenadeThreat ? w.evadeGrenade : No;
            case Tactic.Retreat:
                return c.UsesCover && c.HasCover && !c.Retreated && c.RetreatHealth > 0f && c.Health01 <= c.RetreatHealth ? w.retreat : No;
            case Tactic.Reload:
                return c.MagazineEmpty ? (c.InCover || !c.UsesCover || !c.HasCover ? w.reloadInCover : w.reloadInOpen) : No;
            case Tactic.TakeCover:
            {
                if (!c.UsesCover || !c.HasCover || c.InCover) return No;
                if (c.SecondsSinceSeen > w.huntAfter && c.Suppression01 < 0.3f && !c.MagazineEmpty) return No;
                // While the player reloads or bleeds, the open is less dangerous: cover matters less.
                float danger = c.PlayerVulnerable ? w.vulnerableCoverFactor : 1f;
                return w.takeCover + (c.CanSee ? w.coverWhenSeen * danger : 0f) + c.Suppression01 * w.coverWhenSuppressed * danger + (c.MagazineEmpty ? w.coverWhenEmpty : 0f)
                    + (c.AimedSeconds >= w.aimedThreshold ? w.coverWhenAimed * danger : 0f);
            }
            case Tactic.ThrowGrenade:
                return c.Role == SquadRole.Grenadier && c.GrenadeReady ? w.throwGrenade : No;
            case Tactic.Relocate:
            {
                if (!c.UsesCover || !c.InCover || !c.HasCover) return No;
                float s = No;
                if (c.Flanked) s = w.relocateFlanked;
                else if (c.CoverExposed) s = w.relocateExposed;
                else if (c.RelocateAfterShots > 0 && c.ShotsSinceMove >= c.RelocateAfterShots) s = w.relocateAfterShots;
                else if (c.SecondsInCover > w.maxCoverSeconds) s = w.relocateBored;
                return s;
            }
            case Tactic.Flank:
                return c.Role == SquadRole.Flank && c.WantsFlank ? w.flank + (c.PlayerVulnerable ? w.flankVulnerable : 0f) : No;
            case Tactic.Advance:
                if (!c.Advancer || c.Distance <= c.PreferredRange + 1f) return No;
                return w.advance + (c.CanSee ? 0f : w.advanceUnseen) + (c.PlayerVulnerable ? w.advanceVulnerable : 0f) - c.Suppression01 * w.advanceSuppressed;
            case Tactic.Suppress:
                return c.Role == SquadRole.Suppress && !c.CanSee && c.SecondsSinceSeen < w.suppressMemory ? w.suppress : No;
            case Tactic.BlindFire:
            {
                // Pinned by bullets, or by a crosshair held on its cover: shoot back without rising.
                bool pinned = c.Suppression01 > w.blindFireThreshold || c.AimedSeconds >= w.aimedThreshold * 3f;
                return c.BlindFire && c.InCover && pinned ? w.blindFire + c.Suppression01 * w.blindFirePerSuppression : No;
            }
            case Tactic.Engage:
                return (c.CanSee ? w.engageSeen : w.engageUnseen) + (c.InCover ? w.engageInCover : 0f);
        }
        return No;
    }

    /// <summary>The best tactic for this situation, with the project's weights.</summary>
    public static Tactic Choose(in TacticContext c) => Choose(c, TacticsProfile.Active);

    public static Tactic Choose(in TacticContext c, TacticWeights w) => Choose(c, w, out _);

    /// <summary>The best tactic and its score (with the stickiness bonus), so abilities can bid against it.</summary>
    public static Tactic Choose(in TacticContext c, TacticWeights w, out float bestScore)
    {
        Tactic best = Tactic.Engage;
        bestScore = float.NegativeInfinity;
        for (int i = 0; i <= (int)Tactic.Charge; i++)
        {
            var t = (Tactic)i;
            float s = Score(t, c, w);
            if (float.IsNegativeInfinity(s)) continue;
            if (t == c.Current) s += w.stickiness;
            if (s > bestScore)
            {
                bestScore = s;
                best = t;
            }
        }
        if (float.IsNegativeInfinity(bestScore)) bestScore = 0f;
        return best;
    }

    /// <summary>
    /// Index of the best cover for the mode, or -1. Normal keeps the ideal range; Flank wants at least
    /// FlankAngle around the player from the ally drawing fire; Advance only takes points clearly closer
    /// to the player, Retreat only clearly farther. Points next to another squad member score lower.
    /// </summary>
    public static int ChooseCover(IReadOnlyList<CoverOption> options, Vector3 self, Vector3 player, float idealRange, float minRange,
        CoverMode mode, Vector3? anchorAlly, IReadOnlyList<Vector3> squad) => ChooseCover(options, self, player, idealRange, minRange, mode, anchorAlly, squad, 0);

    /// <summary>
    /// As above; for Flank, <paramref name="flankSide"/> +1 / -1 asks for the left / right of the line from the
    /// anchor ally to the player (seen from above), so two flankers close a pincer from both sides; 0 = either side.
    /// </summary>
    public static int ChooseCover(IReadOnlyList<CoverOption> options, Vector3 self, Vector3 player, float idealRange, float minRange,
        CoverMode mode, Vector3? anchorAlly, IReadOnlyList<Vector3> squad, int flankSide)
    {
        int best = -1;
        float bestScore = float.NegativeInfinity;
        float current = Flat(self - player).magnitude;
        for (int i = 0; i < options.Count; i++)
        {
            CoverOption o = options[i];
            if (o.Occupied || o.Exposed || !o.FacesPlayer) continue;
            float range = Flat(o.Position - player).magnitude;
            if (range < minRange) continue;
            float travel = Flat(o.Position - self).magnitude;
            if (travel < 0.8f && mode != CoverMode.Normal) continue; // a new spot, not the same one
            float score;
            switch (mode)
            {
                case CoverMode.Advance:
                    if (range > current - 2f) continue;
                    score = -Mathf.Abs(range - idealRange) - 0.15f * travel;
                    break;
                case CoverMode.Retreat:
                    if (range < current + 2f) continue;
                    score = range * 0.5f - 0.3f * travel;
                    break;
                case CoverMode.Flank:
                    score = -Mathf.Abs(range - idealRange * 0.85f) - 0.2f * travel;
                    if (anchorAlly.HasValue)
                    {
                        float angle = Vector3.SignedAngle(Flat(anchorAlly.Value - player), Flat(o.Position - player), Vector3.up);
                        if (Mathf.Abs(angle) >= FlankAngle) score += 12f;
                        if (flankSide != 0 && Mathf.Sign(angle) != Mathf.Sign(flankSide)) score -= 10f; // the other flanker's side
                    }
                    break;
                default:
                    score = -Mathf.Abs(range - idealRange) - 0.3f * travel;
                    break;
            }
            if (squad != null)
                foreach (Vector3 mate in squad)
                    if (Flat(mate - o.Position).sqrMagnitude < 2.5f * 2.5f) score -= 4f; // spread out
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Turkish name for HUDs and debug windows.</summary>
    public static string Label(Tactic t)
    {
        switch (t)
        {
            case Tactic.TakeCover: return "Sipere geçiyor";
            case Tactic.Engage: return "Bakıp ateş ediyor";
            case Tactic.Suppress: return "Baskı ateşi";
            case Tactic.BlindFire: return "Kör ateş";
            case Tactic.Flank: return "Kuşatıyor";
            case Tactic.Advance: return "İlerliyor";
            case Tactic.Relocate: return "Yer değiştiriyor";
            case Tactic.Retreat: return "Geri çekiliyor";
            case Tactic.Reload: return "Şarjör değiştiriyor";
            case Tactic.EvadeGrenade: return "Bombadan kaçıyor";
            case Tactic.ThrowGrenade: return "Bomba atıyor";
            case Tactic.Ability: return "Özel yetenek";
            default: return "Saldırıyor";
        }
    }

    public static string Label(SquadRole r)
    {
        switch (r)
        {
            case SquadRole.Hold: return "Siperde";
            case SquadRole.Suppress: return "Baskıcı";
            case SquadRole.Flank: return "Kuşatıcı";
            case SquadRole.Grenadier: return "Bombacı";
            case SquadRole.Rush: return "Hücumcu";
            case SquadRole.Overwatch: return "Gözcü";
            default: return "—";
        }
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
