using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Game Feel ("Juice"), VFX, Decal & Easing Curve Studio (Studio 10):
/// - Tab 1: Scene Feedback inspector, live Play-mode trigger, 6 curated juice presets
/// - Tab 2: JamKitVfxConfig health & rebuild, AmbientMotes spawner, live Play-mode VFX/Decal tester
/// - Tab 3: Live animated IMGUI visual gallery of JamKit's Ease curves
/// </summary>
public sealed class JamFeelVfxStudioWindow : EditorWindow
{
    private enum Tab { GeriBildirim, VfxDecal, Egriler }
    private static readonly string[] TabNames = { "Geri Bildirim (Feedback)", "VFX, Decal & Toz (A12)", "Hareket Eğrileri (Ease)" };

    private Tab tab;
    private Vector2 scroll;
    private double lastTick;
    private float curvePhase;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Oyun Hissi ve Efekt Stüdyosu", priority = 20)]
    [MenuItem("Tools/Hadebameyi/Görünüm/Oyun Hissi ve Efekt Stüdyosu", priority = 22)]
    public static void Open()
    {
        var win = GetWindow<JamFeelVfxStudioWindow>("His & VFX Stüdyosu");
        win.minSize = new Vector2(620f, 540f);
    }

    private void OnEnable()
    {
        lastTick = EditorApplication.timeSinceStartup;
    }

