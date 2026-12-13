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
    [Tooltip("Play'e basınca oyun başlık ekranıyla açılır. Bölüm geçerken ve R ile yeniden denerken açılmaz.")]
    public bool titleOnPlay = true;

    private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");
    private static bool titleShown;

    /// <summary>Upper case the Turkish way (i -> İ).</summary>
    public static string Upper(string text) => text.ToUpper(Turkish);

    public string TierName => tierNames == null || tierNames.Length == 0 ? "" : tierNames[Mathf.Clamp(Level - 1, 0, tierNames.Length - 1)];

    [Min(0f), Tooltip("Odada tek düşman kalınca bu kadar saniye sonra yeri işaretlenir.")] public float lastEnemyMarkDelay = 20f;

    [Header("Elitler ve ödüller")]
    [Tooltip("Bölüm başına bir düşmanın elit olma olasılığı (1. bölüm, 2. bölüm...). Tablo bitince son değer sürer.")]
    public float[] eliteChance = { 0f, 0.12f, 0.2f, 0.28f, 0.35f };
    [Tooltip("Elitin düşürdüğü ilk yardım çantası (Pref_AP_Ilkyardim_Cantasi).")] public GameObject medkitDrop;
    [Tooltip("Elitin ve odanın son düşmanının düşürdüğü cephane (Pref_AP_Cephane_Sandigi).")] public GameObject ammoDrop;
    [Range(0f, 1f), Tooltip("Elitin cephane yerine ilk yardım çantası düşürme olasılığı.")] public float eliteMedkitShare = 0.4f;
    [Tooltip("Patlayan elitin ve Zincirleme kartının patlama sesi.")] public SoundCue blastSound;

    [Header("Patron")]
    [Tooltip("Her birkaç bölümde son odaya gelen patron (Enemy_Agir).")] public EnemyBrain boss;
    [Min(0), Tooltip("Patron bu kadar bölümde bir gelir (3 = 3., 6., 9. bölüm; 0 = hiç).")] public int bossEvery = 3;
    [Min(1f), Tooltip("Patronun can çarpanı (bölüm başına +0,5 eklenir).")] public float bossHealth = 2.5f;
    private EnemyBrain bossAlive;
    private bool bossBeaten;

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

    /// <summary>A twist rolled for some levels from level 2: a danger with a reward.</summary>
    public enum LevelEvent { None, Reinforcements, Blitz, Bloodbath }
    [Range(0f, 1f), Tooltip("2. bölümden sonra bir bölümün olaylı olma olasılığı (takviye, yıldırım baskını, kan banyosu).")]
    public float eventChance = 0.5f;
    public LevelEvent Event { get; private set; }
    [Min(30f), Tooltip("Yıldırım baskını: bölümü bu kadar saniyede bitirene efsane kart.")] public float blitzSeconds = 240f;
    private float blitzLeft;

    public int Level => RoguelikeRun.Level;

    private void OnEnable()
    {
        GameLoop.StateChanged += OnRunState;
        MenuController.EndSummary = () => summary;
        MenuController.PauseSummary = PauseLines;
    }

    private void OnDisable()
    {
        GameLoop.StateChanged -= OnRunState;
        if (MenuController.EndSummary != null) MenuController.EndSummary = null;
        MenuController.PauseSummary = null;
    }

    private void Awake()
    {
        // The first load of a Play session opens on the title screen (the live level is its backdrop); a scene
        // without the menus has no title to show and starts at once.
        if (titleOnPlay && !titleShown && FindFirstObjectByType<MenuController>(FindObjectsInactive.Include) != null
            && FindFirstObjectByType<GameLoop>() is GameLoop loop) loop.startImmediately = false;
        titleShown = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => titleShown = false;

    private IEnumerator Start()
    {
        if (exit != null) exit.Reached += OnExit;
        // The title screen starts a new run: leaving a run for the main menu gives it up.
        bool title = GameLoop.Current != null && !GameLoop.Current.startImmediately;
        if (title) RoguelikeRun.Reset();
        yield return null;   // the player spawns and takes its loadout first
        // Behind the title screen the level waits: no enemies and no toast until Başla.
        while (GameLoop.Current != null && GameLoop.Current.State == RunState.Ready) yield return null;
        string rank = "";
        if (!RoguelikeRun.Started)
        {
            RoguelikeRun.Started = true;
            rank = RoguelikeRank.StartRun();
        }
        RestorePlayer();
        RoguelikeRoom.Reinforcements = false;
        Event = Level >= 2 && Random.value < eventChance ? (LevelEvent)Random.Range(1, 4) : LevelEvent.None;
        StartEvent();
        if (music != null) MusicDirector.SetMusic(music);
        string extra = Event != LevelEvent.None ? Upper(EventName(Event)) + ": " + EventText(Event) : rank;
        if (BossLevel) extra += (extra.Length > 0 ? "\n" : "") + "<color=#C080FF>Bu bölümün son odasında PATRON var.</color>";
        HudController.Toast("BÖLÜM " + Level + " · " + Upper(TierName) + (extra.Length > 0 ? "\n<size=60%>" + extra + "</size>" : ""), Event != LevelEvent.None ? 6f : 3.5f);
        NextRoom();
    }

    private void Update()
    {
        ScaleNewEnemies();
        UpdateAdrenaline();
        UpdateBlitz();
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
            if (current == rooms.Length - 1 && BossLevel) SpawnBoss(rooms[current]);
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
            HudController.SetObjective("Bölüm " + Level + EventTag + " · Çıkışa git");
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
        HudController.SetObjective("Bölüm " + Level + EventTag + " · " + room.displayName + " · " + alive + " düşman" + BossTag);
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
            if (Event == LevelEvent.Bloodbath) enemy.SetBoost(this, new EnemyBrain.Boost { speed = 1f, spread = 1f, fireInterval = 1f, reaction = 1f, damage = 1.25f });
            if (enemy == bossAlive)
            {
                ScaleBoss(enemy);
                continue;
            }
            if (Random.value < EliteChance * (Event == LevelEvent.Reinforcements ? 1.5f : 1f))
                RoguelikeElite.Make(enemy, (RoguelikeElite.Trait)Random.Range(0, 4));
        }
        scaled.RemoveWhere(e => e == null);
    }

    // ---- Level events ----

    public static string EventName(LevelEvent e) => e switch
    {
        LevelEvent.Reinforcements => "Takviye",
        LevelEvent.Blitz => "Yıldırım baskını",
        LevelEvent.Bloodbath => "Kan banyosu",
        _ => "",
    };

    public static string EventText(LevelEvent e) => e switch
    {
        LevelEvent.Reinforcements => "her odaya kısa süre sonra ikinci dalga gelir, elitler sık. Bölüm sonunda bir kart fazla.",
        LevelEvent.Blitz => "bölümü süre bitmeden temizlersen efsane bir kart ve bir kart fazla.",
        LevelEvent.Bloodbath => "düşmanlar %25 daha çok vurur. Her öldürme 5 can verir.",
        _ => "",
    };

    private bool BossLevel => boss != null && bossEvery > 0 && Level % bossEvery == 0;

    /// <summary>
    /// The boss joins the last room on its floor, at the spawn point farthest from the player (a raised sniper
    /// perch would keep the big fight out of reach): much more health, harder hitting, a purple sign.
    /// </summary>
    private void SpawnBoss(RoguelikeRoom room)
    {
        float floor = float.MaxValue;
        foreach (RoguelikeRoom.Group g in room.groups)
            if (g.encounter != null)
                foreach (Transform p in g.encounter.spawnPoints)
                    if (p != null) floor = Mathf.Min(floor, p.position.y);
        Vector3 player = PlayerMotor.Current != null ? PlayerMotor.Current.transform.position : room.transform.position;
        Transform point = null;
        float farthest = -1f;
        foreach (RoguelikeRoom.Group g in room.groups)
        {
            if (g.encounter == null) continue;
            foreach (Transform p in g.encounter.spawnPoints)
            {
                if (p == null || p.position.y > floor + 1f) continue;
                float d = (p.position - player).sqrMagnitude;
                if (d > farthest) { farthest = d; point = p; }
            }
        }
        if (point == null) return;
        bossAlive = Instantiate(boss, point.position, point.rotation);
        bossAlive.name = "Patron";
        RoguelikeElite.Make(bossAlive, RoguelikeElite.Trait.Boss);
        room.AddExtra(bossAlive);
        HudController.Toast("PATRON GELDİ", 3f);
    }

    /// <summary>Health of the boss, scaled once the level's own scaling has run (see ScaleNewEnemies).</summary>
    private void ScaleBoss(EnemyBrain enemy)
    {
        if (enemy != bossAlive || enemy.Health == null) return;
        enemy.Health.maximum *= bossHealth + 0.5f * Level;
        enemy.Health.Restore();
    }

    private string BossTag
    {
        get
        {
            if (bossAlive == null || bossAlive.Health == null || !bossAlive.Health.Alive) return "";
            return " · <color=#C080FF>PATRON %" + Mathf.CeilToInt(bossAlive.Health.Normalized * 100f) + "</color>";
        }
    }

    private string EventTag
    {
        get
        {
            if (Event == LevelEvent.None) return "";
            if (Event != LevelEvent.Blitz) return " · " + EventName(Event);
            if (blitzLeft <= 0f) return " · Süre doldu";
            int s = Mathf.CeilToInt(blitzLeft);
            return " · <color=#E8B04A>" + s / 60 + ":" + (s % 60).ToString("00") + "</color>";
        }
    }

    /// <summary>The blitz was beaten: time was left when the exit was reached.</summary>
    private bool BlitzWon => Event == LevelEvent.Blitz && blitzLeft > 0f;

    private void StartEvent()
    {
        RoguelikeRoom.Reinforcements = Event == LevelEvent.Reinforcements;
        blitzLeft = Event == LevelEvent.Blitz ? blitzSeconds : 0f;
    }

    private void UpdateBlitz()
    {
        if (Event != LevelEvent.Blitz || blitzLeft <= 0f || ending) return;
        if (GameLoop.Current != null && !GameLoop.Current.IsRunning) return;
        blitzLeft -= Time.deltaTime;
        if (blitzLeft <= 0f) HudController.Toast("SÜRE DOLDU · Efsane kart kaçtı", 3f);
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
        if (enemy == bossAlive)
        {
            bossBeaten = true;
            HudController.Toast("PATRON ÖLDÜRÜLDÜ · Bölüm sonunda efsane kart", 3f);
            Drop(medkitDrop, at + Vector3.forward * 0.5f);
            Drop(ammoDrop, at - Vector3.forward * 0.5f);
        }
        else if (elite != null)
        {
            RoguelikeRun.Elites++;
            elite.OnDied(blastSound);
            HudController.Toast(Upper(RoguelikeElite.Name(elite.trait)) + " ELİT ÖLDÜRÜLDÜ", 2f);
            Drop(Random.value < eliteMedkitShare ? medkitDrop : ammoDrop, at);
        }
        PlayerMotor player = PlayerMotor.Current;
        if (player == null) return;
        int leech = RoguelikePerks.Stack(RoguelikePerks.Leech) * 6 + RoguelikePerks.Stack(RoguelikePerks.Bloodlust) * 10
            + (Event == LevelEvent.Bloodbath ? 5 : 0);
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
        // The carried guns replace the starting loadout, in their order: a swapped-out starting gun stays gone.
        var carried = new List<PlayerWeapons.Slot>();
        foreach (RoguelikeRun.SavedWeapon saved in RoguelikeRun.Weapons)
            if (saved.data != null) carried.Add(new PlayerWeapons.Slot { data = saved.data, magazine = saved.magazine, reserve = saved.reserve });
        if (carried.Count > 0) weapons.SetSlots(carried, RoguelikeRun.ActiveWeapon);
        if (RoguelikeRun.Grenades >= 0) weapons.grenades = RoguelikeRun.Grenades;
        if (RoguelikeRun.StartGrenades > 0) weapons.grenades = Mathf.Min(weapons.maxGrenades, weapons.grenades + RoguelikeRun.StartGrenades);
        RoguelikeRun.StartGrenades = 0;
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
        for (int i = 0; i < weapons.Slots.Count; i++)
        {
            PlayerWeapons.Slot slot = weapons.Slots[i];
            RoguelikeRun.Weapons.Add(new RoguelikeRun.SavedWeapon { data = slot.data, magazine = slot.magazine, reserve = slot.reserve });
            if (slot == weapons.Active) RoguelikeRun.ActiveWeapon = i;
        }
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
        int count = Mathf.Min(4, cardsShown + (RoguelikePerks.Stack(RoguelikePerks.Greed) > 0 ? 1 : 0) + RoguelikeRun.ExtraCards
            + (Event == LevelEvent.Reinforcements || BlitzWon ? 1 : 0));
        var dealt = new List<RoguelikeCards.Card>();
        foreach (RoguelikePerks.Perk perk in RoguelikePerks.Deal(count, Level, BlitzWon || bossBeaten))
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

    /// <summary>The pause screen's lines: where the run is, its event, its cards and the rank.</summary>
    private string PauseLines()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("<size=120%>BÖLÜM ").Append(Level).Append(" · ").Append(Upper(TierName)).Append("</size>\n");
        if (Event != LevelEvent.None) sb.Append(Upper(EventName(Event))).Append(": ").Append(EventText(Event)).Append('\n');
        sb.Append(RoguelikeRun.Kills).Append(" öldürme  ·  ").Append(RoguelikeRun.Headshots).Append(" kafadan  ·  ").Append(RoguelikeRun.Elites).Append(" elit\n");
        string cards = PickedLine();
        sb.Append(cards.Length > 0 ? cards : "Henüz kart yok: bölüm sonunda seçersin.").Append('\n');
        int points = RoguelikeRank.Points;
        sb.Append("<size=85%>Rütbe: ").Append(RoguelikeRank.Name(RoguelikeRank.RankOf(points))).Append(" (").Append(points).Append(" puan)</size>");
        return sb.ToString();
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
        sb.Append("<size=120%>BÖLÜM ").Append(Level).Append(" · ").Append(Upper(TierName)).Append("</size>\n");
        sb.Append(RoguelikeRun.Kills).Append(" öldürme  ·  ").Append(RoguelikeRun.Headshots).Append(" kafadan  ·  ")
            .Append(RoguelikeRun.Elites).Append(" elit  ·  koşu ").Append(seconds / 60).Append(':').Append((seconds % 60).ToString("00")).Append('\n');
        string cards = PickedLine();
        if (cards.Length > 0) sb.Append("<size=85%>").Append(cards).Append("</size>\n");
        sb.Append(record ? "<color=#E8B04A>YENİ REKOR!</color>" : "En iyi: Bölüm " + bestLevel + " · " + bestKills + " öldürme");
        sb.Append("\n\n").Append(RoguelikeRank.Award(RoguelikeRank.Score(Level, RoguelikeRun.Kills, RoguelikeRun.Headshots, RoguelikeRun.Elites)));
        return sb.ToString();
    }
}
