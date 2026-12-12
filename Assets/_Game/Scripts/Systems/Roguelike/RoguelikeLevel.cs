using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs one roguelike level: rooms in order (each opens when the one before is cleared), then the exit,
/// then the card screen, then the same scene again one level harder. Enemies get tougher by number and
/// type first, by a little health per level and by elites (more of them each level); picked upgrades,
/// weapons and medkits carry over. Keeps the run's tally for the end screen.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Roguelike/Bölüm Yöneticisi")]
public sealed class RoguelikeLevel : MonoBehaviour
{
    [Tooltip("Sırayla açılan odalar.")] public RoguelikeRoom[] rooms = new RoguelikeRoom[0];
    public RoguelikeExit exit;
    [Tooltip("Sandık üstündeki silahın (Rastgele Silah) seçtiği silahlar.")] public WeaponData[] weaponPool = new WeaponData[0];
    [Min(0f), Tooltip("Her bölümde düşman canına eklenen pay (0.1 = %10).")] public float healthPerLevel = 0.1f;
    [Min(2)] public int cardsShown = 3;
    [Tooltip("Sonraki bölüm sahnesi. Boşsa aynı sahne bir kademe zor açılır.")] public string nextScene = "";
    [Tooltip("Bölüm başına zorluk adı (son değer sürer).")] public string[] tierNames = { "Kolay", "Orta", "Zor", "Çok zor" };
    [Tooltip("Bölüm boyunca çalan müzik seti (boşsa sahnedekiler).")] public MusicSet music;

    public string TierName => tierNames == null || tierNames.Length == 0 ? "" : tierNames[Mathf.Clamp(Level - 1, 0, tierNames.Length - 1)];

    [Min(0f), Tooltip("Odada tek düşman kalınca bu kadar saniye sonra yeri işaretlenir.")] public float lastEnemyMarkDelay = 20f;

    [Header("Elitler ve ödüller")]
    [Tooltip("Bölüm başına bir düşmanın elit olma olasılığı (1. bölüm, 2. bölüm...). Tablo bitince son değer sürer.")]
    public float[] eliteChance = { 0f, 0.12f, 0.2f, 0.28f, 0.35f };
    [Tooltip("Elitin düşürdüğü ilk yardım çantası (Pref_AP_Ilkyardim_Cantasi).")] public GameObject medkitDrop;
    [Tooltip("Elitin ve odanın son düşmanının düşürdüğü cephane (Pref_AP_Cephane_Sandigi).")] public GameObject ammoDrop;
    [Range(0f, 1f), Tooltip("Elitin cephane yerine ilk yardım çantası düşürme olasılığı.")] public float eliteMedkitShare = 0.4f;
    [Tooltip("Patlayan elitin ve Zincirleme kartının patlama sesi.")] public SoundCue blastSound;

    private readonly HashSet<EnemyBrain> scaled = new HashSet<EnemyBrain>();
    private int lastAlive = -1;
    private float aliveSince;
    private EnemyBrain marked;
    private int current = -1;
    private float nextHud;
    private bool ending;
    private Vector3 lastDeath;
    private bool anyDeath;
    private string summary = "";

    public int Level => RoguelikeRun.Level;

    private void OnEnable()
    {
        GameLoop.StateChanged += OnRunState;
        MenuController.EndSummary = () => summary;
    }

    private void OnDisable()
    {
        GameLoop.StateChanged -= OnRunState;
        if (MenuController.EndSummary != null) MenuController.EndSummary = null;
    }

    private IEnumerator Start()
    {
        if (exit != null) exit.Reached += OnExit;
        yield return null;   // the player spawns and takes its loadout first
        RestorePlayer();
        if (music != null) MusicDirector.SetMusic(music);
        HudController.Toast("BÖLÜM " + Level + " · " + TierName.ToUpperInvariant(), 3.5f);
        NextRoom();
    }

    private void Update()
    {
        ScaleNewEnemies();
        UpdateAdrenaline();
        if (ending) return;
        if (current >= 0 && current < rooms.Length && rooms[current].Cleared) NextRoom();
        if (Time.unscaledTime >= nextHud)
        {
            nextHud = Time.unscaledTime + 0.25f;
            RefreshObjective();
        }
    }

