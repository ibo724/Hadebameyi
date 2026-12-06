using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Interactive Jam Academy window mirroring LDLessonWindow for the 5 non-LD jam roles:
/// live automatic checks, step-by-step explanations, 1-click studio actions, mini-quizzes and a
/// searchable Turkish glossary of JamKit & game-dev concepts.
/// </summary>
public sealed class JamAcademyWindow : EditorWindow
{
    private enum Tab { Dersler, Sozluk }
    private static readonly string[] TabNames = { "Rol Dersleri (5 Dal)", "Ortak Jam Sözlüğü" };

    private const string PrefPrefix = "Hadebameyi.Academy.";

    private Tab tab;
    private int trackIndex;
    private int stepIndex;
    private Vector2 scroll;
    private string glossarySearch = "";
    private int glossaryFilter;
    private static readonly string[] GlossaryFilters = { "Tümü", "Ses", "Sanat", "UI", "Oynanış", "QA / Git" };

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Jam Akademisi (Rol Dersleri & Sözlük)", priority = 16)]
    public static void Open()
    {
        var win = GetWindow<JamAcademyWindow>("Jam Akademisi");
        win.minSize = new Vector2(600f, 540f);
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Hadebameyi Jam Akademisi",
            "Level Design dışındaki 5 dal için adım adım canlı kontrollü rehber, bilgi testi ve ortak sözlük.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (tab == Tab.Dersler) DrawLessonsTab();
        else DrawGlossaryTab();
        EditorGUILayout.EndScrollView();
    }

    private void DrawLessonsTab()
    {
        JamAcademyLessons.Track[] tracks = JamAcademyLessons.AllTracks;
        string[] names = tracks.Select(t => t.RoleTitle).ToArray();
        int chosen = EditorGUILayout.Popup("Rol / Dal Seç", trackIndex, names);
        if (chosen != trackIndex)
        {
            trackIndex = chosen;
            stepIndex = 0;
            GUIUtility.ExitGUI();
        }

        JamAcademyLessons.Track track = tracks[trackIndex];
        EditorGUILayout.HelpBox(track.Summary, MessageType.None);

        int passedCount = 0;
        var results = new JamAcademyLessons.CheckResult[track.Steps.Length];
        for (int i = 0; i < track.Steps.Length; i++)
        {
            results[i] = track.Steps[i].AutoCheck != null ? track.Steps[i].AutoCheck() : JamAcademyLessons.CheckResult.Ok("Hazır");
            if (results[i].Passed) passedCount++;
        }

        JamStudioStyle.DrawProgressBar(
            $"Canlı kontrol ilerlemesi: {passedCount} / {track.Steps.Length}",
            track.Steps.Length > 0 ? (float)passedCount / track.Steps.Length : 1f,
            passedCount == track.Steps.Length ? JamStudioStyle.OkColor : JamStudioStyle.InfoColor);

        // Step list selector
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        for (int i = 0; i < track.Steps.Length; i++)
        {
            string mark = results[i].Passed ? "✓" : "•";
            GUIStyle style = i == stepIndex ? EditorStyles.boldLabel : EditorStyles.label;
            if (GUILayout.Button($"{mark}  {i + 1}. {track.Steps[i].Title}", style))
            {
                stepIndex = i;
                GUIUtility.ExitGUI();
            }
        }
        if (track.Quiz != null && track.Quiz.Length > 0)
        {
            int correct = Enumerable.Range(0, track.Quiz.Length).Count(q => GetQuizAnswer(track.Id, q) == track.Quiz[q].Correct);
            GUIStyle qStyle = stepIndex == track.Steps.Length ? EditorStyles.boldLabel : EditorStyles.label;
            if (GUILayout.Button($"?  Bilgi Testi ({correct}/{track.Quiz.Length} doğru)", qStyle))
            {
                stepIndex = track.Steps.Length;
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndVertical();

        if (stepIndex >= track.Steps.Length)
        {
            DrawQuiz(track);
            return;
        }

        // Current step detail
        JamAcademyLessons.Step step = track.Steps[stepIndex];
        JamAcademyLessons.CheckResult check = results[stepIndex];

        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField(step.Title, JamStudioStyle.Header);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Ne yapıyoruz?", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(step.What, JamStudioStyle.Wrap);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Neden önemli?", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(step.Why, JamStudioStyle.Wrap);
        EditorGUILayout.Space(6f);

        EditorGUILayout.HelpBox((check.Passed ? "✓ GEÇTİ: " : "✗ BEKLİYOR: ") + check.Note,
            check.Passed ? MessageType.Info : MessageType.Warning);

        EditorGUILayout.BeginHorizontal();
        if (step.Action != null && GUILayout.Button(step.ActionLabel ?? "Aracı Aç", GUILayout.Height(26f)))
            step.Action();
        if (GUILayout.Button("Kontrolü Yenile", GUILayout.Height(26f), GUILayout.Width(125f)))
            Repaint();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4f);
        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(stepIndex <= 0))
            if (GUILayout.Button("← Önceki Adım")) stepIndex--;
        using (new EditorGUI.DisabledScope(stepIndex >= track.Steps.Length))
            if (GUILayout.Button("Sonraki Adım →")) stepIndex++;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
    }

