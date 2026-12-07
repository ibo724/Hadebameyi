using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Performance & WebGL Build Budget Doctor window (Studio 11):
/// - Tab 1: Active scene triangle/light/collider x-ray, Top 15 heavy meshes, 1-click Static Batching
/// - Tab 2: Disk size budget breakdown for Assets/_Game (and optionally _JamKit) + Top 15 largest files
/// - Tab 3: WebGL & itch.io release readiness checklist + 1-click Windows/WebGL builds
/// </summary>
public sealed class JamPerformanceDoctorWindow : EditorWindow
{
    private enum Tab { SahneRontgeni, BoyutButcesi, WebGlHazirlik }
    private static readonly string[] TabNames = { "Sahne Performansı", "Boyut Bütçesi", "WebGL & Yayın Kontrolü" };

    private Tab tab;
    private Vector2 scroll;
    private JamPerformanceAnalyzer.SceneStats sceneStats;
    private JamPerformanceAnalyzer.BudgetReport budgetReport;
    private bool includeJamKitInBudget = true;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Performans ve Build Doktoru", priority = 21)]
    [MenuItem("Tools/Hadebameyi/Build/Performans ve Build Doktoru", priority = 40)]
    public static void Open()
    {
        var win = GetWindow<JamPerformanceDoctorWindow>("Performans Doktoru");
        win.minSize = new Vector2(640f, 540f);
    }

