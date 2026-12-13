using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bakes the UI_HUD prefab from code using the active palette. Rebuild after a palette change.</summary>
public static class JamKitHudBuilder
{
    public const string PrefabPath = "Assets/_JamKit/Prefabs/UI/UI_HUD.prefab";

    [MenuItem("Tools/Hadebameyi/Arayüz/HUD prefab'ını yeniden kur")]
    public static void Build()
    {
        JamKitUiSprites.Generate();
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Prefabs/UI");
        GameObject root = Create();
        try
        {
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static GameObject Prefab => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

    private static GameObject Create()
    {
        Palette palette = Palette.Active;
        Color text = palette != null ? palette.uiText : new Color(0.95f, 0.92f, 0.86f);
        Color panel = palette != null ? palette.uiPanel : new Color(0.1f, 0.14f, 0.16f, 0.85f);
        Color accent = palette != null ? palette.uiAccent : new Color(0.84f, 0.7f, 0.35f);
        Color danger = palette != null ? palette.uiDanger : new Color(0.85f, 0.3f, 0.25f);
        Sprite white = JamKitUiSprites.White, disc = JamKitUiSprites.Disc, ring = JamKitUiSprites.Ring, arc = JamKitUiSprites.Arc;
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        var root = new GameObject("UI_HUD", typeof(RectTransform));
        root.layer = 5;
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = root.AddComponent<HudController>();
        hud.group = root.AddComponent<CanvasGroup>();
        hud.group.interactable = false;
        hud.group.blocksRaycasts = false;
        hud.textColor = text;
        hud.accentColor = accent;
        hud.dangerColor = danger;
        hud.mutedColor = UiBuild.WithAlpha(text, 0.55f);
        Transform t = root.transform;
        Vector2 c = new Vector2(0.5f, 0.5f);

        // Crosshair: a small disc and four short ticks.
        // Each crosshair part sits on a darker, slightly larger copy so it reads on light and dark walls.
        hud.crosshair = UiBuild.Rect(t, "Nisangah", c, c, c, Vector2.zero, new Vector2(40f, 40f));
        Color outline = UiBuild.WithAlpha(UiBuild.Darken(panel, 0.6f), 0.75f);
        UiBuild.Image(UiBuild.Rect(hud.crosshair, "NoktaArka", c, c, c, Vector2.zero, new Vector2(9f, 9f)), disc, outline);
        UiBuild.Image(UiBuild.Rect(hud.crosshair, "Nokta", c, c, c, Vector2.zero, new Vector2(5f, 5f)), disc, text);
        foreach (Vector2 d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            Vector2 size = d.x != 0 ? new Vector2(10f, 3f) : new Vector2(3f, 10f);
            UiBuild.Image(UiBuild.Rect(hud.crosshair, "CizgiArka", c, c, c, d * 13f, size + new Vector2(2f, 2f)), white, outline);
            UiBuild.Image(UiBuild.Rect(hud.crosshair, "Cizgi", c, c, c, d * 13f, size), white, text);
        }

        // The weapon's own glyph in the middle (set per weapon; hidden until one is equipped).
        hud.crosshairGlyph = UiBuild.Image(UiBuild.Rect(hud.crosshair, "Simge", c, c, c, Vector2.zero, new Vector2(30f, 30f)), null, UiBuild.WithAlpha(text, 0.85f));
        hud.crosshairGlyph.raycastTarget = false;
        hud.crosshairGlyph.preserveAspect = true;
        hud.crosshairGlyph.enabled = false;

        // Scope overlay: the lens sprite in the middle and black bars to the screen edges.
        RectTransform scope = UiBuild.Stretch(t, "Durbun");
        hud.scopeRoot = scope.gameObject.AddComponent<CanvasGroup>();
        hud.scopeRoot.blocksRaycasts = false;
        RectTransform lens = UiBuild.Rect(scope, "Mercek", c, c, c, Vector2.zero, new Vector2(1080f, 1080f));
        UiBuild.Image(lens, JamKitUiSprites.Scope != null ? JamKitUiSprites.Scope : white, Color.black);
        // Bars from each screen edge to the lens, whatever the aspect ratio.
        RectTransform left = UiBuild.Stretch(scope, "Sol");
        left.anchorMax = new Vector2(0.5f, 1f);
        left.offsetMax = new Vector2(-539f, 0f);
        UiBuild.Image(left, white, Color.black);
        RectTransform right = UiBuild.Stretch(scope, "Sag");
        right.anchorMin = new Vector2(0.5f, 0f);
        right.offsetMin = new Vector2(539f, 0f);
        UiBuild.Image(right, white, Color.black);

        // Cover icon under the crosshair (AssetPack shield), shown while behind cover.
        Sprite shield = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_JamKit/AssetPack/UI/UI_Ikon_Kalkan.png");
        RectTransform cover = UiBuild.Rect(t, "Siper", c, c, c, new Vector2(0f, -64f), new Vector2(30f, 30f));
        hud.coverIcon = UiBuild.Image(cover, shield != null ? shield : white, text);

        // Hit marker: the AssetPack marks (hit, headshot, kill), else four diagonal strokes.
        RectTransform hit = UiBuild.Rect(t, "IsabetIsareti", c, c, c, Vector2.zero, new Vector2(48f, 48f));
        hud.hitMarker = hit.gameObject.AddComponent<CanvasGroup>();
        hud.hitNormal = PackSprite("UI_Nisangah_Isabet");
        hud.hitHead = PackSprite("UI_Nisangah_KafaIsabet");
        hud.hitKill = PackSprite("UI_Nisangah_Oldurme");
        if (hud.hitNormal != null)
        {
            hud.hitSprite = UiBuild.Image(UiBuild.Rect(hit, "Isaret", c, c, c, Vector2.zero, new Vector2(56f, 56f)), hud.hitNormal, text);
            hud.hitSprite.preserveAspect = true;
            hud.hitSprite.raycastTarget = false;
        }
        else foreach (float a in new[] { 45f, 135f, 225f, 315f })
        {
            RectTransform s = UiBuild.Rect(hit, "Vurus", c, c, c, Quaternion.Euler(0, 0, a) * Vector2.up * 16f, new Vector2(3f, 12f));
            s.localRotation = Quaternion.Euler(0f, 0f, a);
            UiBuild.Image(s, white, text);
        }

        // Pain: bloody screen edges when hurt, pulsing with the heartbeat when low.
        RectTransform pain = UiBuild.Stretch(t, "AciKenari");
        hud.painVignette = UiBuild.Image(pain, JamKitUiSprites.Vignette != null ? JamKitUiSprites.Vignette : white, UiBuild.WithAlpha(danger, 0f));
        hud.painVignette.raycastTarget = false;
        pain.SetAsFirstSibling();

        // Damage direction arc around the crosshair.
        RectTransform arcRect = UiBuild.Rect(t, "HasarYonu", c, c, c, Vector2.zero, new Vector2(360f, 360f));
        hud.damageArc = UiBuild.Image(arcRect, arc, UiBuild.WithAlpha(danger, 0f));

        // Grenade warning: a pulsing "!" around the crosshair, pointing at a live grenade nearby.
        RectTransform grenade = UiBuild.Rect(t, "BombaUyarisi", c, c, c, Vector2.zero, new Vector2(46f, 46f));
        Sprite grenadeSprite = PackSprite("UI_Ikon_BombaUyari");
        hud.grenadeIcon = UiBuild.Image(grenade, grenadeSprite != null ? grenadeSprite : disc, danger);
        hud.grenadeIcon.preserveAspect = true;
        if (grenadeSprite == null) UiBuild.Text(UiBuild.Stretch(grenade, "Yazi"), font, "!", 34f, text, TextAlignmentOptions.Center);
        hud.grenadeWarning = grenade.gameObject.AddComponent<CanvasGroup>();
        hud.grenadeWarning.alpha = 0f;

        // Interaction prompt with hold ring.
        RectTransform prompt = UiBuild.Rect(t, "Istem", c, c, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(620f, 52f));
        hud.promptRoot = prompt.gameObject;
        UiBuild.Image(prompt, white, panel);
        hud.promptText = UiBuild.Text(UiBuild.Rect(prompt, "Yazi", Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-24f, 0f)), font, "[F]  Kullan", 26f, text, TextAlignmentOptions.Center);
        RectTransform holdRect = UiBuild.Rect(t, "BasiliTut", c, c, c, Vector2.zero, new Vector2(64f, 64f));
        hud.holdFill = UiBuild.Filled(holdRect, ring, accent, Image.FillMethod.Radial360, 2);
        hud.holdFill.transform.SetParent(prompt, true);
        holdRect.anchoredPosition = new Vector2(0f, 120f);

        // Health (bottom left).
        RectTransform healthRoot = UiBuild.Rect(t, "Can", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(48f, 44f), new Vector2(380f, 64f));
        UiBuild.Image(healthRoot, white, panel);
        Icon(healthRoot, "UI_Ikon_Can", text);
        UiBuild.Text(UiBuild.Rect(healthRoot, "Etiket", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, 40f)), font, "CAN", 22f, UiBuild.WithAlpha(text, 0.7f), TextAlignmentOptions.Left);
        RectTransform barBack = UiBuild.Rect(healthRoot, "CubukArka", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(200f, 16f));
        UiBuild.Image(barBack, white, UiBuild.Darken(text, 0.25f));
        hud.healthFill = UiBuild.Filled(UiBuild.Stretch(barBack, "Cubuk"), white, accent, Image.FillMethod.Horizontal);
        hud.healthText = UiBuild.Text(UiBuild.Rect(healthRoot, "Sayi", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(64f, 40f)), font, "100", 28f, text, TextAlignmentOptions.Right);

        // Carried medkits (right of health, its icon in the gap between): "[5] 2/3".
        RectTransform medkitRoot = UiBuild.Rect(t, "IlkYardim", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(480f, 44f), new Vector2(140f, 64f));
        hud.medkitRoot = medkitRoot.gameObject;
        UiBuild.Image(medkitRoot, white, panel);
        Icon(medkitRoot, "UI_Ikon_Can", accent);
        hud.medkitText = UiBuild.Text(UiBuild.Rect(medkitRoot, "Sayi", Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-24f, 0f)), font, "[5] 0/3", 30f, text, TextAlignmentOptions.Center);

