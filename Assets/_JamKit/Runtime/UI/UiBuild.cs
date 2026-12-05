using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Small helpers to build uGUI hierarchies in code (HUD and menus are baked into prefabs from these).</summary>
public static class UiBuild
{
    public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        RectTransform rect = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        return rect;
    }

    public static Image Image(RectTransform rect, Sprite sprite, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static Image Filled(RectTransform rect, Sprite sprite, Color color, Image.FillMethod method, int origin = 0)
    {
        Image image = Image(rect, sprite, color);
        image.type = UnityEngine.UI.Image.Type.Filled;
        image.fillMethod = method;
        image.fillOrigin = origin;
        image.fillAmount = 1f;
        return image;
    }

    public static TextMeshProUGUI Text(RectTransform rect, TMP_FontAsset font, string text, float size, Color color,
        TextAlignmentOptions alignment, bool bold = true)
    {
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.characterSpacing = 3f;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    /// <summary>Darker sibling of a colour for outlines and shadows (never pure black).</summary>
    public static Color Darken(Color c, float k = 0.35f) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
