using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs one roguelike level: rooms in order (each opens when the one before is cleared), then the exit,
/// then the card screen, then the same scene again one level harder. Enemies get tougher by number and
/// type first and by a little health per level; picked upgrades and weapons carry over.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Roguelike/Bölüm Yöneticisi")]
public sealed class RoguelikeLevel : MonoBehaviour
{
    [Tooltip("Sırayla açılan odalar.")] public RoguelikeRoom[] rooms = new RoguelikeRoom[0];
    public RoguelikeExit exit;
    [Tooltip("\"Yeni silah\" kartının seçtiği silahlar.")] public WeaponData[] weaponPool = new WeaponData[0];
    [Min(0f), Tooltip("Her bölümde düşman canına eklenen pay (0.1 = %10).")] public float healthPerLevel = 0.1f;
    [Min(2)] public int cardsShown = 3;
    [Tooltip("Sonraki bölüm sahnesi. Boşsa aynı sahne bir kademe zor açılır.")] public string nextScene = "";
    [Tooltip("Bölüm başına zorluk adı (son değer sürer).")] public string[] tierNames = { "Kolay", "Orta", "Zor", "Çok zor" };
    [Tooltip("Bölüm boyunca çalan müzik seti (boşsa sahnedekiler).")] public MusicSet music;

    public string TierName => tierNames == null || tierNames.Length == 0 ? "" : tierNames[Mathf.Clamp(Level - 1, 0, tierNames.Length - 1)];

    [Min(0f), Tooltip("Odada tek düşman kalınca bu kadar saniye sonra yeri işaretlenir.")] public float lastEnemyMarkDelay = 20f;

    private readonly HashSet<EnemyBrain> scaled = new HashSet<EnemyBrain>();
    private int lastAlive = -1;
    private float aliveSince;
    private EnemyBrain marked;
    private int current = -1;
    private float nextHud;
    private bool ending;

    public int Level => RoguelikeRun.Level;

    private void OnEnable() => GameLoop.StateChanged += OnRunState;
    private void OnDisable() => GameLoop.StateChanged -= OnRunState;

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
            if (current > 0) HudController.Toast(rooms[current - 1].displayName + " temizlendi. Kapı açıldı.", 3f);
            rooms[current].Begin(Level);
            return;
        }
        HudController.Toast("Bütün odalar temizlendi. Çıkışa git.", 3.5f);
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

    /// <summary>Health grows a little per level; the damage card works by thinning it.</summary>
    public float EnemyHealthFactor => (1f + healthPerLevel * (Level - 1)) / (1f + RoguelikeRun.DamageBonus);

    private void ScaleNewEnemies()
    {
        float factor = EnemyHealthFactor;
        foreach (EnemyBrain enemy in EnemyBrain.All)
        {
            if (enemy == null || enemy.Health == null || !scaled.Add(enemy)) continue;
            if (Mathf.Approximately(factor, 1f)) continue;
            enemy.Health.maximum *= factor;
            enemy.Health.Restore();
        }
        scaled.RemoveWhere(e => e == null);
    }

    private void RestorePlayer()
    {
        PlayerMotor motor = PlayerMotor.Current;
        if (motor == null) return;
        var health = motor.GetComponent<Health>();
        if (health != null && RoguelikeRun.BonusHealth > 0f)
        {
            health.maximum += RoguelikeRun.BonusHealth;
            health.Restore();
        }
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

    private static void SavePlayer()
    {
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
        RoguelikeCards.Show("BÖLÜM " + Level + " TEMİZLENDİ · BİR KART SEÇ", DealCards(), OnPicked);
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
        var pool = new List<RoguelikeCards.Card>();
        PlayerWeapons weapons = PlayerWeapons.Current;
        var fresh = new List<WeaponData>();
        foreach (WeaponData w in weaponPool) if (w != null && weapons != null && !weapons.Owns(w)) fresh.Add(w);
        if (fresh.Count > 0)
        {
            WeaponData w = fresh[Random.Range(0, fresh.Count)];
            pool.Add(new RoguelikeCards.Card
            {
                title = "Yeni silah\n" + w.displayName,
                description = w.displayName + " eline geçer. Ellerin doluysa elindeki silahla değişir.",
                color = new Color(0.86f, 0.42f, 0.3f),
                apply = () => { if (weapons != null && !weapons.Give(w)) weapons.Swap(w); },
            });
        }
        pool.Add(new RoguelikeCards.Card
        {
            title = "+30 mermi",
            description = "Taşıdığın her silaha 30 yedek mermi.",
            color = new Color(0.85f, 0.7f, 0.3f),
            apply = () =>
            {
                if (weapons == null) return;
                foreach (PlayerWeapons.Slot slot in weapons.Slots) slot.reserve = Mathf.Min(slot.data.maxReserve, slot.reserve + 30);
            },
        });
        pool.Add(new RoguelikeCards.Card
        {
            title = "+25 can",
            description = "En yüksek canın kalıcı olarak 25 artar.",
            color = new Color(0.45f, 0.75f, 0.45f),
            apply = () => RoguelikeRun.BonusHealth += 25f,
        });
        pool.Add(new RoguelikeCards.Card
        {
            title = "+%15 hasar",
            description = "Bütün silahların kalıcı olarak %15 daha çok hasar verir.",
            color = new Color(0.9f, 0.35f, 0.35f),
            apply = () => RoguelikeRun.DamageBonus += 0.15f,
        });
        if (weapons != null && weapons.grenades < weapons.maxGrenades)
            pool.Add(new RoguelikeCards.Card
            {
                title = "+2 el bombası",
                description = "İki el bombası (en çok " + weapons.maxGrenades + " taşınır).",
                color = new Color(0.4f, 0.6f, 0.85f),
                apply = () => weapons.AddGrenades(2),
            });

        var dealt = new List<RoguelikeCards.Card>();
        // A new weapon is the headline card: it is always offered while one is left.
        if (fresh.Count > 0) { dealt.Add(pool[0]); pool.RemoveAt(0); }
        while (dealt.Count < cardsShown && pool.Count > 0)
        {
            int i = Random.Range(0, pool.Count);
            dealt.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return dealt;
    }

    private void OnRunState(RunState previous, RunState next)
    {
        if (next == RunState.Lost) RoguelikeRun.Reset();
    }
}
