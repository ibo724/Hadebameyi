using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The in-game HUD: crosshair, health, ammo slot, objective line and marker, interaction prompt
/// with hold progress, toasts, subtitles, damage direction and hit marker. Other systems talk to
/// it through the static methods (they do nothing when the scene has no HUD).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Arayüz/HUD")]
public sealed class HudController : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform crosshair;
    [Tooltip("Silaha özel nişangâh simgesi (ortada).")] public Image crosshairGlyph;
    public GameObject promptRoot;
    public TextMeshProUGUI promptText;
    public Image holdFill;
    public Image healthFill;
    public TextMeshProUGUI healthText;
    [Tooltip("Cepteki ilk yardım çantaları (can panelinin yanında).")] public GameObject medkitRoot;
    public TextMeshProUGUI medkitText;
    [Tooltip("Fener pili göstergesi (fener pil kullanıyorsa görünür).")] public GameObject batteryRoot;
    public Image batteryFill;
    [Tooltip("Refleks (yavaş çekim) göstergesi (oyuncuda refleks varsa görünür).")] public GameObject reflexRoot;
    public Image reflexFill;
    public TextMeshProUGUI reflexLabel;
    public GameObject ammoRoot;
    public TextMeshProUGUI ammoText;
    public GameObject objectiveRoot;
    public TextMeshProUGUI objectiveText;
    public CanvasGroup toastGroup;
    public TextMeshProUGUI toastText;
    public CanvasGroup subtitleGroup;
    public TextMeshProUGUI subtitleText;
    public Image damageArc;
    [Tooltip("Yakında canlı bomba varken nişangâhın çevresinde bombanın yönünü gösterir.")] public CanvasGroup grenadeWarning;
    public Image grenadeIcon;
    [Tooltip("Cephane panelindeki silah ikonu.")] public Image weaponIcon;
    [Tooltip("İsabet işareti sprite'ı ve çeşitleri: normal, kafa, öldürme.")] public Image hitSprite;
    public Sprite hitNormal, hitHead, hitKill;
    [Tooltip("Yaralanınca kızaran ekran kenarı.")] public Image painVignette;
    public CanvasGroup hitMarker;
    [Tooltip("Siperdeyken görünen simge.")] public Image coverIcon;
    [Tooltip("Dürbün görüntüsü (keskin nişancı).")] public CanvasGroup scopeRoot;
    [Tooltip("Taşınan silahlar satırı.")] public TextMeshProUGUI slotsText;
    public RectTransform marker;
    public TextMeshProUGUI markerText;

    [Header("Renkler")]
    public Color textColor = new Color(0.95f, 0.92f, 0.86f);
    public Color accentColor = new Color(0.84f, 0.7f, 0.35f);
    public Color dangerColor = new Color(0.85f, 0.3f, 0.25f);
    public Color mutedColor = new Color(0.6f, 0.6f, 0.6f);

    public static HudController Current { get; private set; }
    /// <summary>Hides the HUD while a full-screen choice is up (e.g. the roguelike's card screen).</summary>
    public static bool Hidden { get; set; }

    private Health health;
    private float objectiveHeight = -1f, toastHeight = -1f;
    private RectTransform[] ticks = new RectTransform[0];
    private Vector2[] tickBase = new Vector2[0];
    private float spreadShown, hitScale = 1f;
    private float healthShown = 1f;
    private readonly Queue<(string text, float seconds)> toasts = new Queue<(string, float)>();
    private float toastUntil, subtitleUntil, damageUntil, hitUntil;
    private float damageAngle, pain, nextHeartbeat;
    private Transform markerTarget;
    private string interactKey = "F", healKey = "5";
    private int medkitsShown = -1, medkitMaxShown = -1;
    private string reflexKey = "X";

    private void OnEnable()
    {
        Current = this;
        GameSettings.Changed += ApplyCrosshairSettings;
    }

    private void OnDisable()
    {
        GameSettings.Changed -= ApplyCrosshairSettings;
        if (Current == this) Current = null;
    }

    private void Start()
    {
        InputAction interact = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
        if (interact != null)
        {
            string display = interact.GetBindingDisplayString();
            if (!string.IsNullOrEmpty(display)) interactKey = display.Split('|')[0].Trim();
        }
        InputAction heal = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Heal") : null;
        if (heal != null)
        {
            string display = heal.GetBindingDisplayString();
            if (!string.IsNullOrEmpty(display)) healKey = display.Split('|')[0].Trim();
        }
        if (medkitRoot != null) medkitRoot.SetActive(PlayerMedkits.Current != null);
        if (reflexRoot != null) reflexRoot.SetActive(false);
        InputAction reflex = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Reflex") : null;
        if (reflex != null)
        {
            string display = reflex.GetBindingDisplayString();
            if (!string.IsNullOrEmpty(display)) reflexKey = display.Split('|')[0].Trim();
        }
        if (reflexLabel != null) reflexLabel.text = $"REFLEKS <size=80%><color=#{ColorUtility.ToHtmlStringRGB(mutedColor)}>[{reflexKey}]</color></size>";
        if (toastGroup != null) toastGroup.alpha = 0f;
        if (subtitleGroup != null) subtitleGroup.alpha = 0f;
        if (damageArc != null) damageArc.color = UiBuild.WithAlpha(dangerColor, 0f);
        if (painVignette != null) painVignette.color = UiBuild.WithAlpha(painVignette.color, 0f);
        if (hitMarker != null) hitMarker.alpha = 0f;
        if (coverIcon != null) coverIcon.color = UiBuild.WithAlpha(coverIcon.color, 0f);
        if (scopeRoot != null) scopeRoot.alpha = 0f;
        if (crosshair != null)
        {
            var list = new System.Collections.Generic.List<RectTransform>();
            foreach (RectTransform r in crosshair.GetComponentsInChildren<RectTransform>(true))
                if (r.name.StartsWith("Cizgi")) list.Add(r);
            ticks = list.ToArray();
            tickBase = new Vector2[ticks.Length];
            for (int i = 0; i < ticks.Length; i++) tickBase[i] = ticks[i].anchoredPosition;
            foreach (Image image in crosshair.GetComponentsInChildren<Image>(true))
                if (image.name == "Nokta" || image.name == "Cizgi") { crosshairDefault = image.color; break; }
            ApplyCrosshairSettings();
        }
        if (ammoRoot != null) ammoRoot.SetActive(false);
        if (objectiveRoot != null) objectiveRoot.SetActive(false);
        if (marker != null) marker.gameObject.SetActive(false);
        // The player's weapons may have started first and filled the ammo panel hidden above.
        if (PlayerWeapons.Current != null) PlayerWeapons.Current.ShowOnHud();
    }

    private void OnDestroy() => Bind(null);

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (group != null)
        {
            bool visible = !Hidden && (GameLoop.Current == null || GameLoop.Current.State == RunState.Running || GameLoop.Current.State == RunState.Paused);
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, dt * 4f);
        }

        PlayerMotor player = PlayerMotor.Current;
        Health h = player != null ? player.GetComponent<Health>() : null;
        if (h != health) Bind(h);
        UpdateHealth(dt);
        UpdateBattery(player);
        UpdateCover(dt);
        UpdatePrompt();
        UpdateToast();
        if (subtitleGroup != null) subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, Time.unscaledTime < subtitleUntil ? 1f : 0f, dt * 5f);
        UpdateDamage(player);
        UpdateGrenadeWarning(player);
        if (hitMarker != null)
        {
            hitMarker.alpha = Mathf.MoveTowards(hitMarker.alpha, Time.unscaledTime < hitUntil ? 1f : 0f, dt * 12f);
            hitScale = Mathf.MoveTowards(hitScale, 1f, dt * 4f);
            hitMarker.transform.localScale = Vector3.one * hitScale;
        }
        UpdateMarker(player);
    }

    private void Bind(Health h)
    {
        if (health != null) health.Damaged -= OnDamaged;
        health = h;
        if (health != null)
        {
            health.Damaged += OnDamaged;
            healthShown = health.Normalized;
        }
    }

    private void UpdateHealth(float dt)
    {
        if (healthFill == null) return;
        float target = health != null ? health.Normalized : 1f;
        healthShown = Mathf.Lerp(healthShown, target, 1f - Mathf.Exp(-10f * dt));
        healthFill.fillAmount = healthShown;
        healthFill.color = target <= 0.35f ? dangerColor : accentColor;
        if (healthText != null) healthText.text = health != null ? Mathf.CeilToInt(health.Current).ToString() : "";
    }

    private void UpdateCover(float dt)
    {
        if (coverIcon == null) return;
        PlayerCover cover = PlayerCover.Current;
        // Bright while hidden, faint while peeking out of cover, gone in the open.
        float target = cover == null || cover.Cover == CoverKind.None ? 0f : cover.Hidden ? 0.85f : 0.3f;
        Color c = coverIcon.color;
        float a = Mathf.MoveTowards(c.a, target, dt * 6f);
        if (!Mathf.Approximately(a, c.a)) coverIcon.color = new Color(c.r, c.g, c.b, a);
    }

    private void UpdateBattery(PlayerMotor player)
    {
        if (batteryRoot == null) return;
        Flashlight torch = player != null ? player.GetComponent<Flashlight>() : null;
        bool show = torch != null && torch.owned && torch.usesBattery;
        if (batteryRoot.activeSelf != show) batteryRoot.SetActive(show);
        if (!show || batteryFill == null) return;
        // Writing the fill every frame would rebuild the HUD canvas every frame while the light drains.
        if (Mathf.Abs(batteryFill.fillAmount - torch.Charge) > 0.004f) batteryFill.fillAmount = torch.Charge;
        bool low = torch.Charge < torch.lowBattery;
        Color tint = low ? dangerColor : torch.On ? accentColor : mutedColor;
        if (batteryFill.color != tint) batteryFill.color = tint;
    }

    private void UpdatePrompt()
    {
        if (promptRoot == null) return;
        Interactor interactor = Interactor.Current;
        bool show = interactor != null && !string.IsNullOrEmpty(interactor.Prompt) && GameInput.GameplayEnabled;
        if (promptRoot.activeSelf != show) promptRoot.SetActive(show);
        if (!show) return;
        promptText.text = interactor.Available ? $"<color=#{ColorUtility.ToHtmlStringRGB(accentColor)}>[{interactKey}]</color>  {interactor.Prompt}" : interactor.Prompt;
        promptText.color = interactor.Available ? textColor : mutedColor;
        if (holdFill != null)
        {
            holdFill.fillAmount = interactor.HoldProgress;
            holdFill.enabled = interactor.HoldProgress > 0f;
        }
    }

    private void UpdateToast()
    {
        if (toastGroup == null) return;
        if (Time.unscaledTime >= toastUntil && toasts.Count > 0)
        {
            (string text, float seconds) next = toasts.Dequeue();
            toastText.text = next.text;
            FitPanelToText(toastText, ref toastHeight, 18f);
            toastUntil = Time.unscaledTime + next.seconds;
        }
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, Time.unscaledTime < toastUntil ? 1f : 0f, Time.unscaledDeltaTime * 4f);
    }

    private void UpdateDamage(PlayerMotor player)
    {
        UpdatePain();
        if (damageArc == null) return;
        float alpha = Mathf.Clamp01((damageUntil - Time.unscaledTime) / 0.6f);
        damageArc.color = UiBuild.WithAlpha(dangerColor, alpha * 0.9f);
        if (alpha > 0f && player != null) damageArc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(damageAngle - player.transform.eulerAngles.y));
    }

    /// <summary>The nearest live grenade within its blast radius (+3 m) of the player: shown around the crosshair, pulsing.</summary>
    private void UpdateGrenadeWarning(PlayerMotor player)
    {
        if (grenadeWarning == null) return;
        Projectile nearest = null;
        float best = float.MaxValue;
        if (player != null)
            foreach (Projectile p in Projectile.Live)
            {
                if (p == null || !p.Explosive || p.fuse <= 0f || p.Owner == player.gameObject) continue;
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < p.explosionRadius + 3f && d < best) { best = d; nearest = p; }
            }
        if (nearest == null)
        {
            grenadeWarning.alpha = Mathf.MoveTowards(grenadeWarning.alpha, 0f, Time.unscaledDeltaTime * 6f);
            return;
        }
        Vector3 to = nearest.transform.position - player.transform.position;
        Vector3 forward = player.ViewCamera != null ? player.ViewCamera.transform.forward : player.transform.forward;
        float angle = Vector3.SignedAngle(new Vector3(forward.x, 0f, forward.z), new Vector3(to.x, 0f, to.z), Vector3.up) * Mathf.Deg2Rad;
        float radius = 150f;
        ((RectTransform)grenadeWarning.transform).anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
        grenadeWarning.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 14f);
    }

    private void UpdateMarker(PlayerMotor player)
    {
        if (marker == null) return;
        Camera cam = player != null ? player.ViewCamera : Camera.main;
        bool show = markerTarget != null && cam != null;
        if (marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
        if (!show) return;
        Vector3 screen = cam.WorldToScreenPoint(markerTarget.position);
        var canvas = (RectTransform)transform;
        Vector2 size = canvas.rect.size;
        Vector2 local = new Vector2(screen.x / Screen.width * size.x, screen.y / Screen.height * size.y) - size * 0.5f;
        if (screen.z < 0f) local = -local;
        Vector2 limit = size * 0.5f - new Vector2(60f, 60f);
        bool off = screen.z < 0f || Mathf.Abs(local.x) > limit.x || Mathf.Abs(local.y) > limit.y;
        if (off)
        {
            float scale = Mathf.Min(limit.x / Mathf.Max(0.001f, Mathf.Abs(local.x)), limit.y / Mathf.Max(0.001f, Mathf.Abs(local.y)));
            local *= scale;
        }
        marker.anchoredPosition = local;
        if (markerText != null)
            markerText.text = $"{Mathf.RoundToInt(Vector3.Distance(cam.transform.position, markerTarget.position))} m";
    }

    /// <summary>Red edges that flare on each hit, and a heartbeat with pulsing edges while health is low.</summary>
    private void UpdatePain()
    {
        HitFeelProfile profile = HitFeelProfile.Active;
        pain = Mathf.MoveTowards(pain, 0f, Time.unscaledDeltaTime * 1.1f);
        float low = 0f;
        if (health != null && health.Alive && profile.lowHealth > 0f && health.Normalized < profile.lowHealth)
        {
            float danger = 1f - health.Normalized / profile.lowHealth;
            float rate = Mathf.Lerp(1.1f, 1.9f, danger); // beats per second
            low = (0.5f + 0.3f * Mathf.Sin(Time.unscaledTime * rate * Mathf.PI * 2f)) * (0.6f + danger * 0.4f);
            if (Time.unscaledTime >= nextHeartbeat)
            {
                AudioService.Play2D(profile.heartbeat);
                nextHeartbeat = Time.unscaledTime + 1f / rate;
            }
        }
        if (painVignette == null) return;
        float alpha = Mathf.Clamp01(Mathf.Max(pain, low)) * profile.damageVignette;
        painVignette.color = UiBuild.WithAlpha(Color.Lerp(profile.bloodColor, dangerColor, 0.25f), alpha);
    }

    private void OnDamaged(DamageInfo info)
    {
        pain = Mathf.Min(1f, pain + 0.35f + info.Amount / Mathf.Max(1f, health.maximum) * 2.5f);
        if (info.Type == DamageType.Fall) return;
        Vector3 from = info.Source != null ? info.Source.transform.position - health.transform.position : -info.Direction;
        if (from.sqrMagnitude < 0.01f) return;
        damageAngle = Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg;
        damageUntil = Time.unscaledTime + 0.6f;
    }

    // ---- Static API (safe to call with no HUD in the scene) ----

    public static void Toast(string text, float seconds = 2.5f)
    {
        if (Current != null && !string.IsNullOrEmpty(text)) Current.toasts.Enqueue((text, seconds));
    }

    public static void SetObjective(string text)
    {
        if (Current == null || Current.objectiveRoot == null) return;
        Current.objectiveRoot.SetActive(!string.IsNullOrEmpty(text));
        if (Current.objectiveText.text == text) return;
        Current.objectiveText.text = text;
        FitPanelToText(Current.objectiveText, ref Current.objectiveHeight, 8f);
    }

    /// <summary>
    /// Grows a text's backing panel (pivot at its top) so the wrapped text stays inside it, never below the
    /// height it was built with: a long objective keeps clear of its HEDEF label, a several-line toast of the sky.
    /// </summary>
    private static void FitPanelToText(TextMeshProUGUI label, ref float builtHeight, float padding)
    {
        if (label == null || !(label.transform.parent is RectTransform panel)) return;
        if (builtHeight < 0f) builtHeight = panel.rect.height;
        float chrome = panel.rect.height - label.rectTransform.rect.height;   // room the panel keeps around the text
        float needed = label.GetPreferredValues(label.text, label.rectTransform.rect.width, 0f).y + chrome + padding;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(builtHeight, needed));
    }

    public static void SetObjectiveMarker(Transform target) { if (Current != null) Current.markerTarget = target; }

    public static void ShowSubtitle(string speaker, string text, float seconds)
    {
        if (Current == null || Current.subtitleText == null) return;
        Current.subtitleText.text = string.IsNullOrEmpty(speaker) ? text
            : $"<color=#{ColorUtility.ToHtmlStringRGB(Current.accentColor)}>{speaker}:</color> {text}";
        Current.subtitleUntil = Time.unscaledTime + seconds;
    }

    public static void ShowHitMarker(bool weakPoint) => ShowHitMarker(weakPoint, false);

    /// <summary>Hit marker: plain, headshot (accent) or kill (danger colour, larger, longer).</summary>
    public static void ShowHitMarker(bool weakPoint, bool kill)
    {
        if (Current == null || Current.hitMarker == null) return;
        Current.hitUntil = Time.unscaledTime + (kill ? 0.32f : weakPoint ? 0.18f : 0.1f);
        Current.hitScale = kill ? 1.7f : weakPoint ? 1.3f : 1.1f;
        Color c = kill ? Current.dangerColor : weakPoint ? Current.accentColor : Current.textColor;
        if (Current.hitSprite != null)
        {
            Sprite s = kill ? Current.hitKill : weakPoint ? Current.hitHead : Current.hitNormal;
            if (s != null) Current.hitSprite.sprite = s;
        }
        foreach (Image i in Current.hitMarker.GetComponentsInChildren<Image>()) i.color = c;
    }

    private Color crosshairDefault = Color.white;

    /// <summary>The player's crosshair options (Settings): style, colour and size.</summary>
    private void ApplyCrosshairSettings()
    {
        if (crosshair == null) return;
        int style = GameSettings.CrosshairStyle;
        bool showTicks = style == GameSettings.StyleDynamic || style == GameSettings.StyleStatic;
        foreach (RectTransform r in crosshair.GetComponentsInChildren<RectTransform>(true))
        {
            if (r == crosshair) continue;   // the weapon glyph (Simge) shows or hides itself through its Image
            bool tick = r.name.StartsWith("Cizgi");
            r.gameObject.SetActive(style != GameSettings.StyleOff && (!tick || showTicks));
        }
        if (style == GameSettings.StyleStatic && ticks != null)
            for (int i = 0; i < ticks.Length; i++) ticks[i].anchoredPosition = tickBase[i];
        Color color = GameSettings.CrosshairColor == 0 ? crosshairDefault : GameSettings.CrosshairColors[GameSettings.CrosshairColor];
        foreach (Image image in crosshair.GetComponentsInChildren<Image>(true))
            if (image.name == "Nokta" || image.name == "Cizgi") image.color = UiBuild.WithAlpha(color, crosshairDefault.a);
        crosshair.localScale = Vector3.one * GameSettings.CrosshairSize;
    }

    /// <summary>Opens the crosshair ticks to show the current spread (degrees) at the camera's vertical FOV.</summary>
    public static void SetSpread(float degrees, float verticalFov)
    {
        HudController h = Current;
        if (h == null || h.ticks.Length == 0) return;
        if (GameSettings.CrosshairStyle == GameSettings.StyleStatic) return;
        float px = Mathf.Tan(degrees * Mathf.Deg2Rad) / Mathf.Tan(Mathf.Max(1f, verticalFov) * 0.5f * Mathf.Deg2Rad) * 540f;
        h.spreadShown = Mathf.Lerp(h.spreadShown, px, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
        if (h.crosshairGlyph != null && h.glyphFollowsSpread)
        {
            float size = Mathf.Max(26f, h.spreadShown * 2f + 14f);
            h.crosshairGlyph.rectTransform.sizeDelta = new Vector2(size, size);
        }
        for (int i = 0; i < h.ticks.Length; i++)
        {
            Vector2 b = h.tickBase[i];
            h.ticks[i].anchoredPosition = b + b.normalized * h.spreadShown;
        }
    }

    private bool glyphFollowsSpread;
    private Sprite defaultWeaponIcon;

    /// <summary>The equipped weapon's icon on the ammo panel (null: the generic ammo icon).</summary>
    public static void SetWeaponIcon(Sprite icon)
    {
        HudController h = Current;
        if (h == null || h.weaponIcon == null) return;
        if (h.defaultWeaponIcon == null) h.defaultWeaponIcon = h.weaponIcon.sprite;
        h.weaponIcon.sprite = icon != null ? icon : h.defaultWeaponIcon;
    }

    /// <summary>The weapon's crosshair glyph in the middle (null hides it); a spread glyph grows with the spread.</summary>
    public static void SetCrosshairGlyph(Sprite sprite, bool followsSpread)
    {
        HudController h = Current;
        if (h == null || h.crosshairGlyph == null) return;
        h.crosshairGlyph.sprite = sprite;
        h.crosshairGlyph.enabled = sprite != null;
        h.glyphFollowsSpread = followsSpread;
        if (!followsSpread) h.crosshairGlyph.rectTransform.sizeDelta = new Vector2(30f, 30f);
    }

    /// <summary>Shows the scope overlay and hides the crosshair (sniper).</summary>
    public static void SetScope(bool on)
    {
        HudController h = Current;
        if (h == null) return;
        if (h.scopeRoot != null) h.scopeRoot.alpha = on ? 1f : 0f;
        if (h.crosshair != null) h.crosshair.gameObject.SetActive(!on && GameSettings.CrosshairStyle != GameSettings.StyleOff);
    }

    /// <summary>Carried medkits next to the health bar, with the key that uses one.</summary>
    public static void SetMedkits(int count, int max)
    {
        HudController h = Current;
        if (h == null || h.medkitText == null || (count == h.medkitsShown && max == h.medkitMaxShown)) return;
        h.medkitsShown = count;
        h.medkitMaxShown = max;
        if (h.medkitRoot != null) h.medkitRoot.SetActive(true);
        string key = $"<size=60%><color=#{ColorUtility.ToHtmlStringRGB(h.mutedColor)}>[{h.healKey}]</color></size>";
        string number = count > 0 ? count.ToString() : $"<color=#{ColorUtility.ToHtmlStringRGB(h.mutedColor)}>0</color>";
        h.medkitText.text = $"{key} {number}<size=60%>/{max}</size>";
    }

    /// <summary>The reflex meter (0..1) above the health bar; bright while reflex time runs.</summary>
    public static void SetReflex(float charge, bool active)
    {
        HudController h = Current;
        if (h == null || h.reflexFill == null) return;
        if (h.reflexRoot != null && !h.reflexRoot.activeSelf) h.reflexRoot.SetActive(true);
        if (Mathf.Abs(h.reflexFill.fillAmount - charge) > 0.004f) h.reflexFill.fillAmount = charge;
        Color tint = active ? Color.Lerp(h.accentColor, Color.white, 0.35f) : charge >= 0.999f ? h.accentColor : UiBuild.Darken(h.accentColor, 0.6f);
        if (h.reflexFill.color != tint) h.reflexFill.color = tint;
    }

    public static void SetSlots(string text)
    {
        if (Current != null && Current.slotsText != null && Current.slotsText.text != text) Current.slotsText.text = text;
    }

    public static void SetAmmo(int magazine, int reserve, string label = "")
    {
        if (Current == null || Current.ammoRoot == null) return;
        Current.ammoRoot.SetActive(true);
        Current.ammoText.text = string.IsNullOrEmpty(label) ? $"{magazine}<size=60%> / {reserve}</size>" : $"<size=55%>{label}</size>\n{magazine}<size=60%> / {reserve}</size>";
    }

    public static void HideAmmo()
    {
        if (Current != null && Current.ammoRoot != null) Current.ammoRoot.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        Hidden = false;
    }
}