    private void OnEnable()
    {
        RefreshSceneStats();
        RefreshBudget();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Performans ve Build Bütçe Doktoru",
            "WebGL ve Windows yayınından önce üçgen/gölge bütçesini, ağır modelleri, statik batching ve dosya boyutlarını denetle.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.SahneRontgeni) RefreshSceneStats();
            else if (tab == Tab.BoyutButcesi) RefreshBudget();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.SahneRontgeni: DrawSceneStatsTab(); break;
            case Tab.BoyutButcesi: DrawBudgetTab(); break;
            case Tab.WebGlHazirlik: DrawWebGlReadinessTab(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    private void RefreshSceneStats() => sceneStats = JamPerformanceAnalyzer.AnalyzeActiveScene();

    private void RefreshBudget()
    {
        budgetReport = includeJamKitInBudget
            ? JamPerformanceAnalyzer.AnalyzeDiskBudget("Assets/_Game", "Assets/_JamKit")
            : JamPerformanceAnalyzer.AnalyzeDiskBudget("Assets/_Game");
    }

    // ------------------------------------------------------------------ TAB 1: SCENE X-RAY
    private void DrawSceneStatsTab()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Aktif Sahne Performans Özeti", JamStudioStyle.SubHeader);
        if (GUILayout.Button("Yeniden Ölç", GUILayout.Width(100f))) RefreshSceneStats();
        EditorGUILayout.EndHorizontal();

        if (sceneStats == null) return;

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        float triRatio = (float)sceneStats.TotalTriangles / JamPerformanceAnalyzer.RecommendedWebGlMaxTriangles;
        JamStudioStyle.DrawProgressBar(
            $"Üçgen (Triangles): {sceneStats.TotalTriangles:N0} / {JamPerformanceAnalyzer.RecommendedWebGlMaxTriangles:N0} önerilen WebGL bütçesi",
            triRatio,
            triRatio <= 0.8f ? JamStudioStyle.OkColor : triRatio <= 1f ? JamStudioStyle.WarnColor : JamStudioStyle.ErrorColor);

        float shRatio = (float)sceneStats.ShadowLightCount / JamPerformanceAnalyzer.RecommendedMaxShadowLights;
        JamStudioStyle.DrawProgressBar(
            $"Gölgeli Işık: {sceneStats.ShadowLightCount} / {JamPerformanceAnalyzer.RecommendedMaxShadowLights}  (Toplam etkin ışık: {sceneStats.ActiveLightCount})",
            shRatio,
            sceneStats.ShadowLightCount <= JamPerformanceAnalyzer.RecommendedMaxShadowLights ? JamStudioStyle.OkColor : JamStudioStyle.ErrorColor);

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge($"MeshRenderer: {sceneStats.MeshRendererCount}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Skinned: {sceneStats.SkinnedRendererCount}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Rigidbody: {sceneStats.RigidbodyCount}", JamStudioStyle.InfoColor);
        JamStudioStyle.DrawBadge($"Parçacık: {sceneStats.ParticleSystemCount}", JamStudioStyle.InfoColor);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Physics hazard: Non-convex MeshCollider on dynamic Rigidbody
        if (sceneStats.NonConvexDynamicColliders.Count > 0)
        {
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.HelpBox($"UYARI: {sceneStats.NonConvexDynamicColliders.Count} dinamik Rigidbody üzerinde Convex olmayan MeshCollider var! Unity fizik motoru hata verir.", MessageType.Error);
            foreach (GameObject go in sceneStats.NonConvexDynamicColliders)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(go.name);
                if (GUILayout.Button("Seç", GUILayout.Width(50f))) Selection.activeGameObject = go;
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
        }

        // Static Batching quick fix
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"Statik Batching Adayları: {sceneStats.StaticBatchCandidates.Count} hareket etmeyen nesne", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(sceneStats.StaticBatchCandidates.Count == 0))
        {
            if (GUILayout.Button("Güvenli Olanları BatchingStatic İşaretle", GUILayout.Width(250f)))
            {
                int marked = JamPerformanceAnalyzer.MarkStaticBatching(sceneStats.StaticBatchCandidates);
                RefreshSceneStats();
                Debug.Log($"Performans Doktoru: {marked} çevre nesnesi BatchingStatic olarak işaretlendi (kapı/düşman/taşınabilir hariç tutuldu).");
            }
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField("Kapı, şalter, taşınabilir, düşman, oyuncu ve titreyen ışıklar otomatik olarak dışarıda bırakılır.", JamStudioStyle.MiniWrap);
        EditorGUILayout.EndVertical();

        // Top 15 heavy meshes
        JamStudioStyle.DrawSection("En Ağır 15 Mesh (Üçgen Sıralaması)");
        if (sceneStats.TopHeavyObjects.Count == 0)
        {
            EditorGUILayout.HelpBox("Sahnede etkin MeshRenderer bulunmadı.", MessageType.Info);
            return;
        }
        foreach (JamPerformanceAnalyzer.HeavyObject h in sceneStats.TopHeavyObjects)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            Color col = h.Triangles > 15000 ? JamStudioStyle.ErrorColor : h.Triangles > 5000 ? JamStudioStyle.WarnColor : JamStudioStyle.OkColor;
            JamStudioStyle.DrawBadge($"{h.Triangles:N0} tri", col, 86f);
            EditorGUILayout.LabelField(h.Name, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{h.MaterialCount} mat · {(h.IsStatic ? "Statik" : "Dinamik")}", EditorStyles.miniLabel, GUILayout.Width(110f));
            if (h.Target != null && GUILayout.Button("Seç", GUILayout.Width(44f)))
            {
                Selection.activeGameObject = h.Target;
                JamStudioStyle.FocusScenePosition(h.Target.transform.position, 6f);
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    // ------------------------------------------------------------------ TAB 2: DISK BUDGET
    private void DrawBudgetTab()
    {
        EditorGUILayout.BeginHorizontal();
        bool nextInc = EditorGUILayout.ToggleLeft("_JamKit klasörünü de bütçeye dahil et", includeJamKitInBudget, GUILayout.Width(240f));
        if (nextInc != includeJamKitInBudget)
        {
            includeJamKitInBudget = nextInc;
            RefreshBudget();
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(100f))) RefreshBudget();
        EditorGUILayout.EndHorizontal();

        if (budgetReport == null) return;

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        float ratio = (float)budgetReport.TotalBytes / JamPerformanceAnalyzer.RecommendedMaxGameBytes;
        JamStudioStyle.DrawProgressBar(
            $"Ham Varlık Toplamı ({budgetReport.FileCount} dosya): {JamPerformanceAnalyzer.FormatBytes(budgetReport.TotalBytes)} / 100 MB hedef",
            ratio,
            ratio <= 0.7f ? JamStudioStyle.OkColor : ratio <= 1f ? JamStudioStyle.WarnColor : JamStudioStyle.ErrorColor);

        EditorGUILayout.Space(4f);
        DrawCategoryBar("Ses", budgetReport.AudioBytes, budgetReport.TotalBytes);
        DrawCategoryBar("Doku", budgetReport.TextureBytes, budgetReport.TotalBytes);
        DrawCategoryBar("Model", budgetReport.ModelBytes, budgetReport.TotalBytes);
        DrawCategoryBar("Sahne / Prefab", budgetReport.ScenePrefabBytes, budgetReport.TotalBytes);
        DrawCategoryBar("Diğer (Kod / Veri)", budgetReport.OtherBytes, budgetReport.TotalBytes);
        EditorGUILayout.EndVertical();

        JamStudioStyle.DrawSection("Diskteki En Büyük 15 Dosya");
        foreach (JamPerformanceAnalyzer.AssetEntry e in budgetReport.TopFiles)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            Color col = e.Bytes > 5L * 1024L * 1024L ? JamStudioStyle.WarnColor : JamStudioStyle.InfoColor;
            JamStudioStyle.DrawBadge(JamPerformanceAnalyzer.FormatBytes(e.Bytes), col, 80f);
            JamStudioStyle.DrawBadge(e.Category, JamStudioStyle.InfoColor, 88f);
            EditorGUILayout.LabelField(Path.GetFileName(e.AssetPath), EditorStyles.boldLabel);
            if (GUILayout.Button("Seç", GUILayout.Width(44f)))
            {
                UnityEngine.Object obj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(e.AssetPath);
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private static void DrawCategoryBar(string label, long bytes, long total)
    {
        float pct = total > 0 ? (float)bytes / total : 0f;
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(115f));
        JamStudioStyle.DrawProgressBar($"{JamPerformanceAnalyzer.FormatBytes(bytes)}  ({pct * 100f:0}%)", pct, JamStudioStyle.InfoColor);
        EditorGUILayout.EndHorizontal();
    }

    // ------------------------------------------------------------------ TAB 3: WEBGL & RELEASE
    private void DrawWebGlReadinessTab()
    {
        bool hasWebUrp = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/_JamKit/Settings/JamKit_URP_Web.asset") != null;
        string[] gameScenes = JamKitBuildScenes.GameScenePaths();
        bool hasGameScenes = gameScenes.Length > 0;
        bool buildSynced = EditorBuildSettings.scenes.Length > 0;
        bool hasActivePalette = Palette.Active != null;

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("WebGL & İtch.io Yayın Kontrol Listesi", JamStudioStyle.SubHeader);
        DrawCheck("Hafif WebGL URP varlığı (JamKit_URP_Web) mevcut", hasWebUrp);
        DrawCheck("Etkin proje paleti atanmış", hasActivePalette);
        DrawCheck($"Assets/_Game/Scenes altında yayın sahnesi var ({gameScenes.Length} sahne)", hasGameScenes);
        DrawCheck($"Build Settings dolu ({EditorBuildSettings.scenes.Length} sahne)", buildSynced);
        EditorGUILayout.LabelField("Not: JamKitBuild WebGL build sırasında decompressionFallback ayarını otomatik açıp sonra geri yükler.", JamStudioStyle.MiniWrap);
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Build Settings'i _Game'den Eşitle", GUILayout.Height(28f)))
            JamKitBuildScenes.Sync();
        if (GUILayout.Button("Windows Yayın Build'i Al", GUILayout.Height(28f)))
            JamKitBuild.BuildWindowsMenu();
        if (GUILayout.Button("WebGL (İtch) Build'i Al", GUILayout.Height(28f)))
            JamKitBuild.BuildWebGLMenu();
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawCheck(string text, bool ok)
    {
        EditorGUILayout.BeginHorizontal();
        JamStudioStyle.DrawBadge(ok ? "TAMAM" : "EKSİK", ok ? JamStudioStyle.OkColor : JamStudioStyle.WarnColor, 60f);
        EditorGUILayout.LabelField(text);
        EditorGUILayout.EndHorizontal();
    }
}
