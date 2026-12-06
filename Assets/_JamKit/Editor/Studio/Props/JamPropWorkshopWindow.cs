using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Procedural Prop Workshop window (A11): pick from 12 palette-consistent multi-part FPS/jam props,
/// customize scale, palette roles and optional gameplay components, and stamp into scene or save as prefab.
/// </summary>
public sealed class JamPropWorkshopWindow : EditorWindow
{
    private JamPropRecipes.Kind selectedKind = JamPropRecipes.Kind.ControlTerminal;
    private JamPropRecipes.Spec spec = JamPropRecipes.Spec.DefaultFor(JamPropRecipes.Kind.ControlTerminal);
    private Vector2 scroll;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Kodsuz Prop Atölyesi (A11)", priority = 18)]
    public static void Open()
    {
        var win = GetWindow<JamPropWorkshopWindow>("Prop Atölyesi (A11)");
        win.minSize = new Vector2(560f, 520f);
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Kodsuz Prop Atölyesi (A11)",
            "Blender açmadan etkin paletli (Jam/Matte), taban pivotlu, collider'lı ve mekanikli 12 hazır sahne eşyası üret.");

        scroll = EditorGUILayout.BeginScrollView(scroll);

        JamStudioStyle.DrawSection("1. Prop Tarifi Seç");
        var allKinds = (JamPropRecipes.Kind[])Enum.GetValues(typeof(JamPropRecipes.Kind));
        int cols = 3;
        for (int i = 0; i < allKinds.Length; i += cols)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < cols; c++)
            {
                int idx = i + c;
                if (idx >= allKinds.Length)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }
                JamPropRecipes.Kind k = allKinds[idx];
                bool active = k == selectedKind;
                Color prev = GUI.backgroundColor;
                if (active) GUI.backgroundColor = JamStudioStyle.ActiveAccent;
                if (GUILayout.Button(ObjectNames.NicifyVariableName(k.ToString()), GUILayout.Height(28f)))
                {
                    selectedKind = k;
                    spec = JamPropRecipes.Spec.DefaultFor(k);
                }
                GUI.backgroundColor = prev;
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(JamPropRecipes.DescriptionOf(selectedKind), MessageType.Info);

        JamStudioStyle.DrawSection("2. Özelleştir");
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        spec.CustomName = EditorGUILayout.TextField("Ad (Prop_<Ad>)", spec.CustomName);
        spec.Scale = EditorGUILayout.Slider("Ölçek Çarpanı", spec.Scale, 0.4f, 2.5f);
        spec.PrimaryRole = DrawRolePopup("Ana Palet Rolü", spec.PrimaryRole);
        spec.SecondaryRole = DrawRolePopup("İkincil Palet Rolü", spec.SecondaryRole);
        spec.AccentRole = DrawRolePopup("Vurgu / Işık Rolü", spec.AccentRole);
        spec.AddGameplayComponent = EditorGUILayout.Toggle("Oynanış Bileşeni Ekle (Etkileşim / Siper / Patlama / Işık)", spec.AddGameplayComponent);
        if (selectedKind == JamPropRecipes.Kind.WarningSign)
            spec.SignText = EditorGUILayout.TextField("Tabela Yazısı", spec.SignText);
        EditorGUILayout.EndVertical();

        JamStudioStyle.DrawSection("3. Üret");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Sahneye Yerleştir (Scene Noktası)", GUILayout.Height(32f)))
        {
            GameObject go = JamPropRecipes.Build(spec);
            go.transform.position = JamStudioStyle.SceneSpawnPoint();
            Undo.RegisterCreatedObjectUndo(go, "Prop oluştur: " + go.name);
            Selection.activeGameObject = go;
            JamStudioStyle.FocusScenePosition(go.transform.position + Vector3.up * 0.7f, 5f);
        }
        if (GUILayout.Button("Prefab Kaydet (_Game/Prefabs/Props)", GUILayout.Height(32f)))
        {
            GameObject p = JamPropRecipes.SaveAsPrefab(spec);
            if (p != null) Debug.Log("Prop Atölyesi: prefab kaydedildi → " + AssetDatabase.GetAssetPath(p));
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8f);
        if (GUILayout.Button("Tüm 12 Prop'u Tek Tıkla Başlangıç Paketi Olarak _Game/Prefabs/Props'a Üret", GUILayout.Height(26f)))
        {
            foreach (JamPropRecipes.Kind k in allKinds)
                JamPropRecipes.SaveAsPrefab(JamPropRecipes.Spec.DefaultFor(k));
            AssetDatabase.SaveAssets();
            Debug.Log("Prop Atölyesi: 12 adet palet uyumlu prop Assets/_Game/Prefabs/Props/ altına üretildi.");
        }

        EditorGUILayout.EndScrollView();
    }

    private static string DrawRolePopup(string label, string current)
    {
        Palette p = Palette.Active;
        if (p == null || p.entries == null || p.entries.Length == 0)
            return EditorGUILayout.TextField(label, current);
        string[] roles = p.entries.Select(e => e.role).ToArray();
        int idx = Mathf.Max(0, Array.IndexOf(roles, current));
        idx = EditorGUILayout.Popup(label, idx, roles);
        return roles[idx];
    }
}
