using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The roguelike's upgrade cards: common, rare and legendary perks plus curses (a strong gain with a
/// cost). Picked perks are counted in RoguelikeRun.Stacks; <see cref="ApplyToPlayer"/> turns the counts
/// into the player's modifiers at the start of every level, and the level director runs the on-kill ones.
/// </summary>
public static class RoguelikePerks
{
    public enum Rarity { Common, Rare, Legendary, Curse }

    public sealed class Perk
    {
        public string id;
        public string title;
        public Rarity rarity;
        /// <summary>Most times it can be taken (0 = no limit).</summary>
        public int max = 1;
        /// <summary>Card text; gets the stack count the card would bring the perk to.</summary>
        public Func<int, string> describe;
        /// <summary>Extra rule for when the card may show up.</summary>
        public Func<bool> available;
        /// <summary>Done once when the card is picked (on top of the stack count).</summary>
        public Action onPick;
    }

    // Ids are saved in RoguelikeRun.Stacks while a run lasts; the on-kill effects look them up.
    public const string Ammo = "mermi", Health = "can", Damage = "hasar", Grenades = "bomba", Pocket = "cep",
        Hands = "eller", Feet = "ayak", Trigger = "tetik", Eye = "kafa", Leech = "kan", Kevlar = "kevlar",
        LongReflex = "refleks", Butcher = "kasap", Scavenger = "yagma", Chain = "zincir", SecondChance = "ikinci",
        Adrenaline = "adrenalin", GlassCannon = "cam", Greed = "hirs", Bloodlust = "kana_susamis";

