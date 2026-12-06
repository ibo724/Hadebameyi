using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Narrative, Enemy Bark & Scene Copy Editor window:
/// - Tab 1: Edit all 6 Turkish bark lines across every EnemyData asset + 1-click tone presets
/// - Tab 2: Centralized scene-wide copy editor for objectives, prompts, doors, switches, labels & TMP UI
/// </summary>
public sealed class JamNarrativeStudioWindow : EditorWindow
{
    private enum Tab { Haykirislar, SahneMetinleri }
    private static readonly string[] TabNames = { "Düşman Haykırışları (Bark)", "Sahne Metinleri & Kopya" };

    private Tab tab;
    private Vector2 scroll;

    // Tab 1: Barks
    private readonly List<EnemyData> enemies = new List<EnemyData>();
    private int selectedPreset;

    // Tab 2: Copy
    private List<JamCopyScanner.CopyEntry> copyEntries = new List<JamCopyScanner.CopyEntry>();
    private string copySearch = "";
    private int copyTypeFilter;
    private static readonly string[] CopyTypes = { "Tümü", "Görev", "Etkileşim", "Kapı", "Şalter", "Taşınabilir", "Sayaç", "Dünya Yazısı", "UI (TMP)" };

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Metin, Görev ve Haykırış Stüdyosu", priority = 17)]
    public static void Open()
    {
        var win = GetWindow<JamNarrativeStudioWindow>("Metin & Haykırış");
        win.minSize = new Vector2(640f, 520f);
    }

    private void OnEnable()
    {
        RefreshEnemies();
        RefreshCopy();
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Metin, Görev ve Haykırış Stüdyosu",
            "Düşman repliklerini tek yerden yaz, sahnedeki tüm görev/istem/arayüz metinlerini yazım ve ton için düzenle.");

        var next = (Tab)GUILayout.Toolbar((int)tab, TabNames, GUILayout.Height(24f));
        if (next != tab)
        {
            tab = next;
            if (tab == Tab.Haykirislar) RefreshEnemies();
            else RefreshCopy();
            GUIUtility.ExitGUI();
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (tab == Tab.Haykirislar) DrawBarksTab();
        else DrawCopyTab();
        EditorGUILayout.EndScrollView();
    }

    private void RefreshEnemies()
    {
        enemies.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyData"))
        {
            var e = AssetDatabase.LoadAssetAtPath<EnemyData>(AssetDatabase.GUIDToAssetPath(guid));
            if (e != null) enemies.Add(e);
        }
        enemies.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
    }

    private void DrawBarksTab()
    {
        EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
        selectedPreset = EditorGUILayout.Popup("Ton Ön Ayarı", selectedPreset, JamCopyScanner.BarkPresets.Select(p => p.Name).ToArray());
        if (GUILayout.Button("Tüm Düşmanlara Uygula", GUILayout.Width(165f)))
        {
            foreach (EnemyData e in enemies) JamCopyScanner.ApplyBarkPreset(e, JamCopyScanner.BarkPresets[selectedPreset]);
            AssetDatabase.SaveAssets();
        }
        if (GUILayout.Button("Yenile", GUILayout.Width(58f))) RefreshEnemies();
        EditorGUILayout.EndHorizontal();

        foreach (EnemyData e in enemies)
        {
            if (e == null) continue;
            EditorGUILayout.BeginVertical(JamStudioStyle.Card);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{e.displayName}  ({e.name})", JamStudioStyle.SubHeader);
            if (GUILayout.Button("Ön Ayarı Uygula", GUILayout.Width(115f)))
            {
                JamCopyScanner.ApplyBarkPreset(e, JamCopyScanner.BarkPresets[selectedPreset]);
                AssetDatabase.SaveAssets();
            }
            if (GUILayout.Button("Seç", GUILayout.Width(44f))) Selection.activeObject = e;
            EditorGUILayout.EndHorizontal();

            EditorGUI.BeginChangeCheck();
            string spotted = EditorGUILayout.TextField("Oyuncuyu görünce", e.barkSpotted);
            string lost = EditorGUILayout.TextField("Gözden kaybedince", e.barkLost);
            string flank = EditorGUILayout.TextField("Yandan dolanırken", e.barkFlank);
            string cover = EditorGUILayout.TextField("Siper alırken", e.barkCover);
            string hurt = EditorGUILayout.TextField("Vurulunca", e.barkHurt);
            string search = EditorGUILayout.TextField("Ararken", e.barkSearch);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(e, "Düşman haykırışını düzenle");
                e.barkSpotted = spotted;
                e.barkLost = lost;
                e.barkFlank = flank;
                e.barkCover = cover;
                e.barkHurt = hurt;
                e.barkSearch = search;
                EditorUtility.SetDirty(e);
            }
            EditorGUILayout.EndVertical();
        }
    }

    private void RefreshCopy()
    {
        copyEntries = JamCopyScanner.ScanActiveScene();
    }

    private void DrawCopyTab()
    {
        EditorGUILayout.BeginHorizontal(JamStudioStyle.Card);
        copySearch = EditorGUILayout.TextField("Ara", copySearch);
        copyTypeFilter = EditorGUILayout.Popup(copyTypeFilter, CopyTypes, GUILayout.Width(120f));
        if (GUILayout.Button("Tara", GUILayout.Width(55f))) RefreshCopy();
        if (GUILayout.Button("Markdown Dışa Aktar", GUILayout.Width(135f)))
        {
            string path = JamCopyScanner.ExportActiveSceneCopy(copyEntries);
            Debug.Log("Metin listesi kaydedildi: " + path);
            EditorUtility.RevealInFinder(path);
        }
        EditorGUILayout.EndHorizontal();

        int shown = 0;
        foreach (JamCopyScanner.CopyEntry entry in copyEntries)
        {
            if (entry.Target == null) continue;
            if (copyTypeFilter > 0 && entry.SourceType != CopyTypes[copyTypeFilter]) continue;
            string current = entry.Getter?.Invoke() ?? "";
            if (!string.IsNullOrWhiteSpace(copySearch))
            {
                string q = copySearch.Trim();
                if (current.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0
                    && entry.ObjectName.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
            }
            shown++;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            JamStudioStyle.DrawBadge(entry.SourceType, JamStudioStyle.InfoColor, 86f);
            EditorGUILayout.LabelField($"{entry.ObjectName} · {entry.FieldLabel}", EditorStyles.miniBoldLabel, GUILayout.Width(175f));

            EditorGUI.BeginChangeCheck();
            string edited = EditorGUILayout.TextField(current);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(entry.Target, "Sahne metnini düzenle");
                entry.Setter?.Invoke(edited);
                EditorUtility.SetDirty(entry.Target);
            }
            if (GUILayout.Button("Seç", GUILayout.Width(42f))) Selection.activeObject = entry.Target;
            EditorGUILayout.EndHorizontal();
        }
        if (shown == 0) EditorGUILayout.HelpBox("Filtreye uyan metin bulunmadı.", MessageType.Info);
    }
}
