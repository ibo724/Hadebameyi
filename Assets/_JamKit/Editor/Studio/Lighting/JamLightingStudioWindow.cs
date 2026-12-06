using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Lighting & Atmosphere Director workbench built cleanly on top of the G1 Light Kit
/// (LightFlicker, AlarmLight, LightGroup, LightingZone) and AtmospherePreset:
/// - Tab 1: Active scene light mixer, realtime shadow budget meter & inline tuning
/// - Tab 2: 1-click practical lighting rig spawners (Faulty lamp, Alarm beacon, Warm sconce, Dark zone)
/// - Tab 3: Live AtmospherePreset tuner with instant Scene View apply
/// </summary>
public sealed class JamLightingStudioWindow : EditorWindow
{
    private enum Tab { Mikser, Kurulumlar, Atmosfer }
    private static readonly string[] TabNames = { "Sahne Işık Mikseri", "Hızlı Işık Kurulumları (G1)", "Canlı Atmosfer Ayarı" };

    private Tab tab;
    private Vector2 scroll;
    private AtmospherePreset editingAtmosphere;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Işık ve Atmosfer Stüdyosu (G1)", priority = 19)]
    [MenuItem("Tools/Hadebameyi/Görünüm/Işık ve Atmosfer Stüdyosu", priority = 21)]
    public static void Open()
    {
        var win = GetWindow<JamLightingStudioWindow>("Işık & Atmosfer");
        win.minSize = new Vector2(620f, 540f);
    }