    private void NextRoom()
    {
        current++;
        marked = null;
        lastAlive = -1;
        HudController.SetObjectiveMarker(null);
        if (current < rooms.Length)
        {
            if (current > 0)
            {
                HudController.Toast(rooms[current - 1].displayName + " temizlendi. Kapı açıldı.", 3f);
                DropRoomReward();
            }
            rooms[current].Begin(Level);
            return;
        }
        HudController.Toast("Bütün odalar temizlendi. Çıkışa git.", 3.5f);
        if (current > 0) DropRoomReward();
        if (exit != null)
        {
            exit.SetOpen(true);
            HudController.SetObjectiveMarker(exit.transform);
        }
    }

    private void RefreshObjective()
    {
        if (current < 0) return;
        if (current >= rooms.Length)
        {
            HudController.SetObjective("Bölüm " + Level + " · Çıkışa git");
            return;
        }
        RoguelikeRoom room = rooms[current];
        int alive = room.Alive;
        if (alive != lastAlive)
        {
            lastAlive = alive;
            aliveSince = Time.time;
        }
        // The last enemy of a room gets a marker after a while: a hidden one never blocks the level.
        EnemyBrain last = alive == 1 && Time.time - aliveSince > lastEnemyMarkDelay ? LastEnemy() : null;
        if (last != marked)
        {
            marked = last;
            HudController.SetObjectiveMarker(last != null ? last.transform : null);
            if (last != null) HudController.Toast("Son düşmanın yeri işaretlendi.", 3f);
        }
        HudController.SetObjective("Bölüm " + Level + " · " + room.displayName + " · " + alive + " düşman");
    }

    private static EnemyBrain LastEnemy()
    {
        foreach (EnemyBrain e in EnemyBrain.All)
            if (e != null && e.gameObject.activeInHierarchy && e.State != EnemyState.Dead) return e;
        return null;
    }

    /// <summary>Health grows a little per level (and with the Hırs curse); the damage cards work by thinning it.</summary>
    public float EnemyHealthFactor => (1f + healthPerLevel * (Level - 1)) * (RoguelikePerks.Stack(RoguelikePerks.Greed) > 0 ? 1.15f : 1f)
        / (1f + RoguelikeRun.DamageBonus);

    public float EliteChance
    {
        get
        {
            if (eliteChance == null || eliteChance.Length == 0) return 0f;
            return eliteChance[Mathf.Clamp(Level - 1, 0, eliteChance.Length - 1)];
        }
    }

    private void ScaleNewEnemies()
    {
        float factor = EnemyHealthFactor;
        foreach (EnemyBrain enemy in EnemyBrain.All)
        {
            if (enemy == null || enemy.Health == null || !scaled.Add(enemy)) continue;
            EnemyBrain e = enemy;
            enemy.Health.Died += info => OnEnemyDied(e, info);
            if (!Mathf.Approximately(factor, 1f))
            {
                enemy.Health.maximum *= factor;
                enemy.Health.Restore();
            }
            if (Random.value < EliteChance)
                RoguelikeElite.Make(enemy, (RoguelikeElite.Trait)Random.Range(0, 4));
        }
        scaled.RemoveWhere(e => e == null);
    }

    // ---- Kills ----

    private void OnEnemyDied(EnemyBrain enemy, DamageInfo info)
    {
        if (enemy == null) return;
        Vector3 at = enemy.transform.position;
        lastDeath = at;
        anyDeath = true;
        RoguelikeRun.Kills++;
        if (info.WeakPoint) RoguelikeRun.Headshots++;
        var elite = enemy.GetComponent<RoguelikeElite>();
        if (elite != null)
        {
            RoguelikeRun.Elites++;
            elite.OnDied(blastSound);
            HudController.Toast(RoguelikeElite.Name(elite.trait).ToUpperInvariant() + " ELİT ÖLDÜRÜLDÜ", 2f);
            Drop(Random.value < eliteMedkitShare ? medkitDrop : ammoDrop, at);
        }
        PlayerMotor player = PlayerMotor.Current;
        if (player == null) return;
        int leech = RoguelikePerks.Stack(RoguelikePerks.Leech) * 6 + RoguelikePerks.Stack(RoguelikePerks.Bloodlust) * 10;
        if (leech > 0 && player.TryGetComponent(out Health health)) health.Heal(leech);
        if (RoguelikePerks.Stack(RoguelikePerks.Scavenger) > 0 && PlayerWeapons.Current != null && PlayerWeapons.Current.Active != null)
        {
            PlayerWeapons.Slot slot = PlayerWeapons.Current.Active;
            int rounds = Mathf.Max(2, slot.data.magazine / 4) * RoguelikePerks.Stack(RoguelikePerks.Scavenger);
            slot.reserve = Mathf.Min(slot.data.maxReserve, slot.reserve + rounds);
            PlayerWeapons.Current.ShowOnHud();
        }
        if (RoguelikePerks.Stack(RoguelikePerks.Chain) > 0 && Random.value < 0.3f) StartCoroutine(ChainBlast(at + Vector3.up, player.gameObject));
    }