        // Reflex meter (above health, only when the player has reflex time).
        RectTransform reflexRoot = UiBuild.Rect(t, "Refleks", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(48f, 116f), new Vector2(380f, 36f));
        hud.reflexRoot = reflexRoot.gameObject;
        UiBuild.Image(reflexRoot, white, panel);
        hud.reflexLabel = UiBuild.Text(UiBuild.Rect(reflexRoot, "Etiket", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(140f, 30f)), font, "REFLEKS [X]", 18f, UiBuild.WithAlpha(text, 0.8f), TextAlignmentOptions.Left);
        RectTransform reflexBack = UiBuild.Rect(reflexRoot, "CubukArka", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(156f, 0f), new Vector2(208f, 8f));
        UiBuild.Image(reflexBack, white, UiBuild.Darken(text, 0.25f));
        hud.reflexFill = UiBuild.Filled(UiBuild.Stretch(reflexBack, "Cubuk"), white, accent, Image.FillMethod.Horizontal);

        // Flashlight battery (above the reflex meter, only while the player has a battery flashlight).
        RectTransform batteryRoot = UiBuild.Rect(t, "Fener", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(48f, 158f), new Vector2(380f, 36f));
        hud.batteryRoot = batteryRoot.gameObject;
        UiBuild.Image(batteryRoot, white, panel);
        Icon(batteryRoot, "UI_Ikon_Fener", text);
        UiBuild.Text(UiBuild.Rect(batteryRoot, "Etiket", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, 30f)), font, "FENER", 18f, UiBuild.WithAlpha(text, 0.7f), TextAlignmentOptions.Left);
        RectTransform batteryBack = UiBuild.Rect(batteryRoot, "CubukArka", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(200f, 8f));
        UiBuild.Image(batteryBack, white, UiBuild.Darken(text, 0.25f));
        hud.batteryFill = UiBuild.Filled(UiBuild.Stretch(batteryBack, "Cubuk"), white, accent, Image.FillMethod.Horizontal);

        // Ammo slot (bottom right).
        RectTransform ammo = UiBuild.Rect(t, "Cephane", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 44f), new Vector2(260f, 84f));
        hud.ammoRoot = ammo.gameObject;
        UiBuild.Image(ammo, white, panel);
        hud.weaponIcon = Icon(ammo, "UI_Ikon_Cephane", text); // the held weapon's icon in Play (WeaponData.hudIcon)
        hud.ammoText = UiBuild.Text(UiBuild.Rect(ammo, "Yazi", Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-28f, -8f)), font, "30 / 90", 40f, text, TextAlignmentOptions.Right);
        hud.slotsText = UiBuild.Text(UiBuild.Rect(t, "Yuvalar", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-52f, 132f), new Vector2(620f, 30f)),
            font, "", 18f, UiBuild.WithAlpha(text, 0.8f), TextAlignmentOptions.Right);

        // Objective line (top left) and toast (top centre, below the objective so a narrow screen keeps them
        // apart). Both panels grow downward with their text (HudController).
        RectTransform objective = UiBuild.Rect(t, "Hedef", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(620f, 74f));
        hud.objectiveRoot = objective.gameObject;
        UiBuild.Image(objective, white, panel);
        UiBuild.Image(UiBuild.Rect(objective, "Serit", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f)), white, accent);
        UiBuild.Text(UiBuild.Rect(objective, "Baslik", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -8f), new Vector2(-30f, 22f)), font, "HEDEF", 18f, accent, TextAlignmentOptions.Left);
        hud.objectiveText = UiBuild.Text(UiBuild.Rect(objective, "Yazi", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(22f, 6f), new Vector2(-30f, -32f)), font, "", 26f, text, TextAlignmentOptions.Left);

        RectTransform toast = UiBuild.Rect(t, "Bildirim", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(760f, 56f));
        hud.toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        UiBuild.Image(toast, white, panel);
        hud.toastText = UiBuild.Text(UiBuild.Rect(toast, "Yazi", Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-24f, 0f)), font, "", 26f, text, TextAlignmentOptions.Center);

        // Subtitles (bottom centre).
        RectTransform subtitle = UiBuild.Rect(t, "Altyazi", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1100f, 90f));
        hud.subtitleGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
        UiBuild.Image(subtitle, white, UiBuild.WithAlpha(panel, panel.a * 0.8f));
        hud.subtitleText = UiBuild.Text(UiBuild.Rect(subtitle, "Yazi", Vector2.zero, Vector2.one, c, Vector2.zero, new Vector2(-40f, -16f)), font, "", 28f, text, TextAlignmentOptions.Center, false);

        // Objective marker (screen-space, clamped to edges).
        hud.marker = UiBuild.Rect(t, "HedefIsareti", c, c, c, Vector2.zero, new Vector2(28f, 28f));
        UiBuild.Image(hud.marker, disc, accent);
        hud.markerText = UiBuild.Text(UiBuild.Rect(hud.marker, "Mesafe", c, c, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(120f, 30f)), font, "", 20f, text, TextAlignmentOptions.Center);
        return root;
    }

    private static Sprite PackSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_JamKit/AssetPack/UI/{name}.png");

    /// <summary>An AssetPack UI icon (UI_Ikon_*) just left of a HUD panel; nothing when the pack lacks it.</summary>
    private static Image Icon(RectTransform panel, string sprite, Color color)
    {
        Sprite icon = PackSprite(sprite);
        if (icon == null) return null;
        RectTransform r = UiBuild.Rect(panel, "Ikon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(34f, 34f));
        Image image = UiBuild.Image(r, icon, UiBuild.WithAlpha(color, 0.9f));
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
