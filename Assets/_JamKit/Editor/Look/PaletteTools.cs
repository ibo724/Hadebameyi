using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turns a Palette into Jam/Matte materials (M_&lt;Role&gt;) plus a sky material, and keeps them in
/// sync: run again after editing the palette and every material updates in place.
/// </summary>
[CustomEditor(typeof(Palette))]
public sealed class PaletteTools : Editor
{
    public const string MaterialRoot = "Assets/_JamKit/Art/Materials";
    public const string PaletteFolder = "Assets/_JamKit/Art/Palettes";
    public const string StylePath = "Assets/_JamKit/Resources/JamKitStyle.asset";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var palette = (Palette)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Renkleri değiştirdikten sonra malzemeleri yeniden üret. Malzemeler aynı dosyada güncellenir; sahnedeki bağlantılar kopmaz.", MessageType.Info);
        if (GUILayout.Button("Paletten malzeme üret / güncelle")) Generate(palette);
        if (GUILayout.Button("Bu paleti projenin etkin paleti yap")) SetActive(palette);
        DrawSwatches(palette);
    }

    private static void DrawSwatches(Palette palette)
    {
        EditorGUILayout.Space();
        foreach (Palette.Entry e in palette.entries)
        {
            Rect r = EditorGUILayout.GetControlRect(false, 18f);
            EditorGUI.DrawRect(new Rect(r.x, r.y, 40f, r.height), e.color);
            EditorGUI.DrawRect(new Rect(r.x + 42f, r.y, 20f, r.height), Palette.ShadeOf(e));
            EditorGUI.LabelField(new Rect(r.x + 68f, r.y, r.width - 68f, r.height), e.role);
        }
    }

    public static string FolderFor(Palette palette) => $"{MaterialRoot}/{palette.name}";

    public static void Generate(Palette palette)
    {
        string folder = FolderFor(palette);
        JamKitEditorUtil.EnsureFolder(folder);
        Shader matte = Shader.Find("Jam/Matte");
        foreach (Palette.Entry e in palette.entries)
        {
            if (string.IsNullOrWhiteSpace(e.role)) continue;
            Material m = GetOrCreate($"{folder}/M_{Safe(e.role)}.mat", matte);
            m.SetColor("_BaseColor", e.color);
            m.SetColor("_ShadeColor", Palette.ShadeOf(e));
            m.SetFloat("_AccentStrength", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }
        Material sky = GetOrCreate($"{folder}/M_Gokyuzu.mat", Shader.Find("Jam/Sky"));
        sky.SetColor("_TopColor", palette.skyTop);
        sky.SetColor("_HorizonColor", palette.skyHorizon);
        sky.SetColor("_BottomColor", palette.skyBottom);
        EditorUtility.SetDirty(sky);
        AssetDatabase.SaveAssets();
    }

    public static Material MaterialFor(Palette palette, string role) =>
        AssetDatabase.LoadAssetAtPath<Material>($"{FolderFor(palette)}/M_{Safe(role)}.mat");

    public static Material SkyFor(Palette palette) =>
        AssetDatabase.LoadAssetAtPath<Material>($"{FolderFor(palette)}/M_Gokyuzu.mat");

    public static void SetActive(Palette palette)
    {
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Resources");
        var style = AssetDatabase.LoadAssetAtPath<KitStyle>(StylePath);
        if (style == null)
        {
            style = CreateInstance<KitStyle>();
            AssetDatabase.CreateAsset(style, StylePath);
        }
        style.palette = palette;
        EditorUtility.SetDirty(style);
        Palette.ClearCache();
        AssetDatabase.SaveAssets();
    }

    private static Material GetOrCreate(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader)
        {
            m.shader = shader;
        }
        return m;
    }

    /// <summary>ASCII file-name version of a role (no Turkish letters or spaces).</summary>
    public static string Safe(string role)
    {
        string s = role.Trim().Replace(' ', '_');
        const string from = "çğıöşüÇĞİÖŞÜ";
        const string to = "cgiosuCGIOSU";
        var chars = s.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            int k = from.IndexOf(chars[i]);
            if (k >= 0) chars[i] = to[k];
        }
        return new string(chars);
    }

    [MenuItem("Tools/Hadebameyi/Görünüm/Başlangıç paletlerini kur")]
    public static void CreateStarterPalettes()
    {
        JamKitEditorUtil.EnsureFolder(PaletteFolder);
        Palette villa = Starter("PAL_Villa_Gunduz",
            "Akdeniz villası maketi: büyük sıva yüzeyler, yumuşak iki tonlu gölge, az ve kontrollü vurgu.",
            "Öğleden sonra güneşi; gölgeler soğuk petrol mavisine kayar.",
            new[] { ("Zemin", "BDBBA5"), ("Duvar", "E8DFC9"), ("Ikincil_Duvar", "F3EBDD"), ("Siper", "BC6952"),
                ("Metal", "B9784B"), ("Esya", "819361"), ("Karakter", "294E58"), ("Karakter_Ikincil", "BC6952"),
                ("Koyu", "263B42"), ("Vurgu", "D7B35A"), ("Tehlike", "C0503C") },
            "508D9C", "E8D9AE", "8FA189", "DDDCC1");
        Starter("PAL_Endustriyel_Karanlik",
            "Gri beton ve çelik, tek bir turuncu sinyal rengi; F.E.A.R. tarzı karanlık endüstriyel iç mekân.",
            "Tavan ızgaralarından sert, soğuk ışık; acil durum turuncusu tek vurgu. Gölgeler derin ama siyah değil, mavi.",
            new[] { ("Zemin", "3A3F46"), ("Duvar", "4A4F57"), ("Ikincil_Duvar", "2A2E35"), ("Siper", "5A6472"),
                ("Metal", "6E7680"), ("Esya", "4E5A50"), ("Karakter", "C8CCD4"), ("Karakter_Ikincil", "5A6472"),
                ("Koyu", "1C2026"), ("Vurgu", "FF6A2B"), ("Tehlike", "D93A2B") },
            "1C2026", "3A4250", "121418", "2A2F38");
        Starter("PAL_Gece_Gerilim",
            "Soluk mor-gri gece, sıcak ten rengi ve kan kırmızısı; az ışık, uzun gölgeler.",
            "Ay ışığı soğuk ve zayıf; pratik lambalar sıcak sarı. Karanlık bölgeler mor-gri.",
            new[] { ("Zemin", "2B2A33"), ("Duvar", "3B3947"), ("Ikincil_Duvar", "51475C"), ("Siper", "6B5E62"),
                ("Metal", "7C8691"), ("Esya", "5C4B3E"), ("Karakter", "D9CBB8"), ("Karakter_Ikincil", "8C3B3B"),
                ("Koyu", "16151C"), ("Vurgu", "E8C36A"), ("Tehlike", "B3262D") },
            "0E0D16", "2E2A40", "0A0A0F", "1E1C28");
        foreach (string guid in AssetDatabase.FindAssets("t:Palette", new[] { PaletteFolder }))
            Generate(AssetDatabase.LoadAssetAtPath<Palette>(AssetDatabase.GUIDToAssetPath(guid)));
        if (AssetDatabase.LoadAssetAtPath<KitStyle>(StylePath) == null) SetActive(villa);
        AssetDatabase.SaveAssets();
    }

    private static Palette Starter(string name, string style, string mood, (string role, string hex)[] colors,
        string top, string horizon, string bottom, string fog)
    {
        string path = $"{PaletteFolder}/{name}.asset";
        var palette = AssetDatabase.LoadAssetAtPath<Palette>(path);
        if (palette != null) return palette;
        palette = CreateInstance<Palette>();
        palette.style = style;
        palette.mood = mood;
        palette.entries = new Palette.Entry[colors.Length];
        for (int i = 0; i < colors.Length; i++)
            palette.entries[i] = new Palette.Entry { role = colors[i].role, color = Hex(colors[i].hex) };
        palette.skyTop = Hex(top);
        palette.skyHorizon = Hex(horizon);
        palette.skyBottom = Hex(bottom);
        palette.fog = Hex(fog);
        palette.uiAccent = palette.Get("Vurgu");
        palette.uiDanger = palette.Get("Tehlike");
        AssetDatabase.CreateAsset(palette, path);
        return palette;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        return c;
    }

    [MenuItem("Tools/Hadebameyi/Görünüm/Etkin paleti seç")]
    private static void SelectActive()
    {
        var style = AssetDatabase.LoadAssetAtPath<KitStyle>(StylePath);
        if (style != null && style.palette != null) Selection.activeObject = style.palette;
    }

    public static bool StarterExists => File.Exists($"{PaletteFolder}/PAL_Villa_Gunduz.asset");
}
