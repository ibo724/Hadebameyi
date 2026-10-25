using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Teaches lessons step by step, builds greybox pieces and shows what the scene scan found.</summary>
public sealed class LDLessonWindow : EditorWindow
{
    private enum Tab { Ders, Denetim, Kit, Sozluk }
    private static readonly string[] TabNames = { "Ders", "Denetim", "Kit", "Sözlük" };
    private static GUIStyle stepStyle, currentStepStyle, richWrap;

    private Tab tab;
    private Vector2 scroll;
    private string glossarySearch = "";

    [MenuItem("Tools/Level Design/Ders Penceresi")]
    private static void OpenLesson() => Open(Tab.Ders);

    [MenuItem("Tools/Level Design/Sahneyi Denetle")]
    private static void OpenAudit() => Open(Tab.Denetim);

    [MenuItem("Tools/Level Design/Parça Kiti")]
    private static void OpenKit() => Open(Tab.Kit);

    private static void Open(Tab tab)
    {
        var window = GetWindow<LDLessonWindow>();
        window.titleContent = new GUIContent("Level Design");
        window.tab = tab;
        window.Show();
    }

    private void OnEnable()
    {
        LDScanService.Changed += Repaint;
        LDScanService.RequestScan();
    }

    private void OnDisable() => LDScanService.Changed -= Repaint;

    private void OnSelectionChange() => Repaint();

    private void OnGUI()
    {
        InitStyles();
        LDScanResult scan = LDScanService.Last;
        var newTab = (Tab)GUILayout.Toolbar((int)tab, TabNames);
        if (newTab != tab)
        {
            // The rest of this event was laid out for the old tab; stop here and redraw.
            tab = newTab;
            GUIUtility.ExitGUI();
        }
        if (scan.Pieces.Count == 0 && tab != Tab.Kit)
            EditorGUILayout.HelpBox("Sahnede rolü olan parça yok. Kit sekmesinden hazır parça ekle ya da kendi parçalarına aşağıdan rol ver.", MessageType.Info);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case Tab.Ders: DrawLesson(scan); break;
            case Tab.Denetim: DrawFindings(scan.Findings.OrderBy(f => f.Severity).ToList()); break;
            case Tab.Kit: DrawKit(); break;
            case Tab.Sozluk: DrawGlossary(); break;
        }
        EditorGUILayout.EndScrollView();

