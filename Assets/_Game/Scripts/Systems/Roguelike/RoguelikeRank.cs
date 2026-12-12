using UnityEngine;

/// <summary>
/// Progress that outlives a run: every run ends with points (kills, headshots, elites, levels cleared)
/// that raise the player's rank, saved in PlayerPrefs. Each rank gives a small head start to every new
/// run, so even a short, failed run moves the player forward.
/// </summary>
public static class RoguelikeRank
{
    private const string PointsKey = "Roguelike_Rutbe_Puan";

    private static readonly string[] Names = { "Er", "Onbaşı", "Çavuş", "Başçavuş", "Asteğmen", "Teğmen", "Yüzbaşı" };
    private static readonly int[] Thresholds = { 0, 40, 100, 180, 280, 400, 550 };
    /// <summary>What reaching each rank adds to every new run (index = rank).</summary>
    private static readonly string[] Rewards =
    {
        "",
        "1 ilk yardım çantasıyla başlarsın",
        "+1 el bombasıyla başlarsın",
        "+%10 hasarla başlarsın",
        "+15 canla başlarsın",
        "refleks %25 uzun sürer",
        "kart ekranlarında bir kart fazla",
    };

    public static int Points => PlayerPrefs.GetInt(PointsKey, 0);

    /// <summary>0 = Er.</summary>
    public static int RankOf(int points)
    {
        int rank = 0;
        for (int i = 0; i < Thresholds.Length; i++) if (points >= Thresholds[i]) rank = i;
        return rank;
    }

    public static int Rank => RankOf(Points);
    public static string Name(int rank) => Names[Mathf.Clamp(rank, 0, Names.Length - 1)];

    /// <summary>Points a run is worth.</summary>
    public static int Score(int level, int kills, int headshots, int elites) => kills + headshots + elites * 5 + (level - 1) * 15;

    /// <summary>Adds the run's points; returns a line for the end screen.</summary>
    public static string Award(int points)
    {
        int before = Points, after = before + Mathf.Max(0, points);
        PlayerPrefs.SetInt(PointsKey, after);
        PlayerPrefs.Save();
        int oldRank = RankOf(before), rank = RankOf(after);
        string line = "RÜTBE: " + RoguelikeLevel.Upper(Name(rank)) + "  (+" + points + " puan)";
        if (rank > oldRank) line += "\n<color=#E8B04A>TERFİ! Artık " + Rewards[rank] + ".</color>";
        else if (rank + 1 < Thresholds.Length)
            line += "\n<size=85%>" + Name(rank + 1) + " için " + (Thresholds[rank + 1] - after) + " puan: " + Rewards[rank + 1] + "</size>";
        return line;
    }

    /// <summary>The head start of the current rank, put into a fresh run (before the level restores the player).</summary>
    public static string StartRun()
    {
        int rank = Rank;
        if (rank >= 1) RoguelikeRun.FreeMedkits += 1;
        if (rank >= 2) RoguelikeRun.StartGrenades += 1;
        if (rank >= 3) RoguelikeRun.DamageBonus += 0.1f;
        if (rank >= 4) RoguelikeRun.BonusHealth += 15f;
        if (rank >= 5) RoguelikeRun.ReflexBonus += 0.25f;
        if (rank >= 6) RoguelikeRun.ExtraCards += 1;
        return rank == 0 ? "" : "Rütbe: " + Name(rank);
    }

    /// <summary>Every reward the current rank brings, for a menu or a tooltip.</summary>
    public static string Unlocked()
    {
        int rank = Rank;
        var parts = new System.Collections.Generic.List<string>();
        for (int i = 1; i <= rank; i++) parts.Add(Rewards[i]);
        return string.Join(", ", parts);
    }
}