    private IEnumerator ChainBlast(Vector3 at, GameObject player)
    {
        yield return new WaitForSeconds(0.25f);
        Damage.Radial(at, 4f, 60f, DamageType.Explosion, player, 8f, true, 0f);
        Vfx.Play(VfxKind.Explosion, at, Vector3.up, 1f);
        AudioService.Play(blastSound, at);
        CameraShake.Add(0.25f);
    }

    /// <summary>Below 35% health the Adrenalin card adds damage and fills reflex twice as fast.</summary>
    private void UpdateAdrenaline()
    {
        if (RoguelikePerks.Stack(RoguelikePerks.Adrenaline) == 0) return;
        PlayerMotor player = PlayerMotor.Current;
        if (player == null || !player.TryGetComponent(out Health health)) return;
        bool low = health.Alive && health.Normalized < 0.35f;
        PlayerModifiers.Damage = low ? 1.4f : 1f;
        if (low && player.TryGetComponent(out PlayerReflex reflex) && !reflex.Active)
            reflex.AddCharge(Time.deltaTime / Mathf.Max(1f, reflex.rechargeSeconds));
    }

    /// <summary>The last enemy of a cleared room leaves ammo behind.</summary>
    private void DropRoomReward()
    {
        if (anyDeath) Drop(ammoDrop, lastDeath + Vector3.right * 0.6f);
    }

