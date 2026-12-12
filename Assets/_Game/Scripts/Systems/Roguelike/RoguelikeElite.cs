using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// An elite enemy: one trait (armoured, enraged, nimble, volatile) on top of its type, shown by a
/// coloured glow and a marker over its head with the trait's name. Elites are tougher and drop supplies; the volatile one blows up a moment
/// after it dies. The level director makes them (more of them level by level).
/// </summary>
[AddComponentMenu("Hadebameyi/Roguelike/Elit Düşman")]
public sealed class RoguelikeElite : MonoBehaviour
{
    /// <summary>Values are random-rolled by index (0-3): keep Boss last.</summary>
    public enum Trait { Armored, Enraged, Nimble, Volatile, Boss }

    public Trait trait;

    private EnemyBrain brain;
    private Light glow;
    private Transform marker;
    private float phase;

    public static string Name(Trait t) => t switch
    {
        Trait.Armored => "Zırhlı",
        Trait.Enraged => "Öfkeli",
        Trait.Nimble => "Çevik",
        Trait.Boss => "Patron",
        _ => "Patlayan",
    };

    public static Color Tint(Trait t) => t switch
    {
        Trait.Armored => new Color(0.45f, 0.7f, 1f),
        Trait.Enraged => new Color(1f, 0.25f, 0.2f),
        Trait.Nimble => new Color(1f, 0.85f, 0.25f),
        Trait.Boss => new Color(0.8f, 0.4f, 1f),
        _ => new Color(1f, 0.5f, 0.1f),
    };

    /// <summary>Turns the enemy into an elite with the trait (once).</summary>
    public static RoguelikeElite Make(EnemyBrain enemy, Trait trait)
    {
        if (enemy == null || enemy.GetComponent<RoguelikeElite>() != null) return null;
        var elite = enemy.gameObject.AddComponent<RoguelikeElite>();
        elite.trait = trait;
        elite.brain = enemy;
        float health = 1.3f;
        var boost = EnemyBrain.Boost.None;
        switch (trait)
        {
            case Trait.Armored:
                health = 2.1f;
                boost.speed = 0.9f;
                break;
            case Trait.Enraged:
                boost.damage = 1.35f;
                boost.fireInterval = 0.7f;
                boost.reaction = 0.75f;
                break;
            case Trait.Nimble:
                boost.speed = 1.4f;
                boost.reaction = 0.8f;
                boost.spread = 0.85f;
                break;
            case Trait.Boss:
                health = 1f;   // the level director sizes a boss's health
                boost.damage = 1.3f;
                boost.fireInterval = 0.8f;
                boost.reaction = 0.8f;
                boost.spread = 0.8f;
                break;
        }
        enemy.SetBoost(elite, boost);
        if (enemy.Health != null)
        {
            enemy.Health.maximum *= health;
            enemy.Health.Restore();
        }
        elite.AddGlow();
        return elite;
    }

    private void AddGlow()
    {
        var go = new GameObject("Elit_Isik");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.3f, 0.35f);
        glow = go.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = Tint(trait);
        glow.range = 3.2f;
        glow.intensity = 2.5f;
        glow.shadows = LightShadows.None;
        phase = Random.value * 6f;
        AddMarker();
    }

    /// <summary>A small world-space sign over the head: a diamond in the trait's colour and its name.</summary>
    private void AddMarker()
    {
        var go = new GameObject("Elit_Isaret", typeof(RectTransform));
        marker = go.transform;
        marker.SetParent(transform, false);
        marker.localPosition = new Vector3(0f, 2.25f, 0f);
        marker.localScale = Vector3.one * 0.01f;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)marker).sizeDelta = new Vector2(200f, 80f);
        Color tint = Tint(trait);
        var diamond = new GameObject("Elmas", typeof(RectTransform)).GetComponent<RectTransform>();
        diamond.SetParent(marker, false);
        diamond.sizeDelta = new Vector2(22f, 22f);
        diamond.anchoredPosition = new Vector2(0f, 18f);
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        diamond.gameObject.AddComponent<Image>().color = tint;
        var label = new GameObject("Ad", typeof(RectTransform)).GetComponent<RectTransform>();
        label.SetParent(marker, false);
        label.sizeDelta = new Vector2(200f, 30f);
        label.anchoredPosition = new Vector2(0f, -10f);
        var text = label.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = RoguelikeLevel.Upper(Name(trait));
        text.fontSize = 22f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = tint;
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(10, 10, 12, 255);
    }

    private void LateUpdate()
    {
        if (marker == null) return;
        Camera view = PlayerMotor.Current != null ? PlayerMotor.Current.ViewCamera : Camera.main;
        if (view != null) marker.rotation = Quaternion.LookRotation(marker.position - view.transform.position, Vector3.up);
    }

    private void Update()
    {
        if (glow == null) return;
        bool dead = brain != null && brain.State == EnemyState.Dead;
        if (dead && marker != null && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        if (dead && trait != Trait.Volatile)
        {
            glow.enabled = false;
            return;
        }
        // Volatile elites pulse fast, faster still once they have died and are about to blow.
        float speed = trait == Trait.Volatile ? (dead ? 22f : 6f) : 2f;
        glow.intensity = 2.5f + Mathf.Sin(Time.time * speed + phase) * (trait == Trait.Volatile ? 1.4f : 0.6f);
    }

    /// <summary>Called by the level director when the elite dies.</summary>
    public void OnDied(SoundCue blastSound)
    {
        if (trait != Trait.Volatile) return;
        StartCoroutine(Blow(blastSound));
    }

    private IEnumerator Blow(SoundCue blastSound)
    {
        yield return new WaitForSeconds(1.1f);
        Vector3 at = transform.position + Vector3.up;
        Damage.Radial(at, 4f, 70f, DamageType.Explosion, gameObject, 10f);
        Vfx.Play(VfxKind.Explosion, at, Vector3.up, 1.2f);
        AudioService.Play(blastSound, at);
        PlayerMotor player = PlayerMotor.Current;
        if (player != null) CameraShake.Add(0.6f * Mathf.Clamp01(1f - Vector3.Distance(player.transform.position, at) / 15f));
        if (glow != null) glow.enabled = false;
    }
}