        DrawRoleButtons();
        EditorGUILayout.Space();
        if (GUILayout.Button("Kontrol et", GUILayout.Height(26))) LDScanService.ScanNow();
        EditorGUILayout.LabelField("Not: eğik açıyla döndürülmüş parçalar yaklaşık ölçülür.", EditorStyles.miniLabel);
    }

    private static void InitStyles()
    {
        if (stepStyle != null) return;
        stepStyle = new GUIStyle(EditorStyles.label);
        currentStepStyle = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };
        richWrap = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
    }

    private void DrawLesson(LDScanResult scan)
    {
        var lessons = LDLessons.All;
        int lessonIndex = Mathf.Max(0, lessons.ToList().FindIndex(l => l.Id == LDProgress.LessonId));
        int chosen = EditorGUILayout.Popup("Ders", lessonIndex, lessons.Select(l => l.Title).ToArray());
        LDLesson lesson = lessons[chosen];
        if (LDProgress.LessonId != lesson.Id)
        {
            LDProgress.LessonId = lesson.Id;
            GUIUtility.ExitGUI();
        }

        if (lesson.Table != null)
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button(new GUIContent("Tüm hayaletler", "Dersin bitmiş hâlini yarı saydam gösterir; üstünden geçerek kur."))) LDExampleBuilder.ShowGhosts(lesson.Table);
            if (GUILayout.Button("Hayaletleri kaldır")) LDExampleBuilder.ClearGhosts();
            if (GUILayout.Button(new GUIContent("Örnek sahneyi aç", "Dersin bitmiş hâlini ayrı bir sahnede kurar ve NavMesh'i bake eder.")))
                EditorApplication.delayCall += () => LDExampleBuilder.BuildExampleScene(lesson);
        }

        int last = lesson.Quiz.Length > 0 ? lesson.Steps.Length : lesson.Steps.Length - 1;
        int current = Mathf.Clamp(LDProgress.GetStep(lesson.Id), 0, last);
        EditorGUILayout.Space();
        for (int i = 0; i < lesson.Steps.Length; i++)
        {
            int stepIndex = i;
            LDStep step = lesson.Steps[i];
            LDStepResult result = step.Check?.Invoke(scan);
            bool autoOk = result == null || result.Passed;
            bool passed = autoOk && Enumerable.Range(0, step.ManualChecks.Length).All(m => LDProgress.GetManual(lesson.Id, stepIndex, m));
            string mark = passed ? "✓" : autoOk ? "•" : "✗";
            if (GUILayout.Button($"{mark}  {step.Title}", i == current ? currentStepStyle : stepStyle))
            {
                LDProgress.SetStep(lesson.Id, i);
                GUIUtility.ExitGUI();
            }
        }

        if (lesson.Quiz.Length > 0)
        {
            int correct = Enumerable.Range(0, lesson.Quiz.Length).Count(q => LDProgress.GetAnswer(lesson.Id, q) == lesson.Quiz[q].Correct);
            if (GUILayout.Button($"?  Bilgi testi ({correct}/{lesson.Quiz.Length} doğru)", current == lesson.Steps.Length ? currentStepStyle : stepStyle))
            {
                LDProgress.SetStep(lesson.Id, lesson.Steps.Length);
                GUIUtility.ExitGUI();
            }
        }

        if (current == lesson.Steps.Length) DrawQuiz(lesson);
        else DrawStep(lesson, current, scan);
    }

    private void DrawStep(LDLesson lesson, int index, LDScanResult scan)
    {
        LDStep step = lesson.Steps[index];
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(step.Title, EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Ne yapıyoruz", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(step.What, EditorStyles.wordWrappedLabel);
        EditorGUILayout.LabelField("Neden", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(step.Why, EditorStyles.wordWrappedLabel);

        if (step.Table.Length > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ölçü tablosu (Position | Scale)", EditorStyles.miniBoldLabel);
            foreach (LDTableRow row in step.Table)
                EditorGUILayout.SelectableLabel($"{row.Name}   ({LDRules.RoleLabel(row.Role)})    {V(row.Position)}   |   {V(row.Scale)}", GUILayout.Height(EditorGUIUtility.singleLineHeight));
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Bu adımın hayaletini göster")) LDExampleBuilder.ShowGhosts(step.Table);
        }

        if (step.Terms.Length > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Terimler", EditorStyles.miniBoldLabel);
            foreach (var (term, meaning) in step.Terms)
                EditorGUILayout.LabelField($"<b>{term}:</b> {meaning}", richWrap);
        }

        if (step.Action != null)
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button(step.ActionLabel, GUILayout.Height(24))) EditorApplication.delayCall += () => step.Action();
        }

        for (int i = 0; i < step.ManualChecks.Length; i++)
        {
            bool ticked = LDProgress.GetManual(lesson.Id, index, i);
            bool now = EditorGUILayout.ToggleLeft(step.ManualChecks[i], ticked);
            if (now != ticked) LDProgress.SetManual(lesson.Id, index, i, now);
        }

        if (step.Check != null)
            foreach (string problem in step.Check(scan).Problems)
                EditorGUILayout.HelpBox(problem, MessageType.Warning);

        DrawFindings(scan.ForRules(step.Rules).OrderBy(f => f.Severity).ToList());
    }

    private static void DrawQuiz(LDLesson lesson)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Bilgi testi", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Her soruda bir seçeneğe tıkla; cevabın ve açıklaması hemen görünür.", EditorStyles.wordWrappedMiniLabel);
        for (int q = 0; q < lesson.Quiz.Length; q++)
        {
            LDQuestion question = lesson.Quiz[q];
            int answer = LDProgress.GetAnswer(lesson.Id, q);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{q + 1}. {question.Text}", richWrap);
            for (int o = 0; o < question.Options.Length; o++)
                if (EditorGUILayout.ToggleLeft(question.Options[o], answer == o) && answer != o)
                {
                    LDProgress.SetAnswer(lesson.Id, q, o);
                    GUIUtility.ExitGUI();
                }
            if (answer < 0) continue;
            bool right = answer == question.Correct;
            string verdict = right ? "Doğru." : $"Yanlış. Doğru cevap: {question.Options[question.Correct]}.";
            EditorGUILayout.HelpBox($"{verdict} {question.Explanation}", right ? MessageType.Info : MessageType.Warning);
        }
        EditorGUILayout.Space();
        if (GUILayout.Button("Testi sıfırla"))
        {
            for (int q = 0; q < lesson.Quiz.Length; q++) LDProgress.SetAnswer(lesson.Id, q, -1);
            GUIUtility.ExitGUI();
        }
    }

    private void DrawGlossary()
    {
        glossarySearch = EditorGUILayout.TextField("Ara", glossarySearch);
        var entries = LDGlossary.Search(glossarySearch).ToList();
        if (entries.Count == 0) EditorGUILayout.HelpBox("Bu kelimeyle eşleşen terim yok.", MessageType.None);
        foreach (var group in entries.GroupBy(e => e.Category))
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(group.Key, EditorStyles.boldLabel);
            foreach (LDGlossaryEntry e in group)
                EditorGUILayout.LabelField($"<b>{e.Term}:</b> {e.Meaning}", richWrap);
        }
    }

    private static void DrawKit()
    {
        EditorGUILayout.HelpBox("Parça, Scene penceresinin ortasındaki noktaya eklenir, 0,5 m grid'e oturur ve altındaki zemine konur. Önce Scene'de yerine bak, sonra düğmeye bas. Rolü ve rengi hazır gelir.", MessageType.Info);
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            foreach (LDKitPart part in LDKit.Parts)
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(part.Label, GUILayout.Width(140), GUILayout.Height(22)))
                {
                    Vector3 pivot = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
                    GameObject go = LDKit.Create(part, pivot, LDKit.FloorTopAt(pivot));
                    Selection.activeGameObject = go;
                    LDScanService.RequestScan();
                }
                GUILayout.Label(part.Description, EditorStyles.wordWrappedMiniLabel);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Seçili parçalar", EditorStyles.boldLabel);
            GameObject[] selected = Selection.gameObjects;
            using (new EditorGUI.DisabledScope(selected.Length == 0))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("90° döndür")) LDKit.Rotate90(selected);
                if (GUILayout.Button("Grid'e oturt")) LDKit.SnapToGrid(selected);
            }
        }
    }

    private static void DrawFindings(List<LDFinding> findings)
    {
        if (findings.Count == 0) return;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Bulgular", EditorStyles.miniBoldLabel);
        foreach (LDFinding f in findings)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(Icon(f.Severity), GUILayout.Width(18), GUILayout.Height(18));
                GUILayout.Label($"Kural {f.Rule}: {f.Message}", EditorStyles.wordWrappedLabel);
                bool hasPlace = f.Target != null || f.Position != Vector3.zero;
                if (hasPlace && GUILayout.Button("Göster", GUILayout.Width(60))) Show(f);
            }
        }
    }

    private static void Show(LDFinding f)
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (f.Target != null)
        {
            Selection.activeObject = f.Target;
            view?.FrameSelected();
        }
        else view?.LookAt(f.Position);
    }

    private static void DrawRoleButtons()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Rol ata", EditorStyles.boldLabel);
        GameObject[] selected = Selection.gameObjects;
        using (new EditorGUI.DisabledScope(Application.isPlaying || selected.Length == 0))
        {
            var roles = (LDRoleType[])System.Enum.GetValues(typeof(LDRoleType));
            for (int i = 0; i < roles.Length; i += 2)
            using (new EditorGUILayout.HorizontalScope())
            for (int j = i; j < Mathf.Min(i + 2, roles.Length); j++)
                if (GUILayout.Button($"Seçilenler → {LDRules.RoleLabel(roles[j])}"))
                {
                    LDRoleAssigner.Assign(selected, roles[j]);
                    LDScanService.RequestScan();
                }
        }
        if (selected.Length == 0) EditorGUILayout.LabelField("Rol vermek için sahnede parça seç.", EditorStyles.miniLabel);
    }

    private static GUIContent Icon(LDSeverity s) => EditorGUIUtility.IconContent(
        s == LDSeverity.Hata ? "console.erroricon.sml" : s == LDSeverity.Uyari ? "console.warnicon.sml" : "console.infoicon.sml");

    private static string V(Vector3 v) => $"{LDRules.M(v.x)}; {LDRules.M(v.y)}; {LDRules.M(v.z)}";
}