    public static readonly Perk[] All =
    {
        // ---- Common ----
        new Perk { id = Ammo, title = "+30 mermi", rarity = Rarity.Common, max = 0,
            describe = n => "Taşıdığın her silaha 30 yedek mermi.",
            onPick = () =>
            {
                PlayerWeapons w = PlayerWeapons.Current;
                if (w == null) return;
                foreach (PlayerWeapons.Slot slot in w.Slots) slot.reserve = Mathf.Min(slot.data.maxReserve, slot.reserve + 30);
            } },
        new Perk { id = Health, title = "+25 can", rarity = Rarity.Common, max = 0,
            describe = n => "En yüksek canın kalıcı olarak 25 artar.",
            onPick = () => RoguelikeRun.BonusHealth += 25f },
        new Perk { id = Damage, title = "+%15 hasar", rarity = Rarity.Common, max = 5,
            describe = n => "Bütün silahların kalıcı olarak %15 daha çok hasar verir.",
            onPick = () => RoguelikeRun.DamageBonus += 0.15f },
        new Perk { id = Grenades, title = "+2 el bombası", rarity = Rarity.Common, max = 0,
            describe = n => "İki el bombası.",
            available = () => PlayerWeapons.Current != null && PlayerWeapons.Current.grenades < PlayerWeapons.Current.maxGrenades,
            onPick = () => PlayerWeapons.Current?.AddGrenades(2) },
        new Perk { id = Pocket, title = "Geniş cep", rarity = Rarity.Common, max = 3,
            describe = n => "Bir ilk yardım çantası daha taşırsın (en çok " + (3 + n) + ") ve hemen bir çanta alırsın.",
            onPick = () => RoguelikeRun.FreeMedkits++ },
        new Perk { id = Hands, title = "Hızlı eller", rarity = Rarity.Common, max = 3,
            describe = n => "Şarjör değiştirmek %20 daha kısa sürer." },
        new Perk { id = Feet, title = "Hafif adım", rarity = Rarity.Common, max = 3,
            describe = n => "Yürüme, koşma ve kayma hızın %8 artar." },

        // ---- Rare ----
        new Perk { id = Trigger, title = "Seri tetik", rarity = Rarity.Rare, max = 3,
            describe = n => "Bütün silahlar %15 daha hızlı ateş eder." },
        new Perk { id = Eye, title = "Keskin göz", rarity = Rarity.Rare, max = 3,
            describe = n => "Kafa vuruşları %35 daha çok hasar verir." },
        new Perk { id = Leech, title = "Kan emici", rarity = Rarity.Rare, max = 3,
            describe = n => "Öldürdüğün her düşman sana " + 6 * n + " can verir." },
        new Perk { id = Kevlar, title = "Kevlar", rarity = Rarity.Rare, max = 3,
            describe = n => "Aldığın bütün hasar %12 azalır." },
        new Perk { id = LongReflex, title = "Uzun refleks", rarity = Rarity.Rare, max = 2,
            describe = n => "Refleks (X) %40 uzun sürer, öldürmeler göstergeyi %50 daha çok doldurur." },
        new Perk { id = Butcher, title = "Kasap", rarity = Rarity.Rare, max = 2,
            describe = n => "Bıçak (V) %60 daha çok hasar verir." },
        new Perk { id = Scavenger, title = "Yağmacı", rarity = Rarity.Rare, max = 2,
            describe = n => "Her öldürmede elindeki silaha çeyrek şarjör yedek mermi gelir." },

        // ---- Legendary ----
        new Perk { id = Chain, title = "Zincirleme", rarity = Rarity.Legendary, max = 1,
            describe = n => "Öldürdüğün düşman %30 olasılıkla patlar ve yakınındakilere 60 hasar verir. Sana zarar vermez." },
        new Perk { id = SecondChance, title = "İkinci şans", rarity = Rarity.Legendary, max = 0,
            describe = n => "Öldürücü bir darbeden bir kez yarı canla kalkarsın.",
            available = () => RoguelikeRun.ExtraLives == 0,
            onPick = () => RoguelikeRun.ExtraLives++ },
        new Perk { id = Adrenaline, title = "Adrenalin", rarity = Rarity.Legendary, max = 1,
            describe = n => "Canın %35'in altındayken %40 daha çok hasar verirsin ve refleks iki kat hızlı dolar." },

        // ---- Curses: a big gain that costs something ----
        new Perk { id = GlassCannon, title = "Cam top", rarity = Rarity.Curse, max = 1,
            describe = n => "+%40 hasar.\n<color=#E06060>En yüksek canın 35 azalır.</color>",
            onPick = () => { RoguelikeRun.DamageBonus += 0.4f; RoguelikeRun.BonusHealth -= 35f; } },
        new Perk { id = Greed, title = "Hırs", rarity = Rarity.Curse, max = 1,
            describe = n => "Bundan sonra her bölüm sonunda bir kart fazla görürsün.\n<color=#E06060>Düşmanların canı %15 artar.</color>" },
        new Perk { id = Bloodlust, title = "Kana susamış", rarity = Rarity.Curse, max = 1,
            describe = n => "Her öldürmede 10 can.\n<color=#E06060>Can kendiliğinden yenilenmez, ilk yardım çantası 20 can verir.</color>" },
    };

    public static int Stack(string id) => RoguelikeRun.Stacks.TryGetValue(id, out int n) ? n : 0;

    public static Perk Find(string id)
    {
        foreach (Perk p in All) if (p.id == id) return p;
        return null;
    }

    public static string RarityName(Rarity r) => r switch
    {
        Rarity.Rare => "NADİR",
        Rarity.Legendary => "EFSANE",
        Rarity.Curse => "LANET",
        _ => "SIRADAN",
    };

    public static Color RarityColor(Rarity r) => r switch
    {
        Rarity.Rare => new Color(0.35f, 0.62f, 0.95f),
        Rarity.Legendary => new Color(0.98f, 0.68f, 0.2f),
        Rarity.Curse => new Color(0.78f, 0.25f, 0.4f),
        _ => new Color(0.72f, 0.72f, 0.68f),
    };

    private static bool Offerable(Perk p)
    {
        if (p.max > 0 && Stack(p.id) >= p.max) return false;
        return p.available == null || p.available();
    }