    private void OnEnable()
    {
        if (editingAtmosphere == null)
        {
            string[] guids = AssetDatabase.FindAssets("t:AtmospherePreset");
            if (guids.Length > 0)
                editingAtmosphere = AssetDatabase.LoadAssetAtPath<AtmospherePreset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Işık ve Atmosfer Stüdyosu (G1)",
            "Sahnedeki tüm ışıkları tek yerden dengele, gölge bütçesini takip et, G1 ışık mekaniklerini tek tıkla yerleştir.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.Mikser: DrawLightMixerTab(); break;
            case Tab.Kurulumlar: DrawQuickRigsTab(); break;
            case Tab.Atmosfer: DrawAtmosphereTunerTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: LIGHT MIXER
    private void DrawLightMixerTab()
    {
        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        LightGroup[] groups = FindObjectsByType<LightGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        LightingZone[] zones = FindObjectsByType<LightingZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        AlarmLight[] alarms = FindObjectsByType<AlarmLight>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        int shadowLights = lights.Count(l => l.enabled && l.gameObject.activeInHierarchy && l.shadows != LightShadows.None);
        const int RecommendedMaxShadowLights = 4;

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Performans ve Gölge Bütçesi (URP / WebGL)", EditorStyles.boldLabel);
        JamStudioStyle.DrawProgressBar(
            $"Gerçek zamanlı gölgeli ışık: {shadowLights} / {RecommendedMaxShadowLights} önerilen üst sınır   (Toplam ışık: {lights.Length})",
            Mathf.Clamp01((float)shadowLights / RecommendedMaxShadowLights),
            shadowLights <= RecommendedMaxShadowLights ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);
        if (shadowLights > RecommendedMaxShadowLights)
            EditorGUILayout.HelpBox("WebGL ve düşük GPU'larda 4'ten fazla gerçek zamanlı gölgeli ışık kare hızını düşürür. Süs lambalarında gölgeyi 'None' yap.", MessageType.Warning);

        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge($"Işık Grubu: {groups.Length}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Karanlık Bölge: {zones.Length}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Alarm Çakarı: {alarms.Length}", JamStudioStyle.WarnColor);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Nokta Işıkların Gölgelerini Kapat", GUILayout.Width(210f)))
            DisablePointLightShadows(lights);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        JamStudioStyle.DrawSection($"Sahnedeki Işıklar ({lights.Length})");
        foreach (Light l in lights)
        {
            if (l == null) continue;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            bool en = EditorGUILayout.Toggle(l.enabled, GUILayout.Width(18f));
            if (en != l.enabled)
            {
                Undo.RecordObject(l, "Işık aç/kapa");
                l.enabled = en;
            }
            EditorGUILayout.LabelField($"{l.name} ({l.type})", EditorStyles.boldLabel, GUILayout.Width(190f));
            if (l.GetComponent<LightFlicker>() != null) JamStudioStyle.DrawBadge("TİTREME", JamStudioStyle.WarnColor, 68f);
            if (l.shadows != LightShadows.None) JamStudioStyle.DrawBadge("GÖLGE", JamStudioStyle.InfoColor, 58f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Odaklan", GUILayout.Width(64f)))
            {
                Selection.activeGameObject = l.gameObject;
                JamStudioStyle.FocusScenePosition(l.transform.position, 6f);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            Color col = EditorGUILayout.ColorField(GUIContent.none, l.color, true, false, false, GUILayout.Width(48f));
            float intensity = EditorGUILayout.Slider("Parlaklık", l.intensity, 0f, 15f);
            float range = l.type == LightType.Directional ? l.range : EditorGUILayout.FloatField("Menzil", l.range, GUILayout.Width(110f));
            LightShadows sh = (LightShadows)EditorGUILayout.EnumPopup(l.shadows, GUILayout.Width(62f));
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(l, "Işık ayarla");
                l.color = col;
                l.intensity = intensity;
                l.range = Mathf.Max(0.5f, range);
                l.shadows = sh;
                EditorUtility.SetDirty(l);
            }
            EditorGUILayout.EndVertical();
        }
    }

    private static void DisablePointLightShadows(Light[] lights)
    {
        int count = 0;
        foreach (Light l in lights)
        {
            if (l != null && l.type == LightType.Point && l.shadows != LightShadows.None)
            {
                Undo.RecordObject(l, "Nokta ışık gölgesi kapat");
                l.shadows = LightShadows.None;
                count++;
            }
        }
        Debug.Log($"Işık Stüdyosu: {count} nokta ışığın gerçek zamanlı gölgesi performans için kapatıldı.");
    }

    // ------------------------------------------------------------------ TAB 2: QUICK RIGS
    private void DrawQuickRigsTab()
    {
        EditorGUILayout.HelpBox("Her kurulum Scene görünümünün baktığı noktaya palet uyumlu ve G1 bileşenleriyle hazır gelir.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        DrawRigCard("Arızalı Floresan Lamba", "Tavan kasası + parlayan tüp + LightFlicker(Faulty) + elektrik cızırtısı", () =>
        {
            GameObject go = JamPropRecipes.Build(JamPropRecipes.Spec.DefaultFor(JamPropRecipes.Kind.CeilingLamp));
            go.transform.position = JamStudioStyle.SceneSpawnPoint() + Vector3.up * 3.2f;
            Undo.RegisterCreatedObjectUndo(go, "Arızalı floresan ekle");
            Selection.activeGameObject = go;
        });
        DrawRigCard("Dönen Alarm Çakarı", "Duvar alarmı + AlarmLight(Rotate) + siren sesi (tehlike rengi)", () =>
        {
            GameObject go = JamPropRecipes.Build(JamPropRecipes.Spec.DefaultFor(JamPropRecipes.Kind.WallAlarm));
            go.transform.position = JamStudioStyle.SceneSpawnPoint() + Vector3.up * 2.4f;
            Undo.RegisterCreatedObjectUndo(go, "Alarm çakarı ekle");
            Selection.activeGameObject = go;
        });
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        DrawRigCard("Karanlık Oda Bölgesi (LightingZone)", "Gündüz dışarıdan karanlık iç mekâna geçiş (feneri anlamlı kılar)", () =>
        {
            var go = new GameObject("IsikBolgesi_KaranlikOda");
            go.transform.position = JamStudioStyle.SceneSpawnPoint() + Vector3.up * 2f;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(10f, 4f, 10f);
            var z = go.AddComponent<LightingZone>();
            z.ambient = 0.08f;
            z.sun = 0f;
            Undo.RegisterCreatedObjectUndo(go, "Işık bölgesi ekle");
            Selection.activeGameObject = go;
        });
        DrawRigCard("Sıcak Pratik Aplik Işığı", "Gölgesiz sıcak nokta ışık + hafif alev/lamba titremesi", () =>
        {
            var go = new GameObject("Isik_SicakAplik");
            go.transform.position = JamStudioStyle.SceneSpawnPoint() + Vector3.up * 2.1f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.82f, 0.56f);
            l.intensity = 3.2f;
            l.range = 8f;
            l.shadows = LightShadows.None;
            var f = go.AddComponent<LightFlicker>();
            f.style = FlickerStyle.Flicker;
            f.minimum = 0.82f;
            Undo.RegisterCreatedObjectUndo(go, "Sıcak aplik ekle");
            Selection.activeGameObject = go;
        });
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("+ Sırayla Sönen Koridor Karartma Düzeni Kur (LightGroup + Tetik)", GUILayout.Height(28f)))
            JamSnippetSpawner.SpawnCorridorBlackout();
    }

    private static void DrawRigCard(string title, string desc, Action spawn)
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        EditorGUILayout.LabelField(desc, JamStudioStyle.MiniWrap, GUILayout.MinHeight(28f));
        if (GUILayout.Button("Sahneye Yerleştir", GUILayout.Height(24f))) spawn();
        EditorGUILayout.EndVertical();
    }