    private void OnInspectorUpdate()
    {
        if (tab == Tab.Egriler)
        {
            double now = EditorApplication.timeSinceStartup;
            curvePhase = (curvePhase + (float)(now - lastTick) * 0.55f) % 1.35f;
            lastTick = now;
            Repaint();
        }
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Oyun Hissi, Kamera ve Efekt Stüdyosu",
            "Feedback bileşenine tek tıkla oyun hissi tarifleri, VFX/Decal/Ortam Tozu (A12) ve canlı Ease eğri galerisi.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            lastTick = EditorApplication.timeSinceStartup;
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.GeriBildirim: DrawFeedbackTab(); break;
            case Tab.VfxDecal: DrawVfxDecalTab(); break;
            case Tab.Egriler: DrawEaseGalleryTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ TAB 1: FEEDBACK
    private void DrawFeedbackTab()
    {
        GameObject selected = Selection.activeGameObject;
        bool hasSceneSelection = selected != null && selected.scene.IsValid();

        JamStudioStyle.DrawSection("Tek Tıkla Oyun Hissi Tarifleri (Juice Presets)");
        EditorGUILayout.HelpBox(
            hasSceneSelection
                ? $"Hedef nesne: '{selected.name}'. Bir tarife tıklayınca Feedback bileşeni eklenir/güncellenir; herhangi bir UnityEvent'ten Feedback.Play() çağırabilirsin."
                : "Sahnede bir nesne seçili değil. Bir tarife tıklayınca Scene görünümünün baktığı yerde yeni bir Feedback nesnesi oluşturulur.",
            MessageType.Info);

        var allPresets = (JamFeelRecipes.PresetKind[])Enum.GetValues(typeof(JamFeelRecipes.PresetKind));
        for (int i = 0; i < allPresets.Length; i += 2)
        {
            EditorGUILayout.BeginHorizontal();
            DrawPresetCard(allPresets[i], selected, hasSceneSelection);
            if (i + 1 < allPresets.Length) DrawPresetCard(allPresets[i + 1], selected, hasSceneSelection);
            else GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        // Scene Feedback inventory
        Feedback[] all = FindObjectsByType<Feedback>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        JamStudioStyle.DrawSection($"Aktif Sahnedeki Geri Bildirim Bileşenleri ({all.Length})");
        if (all.Length == 0)
        {
            EditorGUILayout.HelpBox("Sahnede henüz Feedback bileşeni yok. Yukarıdan bir tarif seçerek hemen ekleyebilirsin.", MessageType.None);
            return;
        }

        foreach (Feedback fb in all)
        {
            if (fb == null) continue;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(fb.name, EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (fb.shake > 0f) JamStudioStyle.DrawBadge($"Sarsıntı {fb.shake:0.0}", JamStudioStyle.WarnColor);
            if (fb.hitStop > 0f) JamStudioStyle.DrawBadge($"HitStop {fb.hitStop * 1000f:0}ms", JamStudioStyle.ErrorColor);
            if (fb.flashColor.a > 0f) JamStudioStyle.DrawBadge("Flaş", JamStudioStyle.InfoColor);
            if (fb.punchScale > 0f) JamStudioStyle.DrawBadge($"Ölçek +{fb.punchScale * 100f:0}%", JamStudioStyle.OkColor);
            if (!Mathf.Approximately(fb.fovKick, 0f)) JamStudioStyle.DrawBadge($"FOV {fb.fovKick:+0;-0}°", JamStudioStyle.InfoColor);
            if (fb.vfx != VfxKind.None) JamStudioStyle.DrawBadge("VFX: " + fb.vfx, JamStudioStyle.OkColor);
            if (fb.sound != null) JamStudioStyle.DrawBadge("Ses: " + fb.sound.name, JamStudioStyle.OkColor);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("▶ Dene", GUILayout.Width(64f), GUILayout.Height(24f)))
                    fb.Play();
            }
            if (GUILayout.Button("Seç", GUILayout.Width(44f), GUILayout.Height(24f)))
                Selection.activeGameObject = fb.gameObject;
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawPresetCard(JamFeelRecipes.PresetKind kind, GameObject selected, bool hasSceneSelection)
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(kind.ToString()), EditorStyles.boldLabel);
        EditorGUILayout.LabelField(JamFeelRecipes.DescriptionOf(kind), JamStudioStyle.MiniWrap, GUILayout.MinHeight(28f));
        string btn = hasSceneSelection ? $"Seçiliye Uygula ({selected.name})" : "Yeni Nesne Oluştur";
        if (GUILayout.Button(btn, GUILayout.Height(22f)))
        {
            Feedback fb;
            if (hasSceneSelection)
            {
                fb = selected.GetComponent<Feedback>() ?? Undo.AddComponent<Feedback>(selected);
            }
            else
            {
                var go = new GameObject("His_" + kind);
                go.transform.position = JamStudioStyle.SceneSpawnPoint();
                Undo.RegisterCreatedObjectUndo(go, "Feedback oluştur");
                fb = go.AddComponent<Feedback>();
                Selection.activeGameObject = go;
            }
            JamFeelRecipes.ApplyPreset(fb, kind);
        }
        EditorGUILayout.EndVertical();
    }

    // ------------------------------------------------------------------ TAB 2: VFX & DECAL (A12)
    private void DrawVfxDecalTab()
    {
        VfxConfig cfg = VfxConfig.Instance;
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("VfxConfig (Resources/JamKitVfx)", JamStudioStyle.SubHeader);
        if (GUILayout.Button("Efekt & Decal Varlıklarını Yeniden Kur", GUILayout.Width(240f)))
        {
            JamKitVfxAssets.Build();
            Debug.Log("His & VFX Stüdyosu: Efekt ve decal varlıkları etkin paletle yeniden kuruldu.");
        }
        EditorGUILayout.EndHorizontal();

        if (cfg == null)
        {
            EditorGUILayout.HelpBox("Resources/JamKitVfx bulunamadı! Yukarıdaki düğmeyle hemen kurabilirsin.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.BeginHorizontal();
            DrawConfigStatus("Mermi İzi", cfg.bulletHole != null);
            DrawConfigStatus("Yanık", cfg.scorch != null);
            DrawConfigStatus("Leke", cfg.splat != null);
            DrawConfigStatus("Shader'lar", cfg.unlit != null && cfg.particlesUnlit != null && cfg.matte != null && cfg.worldText != null);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndVertical();

        // Ambient Motes spawner
        JamStudioStyle.DrawSection("Tek Tıkla Ortam Tozu / Zerre Kutusu (AmbientMotes)");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("İç Mekân Tozu (10×3×10m)", GUILayout.Height(26f)))
            SpawnMotes("OrtamTozu_IcMekan", new Vector3(10f, 3f, 10f), 25, new Color(1f, 1f, 1f, 0f));
        if (GUILayout.Button("Yangın / Sıcak Kıvılcım (12×4×12m)", GUILayout.Height(26f)))
            SpawnMotes("OrtamTozu_Kivilcim", new Vector3(12f, 4f, 12f), 45, new Color(1f, 0.55f, 0.2f, 0.55f));
        if (GUILayout.Button("Korku Sis Zerreleri (14×3,5×14m)", GUILayout.Height(26f)))
            SpawnMotes("OrtamTozu_Korku", new Vector3(14f, 3.5f, 14f), 35, new Color(0.7f, 0.78f, 0.9f, 0.28f));
        EditorGUILayout.EndHorizontal();

        // Live Play Mode VFX & Decal tester
        JamStudioStyle.DrawSection("Canlı VFX & Decal Testi (Play Modunda Oyuncunun Önünde Çıkar)");
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("VFX ve Decal önizlemesi için Play'e bas; burada tıkladığın her efekt oyuncu kamerasının 4 m önünde tetiklenir.", MessageType.Info);
        }
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();
            foreach (VfxKind kind in new[] { VfxKind.Explosion, VfxKind.Sparks, VfxKind.Splash, VfxKind.PickupBurst, VfxKind.Dust, VfxKind.Confetti })
            {
                if (GUILayout.Button(kind.ToString(), GUILayout.Height(26f)))
                    TriggerLiveVfx(kind);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            foreach (DecalKind dk in new[] { DecalKind.BulletHole, DecalKind.Scorch, DecalKind.Splat })
            {
                if (GUILayout.Button("Decal: " + dk, GUILayout.Height(24f)))
                    TriggerLiveDecal(dk);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawConfigStatus(string label, bool ok) =>
        JamStudioStyle.DrawBadge((ok ? "✓ " : "✗ ") + label, ok ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);

    private static void SpawnMotes(string name, Vector3 size, int count, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = JamStudioStyle.SceneSpawnPoint() + Vector3.up * (size.y * 0.5f);
        var m = go.AddComponent<AmbientMotes>();
        m.size = size;
        m.count = count;
        m.color = color;
        Undo.RegisterCreatedObjectUndo(go, "Ortam tozu ekle");
        Selection.activeGameObject = go;
    }

    private static void TriggerLiveVfx(VfxKind kind)
    {
        Camera cam = PlayerMotor.Current != null && PlayerMotor.Current.ViewCamera != null ? PlayerMotor.Current.ViewCamera : Camera.main;
        Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 4f : Vector3.zero;
        Vfx.Play(kind, pos, Vector3.up);
    }

    private static void TriggerLiveDecal(DecalKind kind)
    {
        Camera cam = PlayerMotor.Current != null && PlayerMotor.Current.ViewCamera != null ? PlayerMotor.Current.ViewCamera : Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            Decals.Spawn(kind, hit.point, hit.normal, kind == DecalKind.Scorch ? 1.2f : 0.35f, 15f);
    }

    // ------------------------------------------------------------------ TAB 3: EASE GALLERY
    private void DrawEaseGalleryTab()
    {
        EditorGUILayout.HelpBox("Kitin Ease sınıfındaki tüm hareket eğrileri. Mavi nokta 0 → 1 zamanında canlı hareketi gösterir.", MessageType.Info);
        float tNorm = Mathf.Clamp01(curvePhase);

        foreach (JamFeelRecipes.EaseCurveInfo info in JamFeelRecipes.Curves)
        {
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(info.Name, JamStudioStyle.SubHeader, GUILayout.Width(135f));
            EditorGUILayout.LabelField(info.BestFor, JamStudioStyle.MiniWrap);
            if (GUILayout.Button("Kodu Kopyala", GUILayout.Width(96f)))
                EditorGUIUtility.systemCopyBuffer = info.CodeSnippet;
            EditorGUILayout.EndHorizontal();

            Rect plot = GUILayoutUtility.GetRect(240f, 72f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(plot, new Color(0.11f, 0.12f, 0.15f, 1f));

            // Baseline 0 and 1 guides (with overshoot headroom for OutBack/OutElastic)
            float MapY(float val) => Mathf.Lerp(plot.yMax - 12f, plot.yMin + 14f, val);
            EditorGUI.DrawRect(new Rect(plot.x, MapY(0f), plot.width, 1f), new Color(1f, 1f, 1f, 0.12f));
            EditorGUI.DrawRect(new Rect(plot.x, MapY(1f), plot.width, 1f), new Color(1f, 1f, 1f, 0.18f));

            float[] samples = JamFeelRecipes.SampleCurve(info.Evaluate, 48);
            Handles.BeginGUI();
            Handles.color = JamStudioStyle.ActiveAccent;
            var pts = new Vector3[samples.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                float x = Mathf.Lerp(plot.x + 8f, plot.xMax - 8f, (float)i / (samples.Length - 1));
                pts[i] = new Vector3(x, MapY(samples[i]), 0f);
            }
            Handles.DrawAAPolyLine(2.2f, pts);
            Handles.EndGUI();

            // Animated dot
            float dotX = Mathf.Lerp(plot.x + 8f, plot.xMax - 8f, tNorm);
            float dotY = MapY(info.Evaluate(tNorm));
            EditorGUI.DrawRect(new Rect(dotX - 4f, dotY - 4f, 8f, 8f), JamStudioStyle.InfoColor);
            EditorGUILayout.EndVertical();
        }
    }
}
