using System;
using UnityEngine;

/// <summary>
/// The art bible in one asset: style sentence, mood, and the only colours the game uses.
/// Materials, lights, particles and UI read from here; regenerate materials after editing.
/// </summary>
[CreateAssetMenu(fileName = "PAL_Yeni", menuName = "Hadebameyi/Palet")]
public sealed class Palette : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        [Tooltip("Rol adı: Zemin, Duvar, Siper, Vurgu... Malzeme adı M_<Rol> olur.")] public string role;
        public Color color;
        [Tooltip("Gölge rengi. Boş (alfa 0) bırakılırsa ana renkten soğuk bir ton üretilir.")] public Color shade;
    }

    [Header("Sanat kılavuzu")]
    [TextArea, Tooltip("Tek cümle stil: \"Gri beton ve tek turuncu sinyal rengi, sert ışık\".")] public string style;
    [TextArea, Tooltip("Işık hikâyesi: ışık nereden geliyor, gölgeler ne renk?")] public string mood;

    [Header("Renkler")]
    public Entry[] entries = new Entry[0];

    [Header("Gökyüzü ve ortam")]
    public Color skyTop = new Color(0.31f, 0.55f, 0.61f);
    public Color skyHorizon = new Color(0.91f, 0.85f, 0.68f);
    public Color skyBottom = new Color(0.56f, 0.63f, 0.54f);
    public Color fog = new Color(0.87f, 0.86f, 0.76f);

    [Header("Arayüz")]
    public Color uiPanel = new Color(0.1f, 0.14f, 0.16f, 0.85f);
    public Color uiText = new Color(0.95f, 0.92f, 0.86f);
    public Color uiAccent = new Color(0.84f, 0.7f, 0.35f);
    public Color uiDanger = new Color(0.85f, 0.3f, 0.25f);

    /// <summary>Colour of a role, or magenta (an obvious "missing" marker) when the role is absent.</summary>
    public Color Get(string role)
    {
        foreach (Entry e in entries)
            if (string.Equals(e.role, role, StringComparison.OrdinalIgnoreCase)) return e.color;
        return Color.magenta;
    }

    public bool Has(string role)
    {
        foreach (Entry e in entries)
            if (string.Equals(e.role, role, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>Shade colour: the explicit one, or a cooler and darker sibling of the base.</summary>
    public static Color ShadeOf(Entry e)
    {
        if (e.shade.a > 0.01f) return e.shade;
        return new Color(e.color.r * 0.62f, e.color.g * 0.7f, e.color.b * 0.78f, 1f);
    }

    private static Palette active;

    /// <summary>The project's current palette (Resources/JamKitStyle), or null.</summary>
    public static Palette Active
    {
        get
        {
            if (active == null)
            {
                var style = Resources.Load<KitStyle>(KitStyle.ResourcePath);
                if (style != null) active = style.palette;
            }
            return active;
        }
    }

    public static void ClearCache() => active = null;
}