    // ------------------------------------------------------------------ TAB 3: LIVE ATMOSPHERE
    private void DrawAtmosphereTunerTab()
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        editingAtmosphere = (AtmospherePreset)EditorGUILayout.ObjectField("Atmosfer Ön Ayarı", editingAtmosphere, typeof(AtmospherePreset), false);
        if (editingAtmosphere == null)
        {
            EditorGUILayout.HelpBox("Düzenlemek için bir AtmospherePreset seç.", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUI.BeginChangeCheck();
        float elev = EditorGUILayout.Slider("Güneş Yüksekliği (°)", editingAtmosphere.sunElevation, -10f, 90f);
        float azim = EditorGUILayout.Slider("Güneş Yönü (°)", editingAtmosphere.sunAzimuth, -180f, 180f);
        float sunInt = EditorGUILayout.Slider("Güneş Parlaklığı", editingAtmosphere.sunIntensity, 0f, 3f);
        FogStyle fog = (FogStyle)EditorGUILayout.EnumPopup("Sis Türü", editingAtmosphere.fog);
        float fogStart = editingAtmosphere.fogStart;
        float fogEnd = editingAtmosphere.fogEnd;
        float fogDens = editingAtmosphere.fogDensity;
        if (fog == FogStyle.Linear)
        {
            fogStart = EditorGUILayout.FloatField("  Sis Başlangıç (m)", fogStart);
            fogEnd = EditorGUILayout.FloatField("  Sis Bitiş (m)", fogEnd);
        }
        else if (fog == FogStyle.Exponential)
        {
            fogDens = EditorGUILayout.Slider("  Sis Yoğunluğu", fogDens, 0f, 0.12f);
        }
        float bloom = EditorGUILayout.Slider("Bloom Parlaması", editingAtmosphere.bloomIntensity, 0f, 1.5f);
        float vig = EditorGUILayout.Slider("Vinyet (Kenar Karartma)", editingAtmosphere.vignette, 0f, 0.6f);
        float sat = EditorGUILayout.Slider("Doygunluk", editingAtmosphere.saturation, -50f, 50f);
        float con = EditorGUILayout.Slider("Kontrast", editingAtmosphere.contrast, -50f, 50f);
        float wb = EditorGUILayout.Slider("Renk Sıcaklığı (-Mavi / +Sarı)", editingAtmosphere.whiteBalance, -50f, 50f);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(editingAtmosphere, "Atmosfer canlı ayar");
            editingAtmosphere.sunElevation = elev;
            editingAtmosphere.sunAzimuth = azim;
            editingAtmosphere.sunIntensity = sunInt;
            editingAtmosphere.fog = fog;
            editingAtmosphere.fogStart = Mathf.Max(0f, fogStart);
            editingAtmosphere.fogEnd = Mathf.Max(1f, fogEnd);
            editingAtmosphere.fogDensity = fogDens;
            editingAtmosphere.bloomIntensity = bloom;
            editingAtmosphere.vignette = vig;
            editingAtmosphere.saturation = sat;
            editingAtmosphere.contrast = con;
            editingAtmosphere.whiteBalance = wb;
            EditorUtility.SetDirty(editingAtmosphere);
        }

        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Uygula (Önizle)", GUILayout.Height(28f)))
            AtmosphereTools.Apply(editingAtmosphere);
        if (GUILayout.Button("Dosyayı Inspector'da Aç", GUILayout.Height(28f), GUILayout.Width(175f)))
            Selection.activeObject = editingAtmosphere;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }
}
