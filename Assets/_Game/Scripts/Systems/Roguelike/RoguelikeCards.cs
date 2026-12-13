using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The end-of-level card screen: shows a few upgrade cards (each with its rarity), freezes play, and
/// hands back the one the player clicks (or picks with 1-2-3-4). Built in code so a level needs no UI prefab.
/// </summary>
public sealed class RoguelikeCards : MonoBehaviour
{
    public sealed class Card
    {
        public string title;
        public string description;
        /// <summary>Rarity line above the title (SIRADAN, NADİR...); empty for none.</summary>
        public string rarity = "";
        public Color color = new Color(0.85f, 0.62f, 0.3f);
        public Action apply;
    }

    private static readonly Color Panel = new Color(0.1f, 0.13f, 0.15f, 0.96f);
    private static readonly Color Ink = new Color(0.93f, 0.9f, 0.82f);

    private List<Card> cards;
    private Action<Card> picked;
    private bool done;

    public static RoguelikeCards Show(string heading, List<Card> cards, Action<Card> picked, string footer = "")
    {
        var go = new GameObject("UI_RoguelikeKartlar");
        var screen = go.AddComponent<RoguelikeCards>();
        screen.cards = cards;
        screen.picked = picked;
        screen.Build(heading, footer);
        return screen;
    }

    private void Build(string heading, string footer)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        TMP_FontAsset font = FindFont();
        RectTransform root = (RectTransform)transform;
        UiBuild.Image(UiBuild.Stretch(root, "Karartma"), null, new Color(0.03f, 0.04f, 0.05f, 0.82f), true);
        UiBuild.Text(UiBuild.Rect(root, "Baslik", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -150f), new Vector2(1600f, 90f)), font, heading, 54f, Ink, TextAlignmentOptions.Center);
        // The hint and the picked cards sit right under the cards (a long card list wraps there instead of
        // running into the screen's corners).
        UiBuild.Text(UiBuild.Rect(root, "Ipucu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f),
            new Vector2(0f, -272f), new Vector2(1600f, 40f)), font, "Tıkla ya da " + KeyList() + " tuşuna bas", 26f,
            UiBuild.WithAlpha(Ink, 0.6f), TextAlignmentOptions.Center, false);
        if (!string.IsNullOrEmpty(footer))
            UiBuild.Text(UiBuild.Rect(root, "Kartlarin", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f),
                new Vector2(0f, -322f), new Vector2(1400f, 60f)), font, footer, 22f, UiBuild.WithAlpha(Ink, 0.5f), TextAlignmentOptions.Top, false);

        float width = cards.Count > 3 ? 360f : 400f, height = 480f, gap = cards.Count > 3 ? 36f : 60f;
        float start = -(cards.Count - 1) * (width + gap) * 0.5f;
        for (int i = 0; i < cards.Count; i++)
        {
            Card card = cards[i];
            RectTransform box = UiBuild.Rect(root, "Kart_" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(start + i * (width + gap), -10f), new Vector2(width, height));
            Image back = UiBuild.Image(box, null, Panel, true);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            int index = i;
            button.onClick.AddListener(() => Pick(index));

            UiBuild.Image(UiBuild.Rect(box, "Serit", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 14f)), null, card.color);
            UiBuild.Text(UiBuild.Rect(box, "Tus", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(width, 40f)), font, (i + 1).ToString(), 30f, card.color, TextAlignmentOptions.Center);
            if (!string.IsNullOrEmpty(card.rarity))
                UiBuild.Text(UiBuild.Rect(box, "Nadirlik", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -76f), new Vector2(width, 30f)), font, card.rarity, 20f, card.color, TextAlignmentOptions.Center);
            UiBuild.Text(UiBuild.Rect(box, "Ad", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -112f), new Vector2(width - 40f, 120f)), font, card.title, 40f, Ink, TextAlignmentOptions.Center);
            UiBuild.Text(UiBuild.Rect(box, "Aciklama", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(width - 60f, 180f)), font, card.description, 28f,
                UiBuild.WithAlpha(Ink, 0.8f), TextAlignmentOptions.Top, false);
        }

        GameInput.PushLock(this);
        GameInput.SetCursorLocked(false);
        GameLoop.PauseHandledElsewhere = true;
        GameTime.SetPaused(true);
        HudController.Hidden = true;
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (TextMeshProUGUI text in FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None))
            if (text.font != null) return text.font;
        return TMP_Settings.defaultFontAsset;
    }

    private void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys == null) return;
        if (keys.digit1Key.wasPressedThisFrame) Pick(0);
        else if (keys.digit2Key.wasPressedThisFrame) Pick(1);
        else if (keys.digit3Key.wasPressedThisFrame) Pick(2);
        else if (keys.digit4Key.wasPressedThisFrame) Pick(3);
    }

    private string KeyList()
    {
        var keys = new List<string>();
        for (int i = 1; i <= cards.Count; i++) keys.Add(i.ToString());
        return string.Join(" - ", keys);
    }

    public void Pick(int index)
    {
        if (done || index < 0 || index >= cards.Count) return;
        done = true;
        GameTime.SetPaused(false);
        GameLoop.PauseHandledElsewhere = false;
        GameInput.PopLock(this);
        HudController.Hidden = false;
        picked?.Invoke(cards[index]);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (done) return;
        GameTime.SetPaused(false);
        GameLoop.PauseHandledElsewhere = false;
        GameInput.PopLock(this);
        HudController.Hidden = false;
    }
}