    /// <summary>Draws distinct cards: rarer ones grow likelier level by level, from level 2 a curse may take one slot, and a won blitz makes the first legendary.</summary>
    public static List<Perk> Deal(int count, int level, bool legendary = false)
    {
        var dealt = new List<Perk>();
        bool curse = level >= 2 && Random.value < 0.3f;
        for (int i = 0; i < count; i++)
        {
            Rarity want = curse && i == count - 1 ? Rarity.Curse : legendary && i == 0 ? Rarity.Legendary : RollRarity(level);
            Perk p = Draw(want, dealt) ?? Draw(Rarity.Common, dealt) ?? Draw(Rarity.Rare, dealt);
            if (p != null) dealt.Add(p);
        }
        // Rarest first, curse last: the screen reads left to right from best to riskiest.
        dealt.Sort((a, b) => Order(a.rarity).CompareTo(Order(b.rarity)));
        return dealt;
    }

    private static int Order(Rarity r) => r == Rarity.Legendary ? 0 : r == Rarity.Rare ? 1 : r == Rarity.Common ? 2 : 3;

    private static Rarity RollRarity(int level)
    {
        float legendary = Mathf.Min(0.2f, 0.06f + 0.03f * (level - 1));
        float rare = 0.34f;
        float roll = Random.value;
        return roll < legendary ? Rarity.Legendary : roll < legendary + rare ? Rarity.Rare : Rarity.Common;
    }

    private static Perk Draw(Rarity rarity, List<Perk> taken)
    {
        var pool = new List<Perk>();
        foreach (Perk p in All)
            if (p.rarity == rarity && !taken.Contains(p) && Offerable(p)) pool.Add(p);
        return pool.Count == 0 ? null : pool[Random.Range(0, pool.Count)];
    }

    /// <summary>Counts the pick, runs its one-off effect.</summary>
    public static void Pick(Perk p)
    {
        RoguelikeRun.Stacks[p.id] = Stack(p.id) + 1;
        p.onPick?.Invoke();
    }

    /// <summary>The card text for taking it once more.</summary>
    public static string Describe(Perk p) => p.describe != null ? p.describe(Stack(p.id) + 1) : "";

    /// <summary>Roman numeral of the level this pick brings it to ("" for the first).</summary>
    public static string Tier(Perk p)
    {
        int next = Stack(p.id) + 1;
        if (next <= 1 || p.max == 0) return "";
        return next switch { 2 => "II", 3 => "III", 4 => "IV", _ => "V" };
    }

    /// <summary>Sets the player's lasting modifiers from the picked perks (start of every level).</summary>
    public static void ApplyToPlayer(PlayerMotor motor)
    {
        PlayerModifiers.Reset();
        PlayerModifiers.ReloadSpeed = 1f + 0.25f * Stack(Hands);
        PlayerModifiers.FireRate = 1f + 0.15f * Stack(Trigger);
        PlayerModifiers.Headshot = 1f + 0.35f * Stack(Eye);
        PlayerModifiers.Knife = 1f + 0.6f * Stack(Butcher);
        if (motor == null) return;
        if (Stack(Feet) > 0) motor.SetSpeedMultiplier(typeof(RoguelikePerks), 1f + 0.08f * Stack(Feet));
        var health = motor.GetComponent<global::Health>();
        if (health != null)
        {
            health.IncomingScale = Mathf.Pow(0.88f, Stack(Kevlar));
            health.ExtraLives = RoguelikeRun.ExtraLives;
            if (Stack(Bloodlust) > 0) health.regenPerSecond = 0f;
        }
        var reflex = motor.GetComponent<PlayerReflex>();
        if (reflex != null)
        {
            reflex.DurationScale = 1f + 0.4f * Stack(LongReflex) + RoguelikeRun.ReflexBonus;
            reflex.killCharge *= 1f + 0.5f * Stack(LongReflex);
        }
        var kits = motor.GetComponent<PlayerMedkits>();
        if (kits != null)
        {
            kits.max += Stack(Pocket);
            if (Stack(Bloodlust) > 0) kits.healAmount = 20f;
            if (RoguelikeRun.FreeMedkits > 0) kits.Add(RoguelikeRun.FreeMedkits);
            RoguelikeRun.FreeMedkits = 0;
        }
    }
}