    private static void Drop(GameObject prefab, Vector3 at)
    {
        if (prefab == null) return;
        Vector3 ground = at + Vector3.up * 0.5f;
        if (Physics.Raycast(ground, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)) ground = hit.point;
        Instantiate(prefab, ground + Vector3.up * 0.05f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    private void RestorePlayer()
    {
        PlayerMotor motor = PlayerMotor.Current;
        if (motor == null) return;
        var health = motor.GetComponent<Health>();
        if (health != null)
        {
            if (!Mathf.Approximately(RoguelikeRun.BonusHealth, 0f))
            {
                health.maximum = Mathf.Max(30f, health.maximum + RoguelikeRun.BonusHealth);
                health.Restore();
            }
            health.Revived += OnRevived;
        }
        RoguelikePerks.ApplyToPlayer(motor);
        var kits = motor.GetComponent<PlayerMedkits>();
        if (kits != null && RoguelikeRun.Medkits > 0) kits.Add(RoguelikeRun.Medkits);
        PlayerWeapons weapons = PlayerWeapons.Current;
        if (weapons == null) return;
        foreach (RoguelikeRun.SavedWeapon saved in RoguelikeRun.Weapons)
        {
            if (saved.data == null) continue;
            if (!weapons.Owns(saved.data) && !weapons.Give(saved.data)) weapons.Swap(saved.data);
            foreach (PlayerWeapons.Slot slot in weapons.Slots)
            {
                if (slot.data != saved.data) continue;
                slot.magazine = saved.magazine;
                slot.reserve = saved.reserve;
            }
        }
        if (RoguelikeRun.Grenades >= 0) weapons.grenades = RoguelikeRun.Grenades;
        weapons.ShowOnHud();
    }

    private void OnRevived()
    {
        RoguelikeRun.ExtraLives = Mathf.Max(0, RoguelikeRun.ExtraLives - 1);
        HudController.Toast("İKİNCİ ŞANS", 2.5f);
        ScreenFlash.Flash(new Color(1f, 0.85f, 0.5f, 0.5f), 0.6f);
        if (PlayerReflex.Current != null) PlayerReflex.Current.AddCharge(1f);
    }

    private static void SavePlayer()
    {
        if (GameLoop.Current != null) RoguelikeRun.Seconds += GameLoop.Current.RunTime;
        PlayerMedkits kits = PlayerMedkits.Current;
        RoguelikeRun.Medkits = kits != null ? kits.Count : -1;
        RoguelikeRun.Weapons.Clear();
        PlayerWeapons weapons = PlayerWeapons.Current;
        if (weapons == null) return;
        foreach (PlayerWeapons.Slot slot in weapons.Slots)
            RoguelikeRun.Weapons.Add(new RoguelikeRun.SavedWeapon { data = slot.data, magazine = slot.magazine, reserve = slot.reserve });
        RoguelikeRun.Grenades = weapons.grenades;
    }

    private void OnExit()
    {
        if (ending) return;
        ending = true;
        HudController.SetObjectiveMarker(null);
        RoguelikeCards.Show("BÖLÜM " + Level + " TEMİZLENDİ · BİR KART SEÇ", DealCards(), OnPicked, PickedLine());
    }

    private static string PickedLine()
    {
        if (RoguelikeRun.Stacks.Count == 0) return "";
        var parts = new List<string>();
        foreach (var kv in RoguelikeRun.Stacks)
        {
            RoguelikePerks.Perk p = RoguelikePerks.Find(kv.Key);
            if (p == null || (p.max == 0 && p.rarity == RoguelikePerks.Rarity.Common)) continue;   // one-off gifts (ammo, health) are not lasting perks
            parts.Add(p.title + (kv.Value > 1 ? " ×" + kv.Value : ""));
        }
        return parts.Count == 0 ? "" : "Kartların: " + string.Join(" · ", parts);
    }

    private void OnPicked(RoguelikeCards.Card card)
    {
        card.apply?.Invoke();
        RoguelikeRun.Picked.Add(card.title);
        SavePlayer();
        RoguelikeRun.Level++;
        GameLoop.LoadScene(string.IsNullOrEmpty(nextScene) ? SceneManager.GetActiveScene().path : nextScene);
    }

    private List<RoguelikeCards.Card> DealCards()
    {
        // No weapon card: weapons come from the enemies (they drop theirs) and from the crate in the lobby.
        int count = cardsShown + (RoguelikePerks.Stack(RoguelikePerks.Greed) > 0 ? 1 : 0);
        var dealt = new List<RoguelikeCards.Card>();
        foreach (RoguelikePerks.Perk perk in RoguelikePerks.Deal(count, Level))
        {
            RoguelikePerks.Perk p = perk;
            string tier = RoguelikePerks.Tier(p);
            dealt.Add(new RoguelikeCards.Card
            {
                title = p.title + (tier.Length > 0 ? " " + tier : ""),
                description = RoguelikePerks.Describe(p),
                rarity = RoguelikePerks.RarityName(p.rarity),
                color = RoguelikePerks.RarityColor(p.rarity),
                apply = () => RoguelikePerks.Pick(p),
            });
        }
        return dealt;
    }

    private void OnRunState(RunState previous, RunState next)
    {
        if (next != RunState.Lost) return;
        summary = Summary();
        RoguelikeRun.Reset();
    }

    /// <summary>The end screen's lines: how far the run got, its tally, its cards and the best run so far.</summary>
    private string Summary()
    {
        const string BestLevel = "Roguelike_EnIyi_Bolum", BestKills = "Roguelike_EnIyi_Oldurme";
        int bestLevel = PlayerPrefs.GetInt(BestLevel, 0), bestKills = PlayerPrefs.GetInt(BestKills, 0);
        bool record = Level > bestLevel || (Level == bestLevel && RoguelikeRun.Kills > bestKills);
        if (record)
        {
            PlayerPrefs.SetInt(BestLevel, Level);
            PlayerPrefs.SetInt(BestKills, RoguelikeRun.Kills);
            PlayerPrefs.Save();
        }
        int seconds = Mathf.FloorToInt(RoguelikeRun.Seconds + (GameLoop.Current != null ? GameLoop.Current.RunTime : 0f));
        var sb = new System.Text.StringBuilder();
        sb.Append("<size=120%>BÖLÜM ").Append(Level).Append(" · ").Append(TierName.ToUpperInvariant()).Append("</size>\n");
        sb.Append(RoguelikeRun.Kills).Append(" öldürme  ·  ").Append(RoguelikeRun.Headshots).Append(" kafadan  ·  ")
            .Append(RoguelikeRun.Elites).Append(" elit  ·  koşu ").Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00")).Append('\n');
        string cards = PickedLine();
        if (cards.Length > 0) sb.Append("<size=85%>").Append(cards).Append("</size>\n");
        sb.Append(record ? "<color=#E8B04A>YENİ REKOR!</color>" : "En iyi: Bölüm " + bestLevel + " · " + bestKills + " öldürme");
        return sb.ToString();
    }
}