    private static void DrawQuiz(JamAcademyLessons.Track track)
    {
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.LabelField("Bilgi Testi — " + track.RoleTitle, JamStudioStyle.Header);
        for (int q = 0; q < track.Quiz.Length; q++)
        {
            JamAcademyLessons.QuizQuestion item = track.Quiz[q];
            int ans = GetQuizAnswer(track.Id, q);
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField($"{q + 1}. {item.Question}", JamStudioStyle.Wrap);
            for (int o = 0; o < item.Options.Length; o++)
            {
                if (EditorGUILayout.ToggleLeft(item.Options[o], ans == o) && ans != o)
                {
                    EditorPrefs.SetInt($"{PrefPrefix}{track.Id}.q{q}", o);
                    GUIUtility.ExitGUI();
                }
            }
            if (ans >= 0)
            {
                bool right = ans == item.Correct;
                string prefix = right ? "✓ Doğru! " : $"✗ Yanlış (Doğru: {item.Options[item.Correct]}). ";
                EditorGUILayout.HelpBox(prefix + item.Explanation, right ? MessageType.Info : MessageType.Warning);
            }
        }
        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Testi Sıfırla", GUILayout.Width(120f)))
        {
            for (int q = 0; q < track.Quiz.Length; q++)
                EditorPrefs.DeleteKey($"{PrefPrefix}{track.Id}.q{q}");
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndVertical();
    }

    private static int GetQuizAnswer(string trackId, int q) => EditorPrefs.GetInt($"{PrefPrefix}{trackId}.q{q}", -1);

    private void DrawGlossaryTab()
    {
        EditorGUILayout.BeginHorizontal();
        glossarySearch = EditorGUILayout.TextField("Ara", glossarySearch);
        glossaryFilter = EditorGUILayout.Popup(glossaryFilter, GlossaryFilters, GUILayout.Width(115f));
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(4f);

        foreach (JamAcademyLessons.GlossaryTerm t in JamAcademyLessons.Glossary)
        {
            if (glossaryFilter > 0 && t.Discipline != GlossaryFilters[glossaryFilter]) continue;
            if (!string.IsNullOrWhiteSpace(glossarySearch))
            {
                string q = glossarySearch.Trim();
                if (t.Term.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && t.Meaning.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
            }
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            JamStudioStyle.DrawBadge(t.Discipline, JamStudioStyle.InfoColor, 72f);
            EditorGUILayout.LabelField(t.Term, EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(t.Meaning, JamStudioStyle.Wrap);
            EditorGUILayout.EndVertical();
        }
    }
}
