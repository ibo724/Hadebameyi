using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Shared IMGUI visual helpers, WCAG contrast math, ASCII naming checks, audio preview playback
/// and SceneView placement utilities used across all Jam Studio windows.
/// </summary>
public static class JamStudioStyle
{
    public static readonly Color OkColor = new Color(0.28f, 0.78f, 0.45f, 1f);
    public static readonly Color WarnColor = new Color(0.92f, 0.70f, 0.22f, 1f);
    public static readonly Color ErrorColor = new Color(0.88f, 0.30f, 0.28f, 1f);
    public static readonly Color InfoColor = new Color(0.32f, 0.68f, 0.94f, 1f);
    public static readonly Color MutedBg = new Color(0f, 0f, 0f, 0.16f);

    private static GUIStyle headerStyle;
    private static GUIStyle subHeaderStyle;
    private static GUIStyle wrapStyle;
    private static GUIStyle richWrapStyle;
    private static GUIStyle miniWrapStyle;
    private static GUIStyle badgeStyle;
    private static GUIStyle cardStyle;

    private static MethodInfo playPreview;
    private static MethodInfo stopPreview;

    public static GUIStyle Header => headerStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
    public static GUIStyle SubHeader => subHeaderStyle ??= new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };
    public static GUIStyle Wrap => wrapStyle ??= new GUIStyle(EditorStyles.wordWrappedLabel);
    public static GUIStyle RichWrap => richWrapStyle ??= new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
    public static GUIStyle MiniWrap => miniWrapStyle ??= new GUIStyle(EditorStyles.wordWrappedMiniLabel);

    public static GUIStyle Badge => badgeStyle ??= new GUIStyle(EditorStyles.miniLabel)
    {
        alignment = TextAnchor.MiddleCenter,
        fontStyle = FontStyle.Bold,
        padding = new RectOffset(6, 6, 2, 2),
    };

    public static GUIStyle Card => cardStyle ??= new GUIStyle("helpbox")
    {
        padding = new RectOffset(10, 10, 8, 8),
        margin = new RectOffset(2, 2, 4, 4),
    };

    public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

    public static Color ActiveAccent
    {
        get
        {
            Palette p = Palette.Active;
            return p != null ? p.uiAccent : InfoColor;
        }
    }

    public static void DrawBanner(string title, string subtitle)
    {
        Rect box = EditorGUILayout.BeginVertical(Card);
        EditorGUI.DrawRect(new Rect(box.x, box.y, 4f, box.height), ActiveAccent);
        GUILayout.Space(2f);
        EditorGUILayout.LabelField("  " + title, Header);
        if (!string.IsNullOrEmpty(subtitle))
            EditorGUILayout.LabelField("  " + subtitle, MiniWrap);
        GUILayout.Space(2f);
        EditorGUILayout.EndVertical();
    }

    public static void DrawSection(string title)
    {
        EditorGUILayout.Space(6f);
        Rect r = EditorGUILayout.GetControlRect(false, 20f);
        EditorGUI.DrawRect(new Rect(r.x, r.y + r.height - 1f, r.width, 1f), new Color(1f, 1f, 1f, 0.12f));
        EditorGUI.LabelField(r, title, SubHeader);
    }

    public static void DrawBadge(string text, Color color, float width = 0f)
    {
        GUIStyle style = Badge;
        var content = new GUIContent(text);
        Rect r = width > 0f
            ? GUILayoutUtility.GetRect(width, 18f, GUILayout.Width(width))
            : GUILayoutUtility.GetRect(content, style, GUILayout.Height(18f));
        EditorGUI.DrawRect(r, new Color(color.r, color.g, color.b, 0.22f));
        Color prev = GUI.contentColor;
        GUI.contentColor = color;
        GUI.Label(r, content, style);
        GUI.contentColor = prev;
    }

    public static void DrawProgressBar(string label, float ratio, Color fillColor)
    {
        Rect r = EditorGUILayout.GetControlRect(false, 20f);
        EditorGUI.DrawRect(r, new Color(0f, 0f, 0f, 0.25f));
        float clamped = Mathf.Clamp01(ratio);
        EditorGUI.DrawRect(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * clamped, r.height - 2f),
            new Color(fillColor.r, fillColor.g, fillColor.b, 0.55f));
        var centered = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(r, label, centered);
    }

    /// <summary>Checks whether an asset or file stem uses only ASCII letters, digits, '_' or '-'.</summary>
    public static bool IsValidAsciiName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        foreach (char ch in name)
        {
            bool ok = ch < 128 && (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-');
            if (!ok) return false;
        }
        return true;
    }

    /// <summary>Converts a Turkish/spaced label into an ASCII asset-safe identifier.</summary>
    public static string SanitizeAscii(string text, string fallback = "Yeni")
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        const string from = "çğıöşüÇĞİÖŞÜ";
        const string to = "cgiosuCGIOSU";
        var sb = new System.Text.StringBuilder(text.Length);
        bool prevUnderscore = false;
        foreach (char raw in text.Trim())
        {
            char c = raw;
            int idx = from.IndexOf(c);
            if (idx >= 0) c = to[idx];
            if (c < 128 && (char.IsLetterOrDigit(c) || c == '-'))
            {
                sb.Append(c);
                prevUnderscore = false;
            }
            else if (!prevUnderscore && sb.Length > 0)
            {
                sb.Append('_');
                prevUnderscore = true;
            }
        }
        string result = sb.ToString().Trim('_');
        return string.IsNullOrEmpty(result) ? fallback : result;
    }

    /// <summary>WCAG 2.1 relative luminance for an sRGB colour.</summary>
    public static float RelativeLuminance(Color c)
    {
        float Linear(float channel) => channel <= 0.03928f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * Linear(Mathf.Clamp01(c.r))
            + 0.7152f * Linear(Mathf.Clamp01(c.g))
            + 0.0722f * Linear(Mathf.Clamp01(c.b));
    }

    /// <summary>WCAG 2.1 contrast ratio (1..21). >= 4.5 passes AA normal text; >= 7.0 passes AAA.</summary>
    public static float ContrastRatio(Color foreground, Color background)
    {
        float l1 = RelativeLuminance(foreground);
        float l2 = RelativeLuminance(background);
        float bright = Mathf.Max(l1, l2);
        float dark = Mathf.Min(l1, l2);
        return (bright + 0.05f) / (dark + 0.05f);
    }

    /// <summary>Blends a translucent foreground over an opaque backdrop for realistic contrast measurement.</summary>
    public static Color CompositeOver(Color top, Color bottom)
    {
        float a = Mathf.Clamp01(top.a);
        return new Color(
            top.r * a + bottom.r * (1f - a),
            top.g * a + bottom.g * (1f - a),
            top.b * a + bottom.b * (1f - a),
            1f);
    }

    /// <summary>Plays an AudioClip preview in the Unity Editor without needing Play mode.</summary>
    public static bool PlayClipPreview(AudioClip clip, bool loop = false)
    {
        if (clip == null) return false;
        StopClipPreview();
        if (playPreview == null)
        {
            Type util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            playPreview = util?.GetMethod("PlayPreviewClip", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
        }
        if (playPreview == null) return false;
        playPreview.Invoke(null, new object[] { clip, 0, loop });
        return true;
    }

    public static void StopClipPreview()
    {
        if (stopPreview == null)
        {
            Type util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
            stopPreview = util?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }
        stopPreview?.Invoke(null, null);
    }

    /// <summary>Ground-snapped world position where the active SceneView is looking (falls back to origin).</summary>
    public static Vector3 SceneSpawnPoint(float gridSnap = 0.25f)
    {
        SceneView view = SceneView.lastActiveSceneView;
        Vector3 point = Vector3.zero;
        if (view != null && view.camera != null)
        {
            Transform cam = view.camera.transform;
            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 120f, ~0, QueryTriggerInteraction.Ignore))
                point = hit.point;
            else
                point = view.pivot;
            if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 20f, ~0, QueryTriggerInteraction.Ignore))
                point = ground.point;
        }
        if (gridSnap > 0.001f)
        {
            point.x = Mathf.Round(point.x / gridSnap) * gridSnap;
            point.z = Mathf.Round(point.z / gridSnap) * gridSnap;
        }
        return point;
    }

    public static void FocusScenePosition(Vector3 position, float size = 6f)
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) view = EditorWindow.GetWindow<SceneView>();
        if (view != null) view.LookAt(position, view.rotation, size);
    }

    public static Material PaletteMaterialOrFallback(string role)
    {
        Palette p = Palette.Active;
        if (p != null)
        {
            Material m = PaletteTools.MaterialFor(p, role);
            if (m != null) return m;
            Material fallback = PaletteTools.MaterialFor(p, "Duvar");
            if (fallback != null) return fallback;
        }
        return AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
    }
}
