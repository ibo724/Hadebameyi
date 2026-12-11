using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Visual Prefab Placement Palette (A2) for level designers, artists and rookies:
/// lists _JamKit, _Game and PrefabKutuphanesi prefabs with thumbnails and search, and lets you
/// click-stamp prefabs onto SceneView surfaces with 0.25 m grid snap and 90° rotation (R key).
/// </summary>
public sealed class JamAssetPaletteWindow : EditorWindow
{
    private enum SourceFilter { Tumu, Level, AssetPaketi, JamKit, Oyun, Kutuphane }
    private static readonly string[] FilterLabels = { "Tümü", "Level Kütüphanesi", "Asset Paketi", "JamKit", "_Game", "Kütüphane" };

    private sealed class PrefabItem
    {
        public GameObject Prefab;
        public string Name;
        public string Path;
        public string Category;
        public SourceFilter Source;
    }

    private readonly List<PrefabItem> allItems = new List<PrefabItem>();
    private SourceFilter filter = SourceFilter.Tumu;
    private string search = "";
    private float tileSize = 96f;
    private Vector2 scroll;

    // Placement brush state
    private PrefabItem activeItem;
    private bool placementActive;
    private float gridSnap = 0.25f;
    private float yawDegrees;
    private bool alignToNormal;
    private bool hasHit;
    private Vector3 hitPoint;
    private Vector3 hitNormal = Vector3.up;

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Hızlı Yerleştirme Paleti (A2)", priority = 15)]
    [MenuItem("Tools/Hadebameyi/Level/Hızlı Yerleştirme Paleti (A2)", priority = 26)]
    public static void Open()
    {
        var win = GetWindow<JamAssetPaletteWindow>("Yerleştirme Paleti");
        win.minSize = new Vector2(460f, 520f);
    }

    private void OnEnable()
    {
        RefreshCatalog();
        if (AssetDatabase.IsValidFolder(JamLevelLibrary.Root)) filter = SourceFilter.Level;
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        placementActive = false;
    }

    private void RefreshCatalog()
    {
        allItems.Clear();
        ScanFolder(JamLevelLibrary.Root, SourceFilter.Level);
        ScanFolder("Assets/_JamKit/AssetPack/Prefabs", SourceFilter.AssetPaketi);
        ScanFolder("Assets/_JamKit/Prefabs", SourceFilter.JamKit);
        ScanFolder("Assets/_Game/Prefabs", SourceFilter.Oyun);
        ScanFolder("Assets/_Game/Levels", SourceFilter.Oyun);
        ScanFolder("Assets/_Game/Art/Models", SourceFilter.Oyun);
        ScanFolder("Assets/_LevelProject/PrefabKutuphanesi/Prefablar", SourceFilter.Kutuphane);
        allItems.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    private void ScanFolder(string folder, SourceFilter src)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            string dir = Path.GetFileName(Path.GetDirectoryName(path));
            allItems.Add(new PrefabItem
            {
                Prefab = prefab,
                Name = prefab.name,
                Path = path,
                Category = dir ?? "",
                Source = src,
            });
        }
    }

    private void OnGUI()
    {
        JamStudioStyle.DrawBanner(
            "Hızlı Yerleştirme Paleti (A2)",
            "Bir prefab seç → Scene görünümünde tıkla yerleştir. [R]: 90° döndür · [Shift+R]: sıfırla · [Esc]: fırçadan çık.");

        // Controls bar
        EditorGUILayout.BeginVertical(JamStudioStyle.Card);
        EditorGUILayout.BeginHorizontal();
        filter = (SourceFilter)GUILayout.Toolbar((int)filter, FilterLabels, GUILayout.Height(22f));
        if (GUILayout.Button("Yenile", GUILayout.Width(58f), GUILayout.Height(22f))) RefreshCatalog();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        search = EditorGUILayout.TextField("Ara", search);
        tileSize = EditorGUILayout.Slider(tileSize, 64f, 132f, GUILayout.Width(130f));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        gridSnap = EditorGUILayout.FloatField("Izgara (m)", gridSnap, GUILayout.Width(150f));
        gridSnap = Mathf.Clamp(gridSnap, 0f, 4f);
        yawDegrees = EditorGUILayout.FloatField("Açı (°)", yawDegrees, GUILayout.Width(130f));
        alignToNormal = EditorGUILayout.ToggleLeft("Yüzeye eğ", alignToNormal, GUILayout.Width(90f));
        GUILayout.FlexibleSpace();
        if (placementActive && activeItem != null)
        {
            JamStudioStyle.DrawBadge("YERLEŞTİRME AÇIK: " + activeItem.Name, JamStudioStyle.OkColor);
            if (GUILayout.Button("Durdur (Esc)", GUILayout.Width(92f)))
            {
                placementActive = false;
                SceneView.RepaintAll();
            }
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        // Filtered grid
        List<PrefabItem> visible = allItems.Where(Matches).ToList();
        EditorGUILayout.LabelField($"{visible.Count} prefab gösteriliyor", EditorStyles.miniLabel);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        float avail = Mathf.Max(200f, position.width - 28f);
        int cols = Mathf.Max(2, Mathf.FloorToInt(avail / (tileSize + 10f)));
        int idx = 0;

        while (idx < visible.Count)
        {
            EditorGUILayout.BeginHorizontal();
            for (int c = 0; c < cols; c++)
            {
                if (idx >= visible.Count)
                {
                    GUILayout.FlexibleSpace();
                    continue;
                }
                DrawTile(visible[idx++]);
            }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }

    private bool Matches(PrefabItem item)
    {
        if (filter != SourceFilter.Tumu && item.Source != filter) return false;
        // The level library holds variants of the other sources; "Tümü" shows the originals once.
        if (filter == SourceFilter.Tumu && item.Source == SourceFilter.Level) return false;
        if (string.IsNullOrWhiteSpace(search)) return true;
        string q = search.Trim();
        return item.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
            || item.Category.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void DrawTile(PrefabItem item)
    {
        bool selected = placementActive && activeItem == item;
        GUIStyle boxStyle = new GUIStyle(EditorStyles.helpBox);
        Rect card = EditorGUILayout.BeginVertical(boxStyle, GUILayout.Width(tileSize), GUILayout.Height(tileSize + 34f));
        if (selected)
            EditorGUI.DrawRect(new Rect(card.x, card.y, card.width, card.height), new Color(JamStudioStyle.OkColor.r, JamStudioStyle.OkColor.g, JamStudioStyle.OkColor.b, 0.25f));

        Texture2D preview = AssetPreview.GetAssetPreview(item.Prefab) ?? AssetPreview.GetMiniThumbnail(item.Prefab);
        Rect imgRect = GUILayoutUtility.GetRect(tileSize - 10f, tileSize - 14f);
        if (preview != null) GUI.DrawTexture(imgRect, preview, ScaleMode.ScaleToFit, true);

        var nameStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
        EditorGUILayout.LabelField(new GUIContent(item.Name, $"{item.Path}\nTıkla: yerleştirme fırçası · Sağ tık: Project'te seç"), nameStyle);
        EditorGUILayout.EndVertical();

        Event e = Event.current;
        if (e.type == EventType.MouseDown && card.Contains(e.mousePosition))
        {
            if (e.button == 1)
            {
                Selection.activeObject = item.Prefab;
                EditorGUIUtility.PingObject(item.Prefab);
            }
            else if (e.button == 0)
            {
                activeItem = item;
                placementActive = true;
                SceneView.RepaintAll();
                Repaint();
            }
            e.Use();
        }
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (!placementActive || activeItem == null || activeItem.Prefab == null) return;

        Event e = Event.current;
        int controlId = GUIUtility.GetControlID(FocusType.Passive);

        if (e.type == EventType.KeyDown)
        {
            if (e.keyCode == KeyCode.Escape)
            {
                placementActive = false;
                Repaint();
                sceneView.Repaint();
                e.Use();
                return;
            }
            if (e.keyCode == KeyCode.R)
            {
                yawDegrees = e.shift ? 0f : (yawDegrees + 90f) % 360f;
                Repaint();
                sceneView.Repaint();
                e.Use();
                return;
            }
        }

        // Raycast onto scene geometry or Y=0 plane
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        hasHit = false;
        if (Physics.Raycast(ray, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore))
        {
            hitPoint = hit.point;
            hitNormal = hit.normal;
            hasHit = true;
        }
        else
        {
            var groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (groundPlane.Raycast(ray, out float enter) && enter > 0f && enter < 500f)
            {
                hitPoint = ray.GetPoint(enter);
                hitNormal = Vector3.up;
                hasHit = true;
            }
        }

        if (hasHit && gridSnap > 0.001f)
        {
            hitPoint.x = Mathf.Round(hitPoint.x / gridSnap) * gridSnap;
            hitPoint.z = Mathf.Round(hitPoint.z / gridSnap) * gridSnap;
        }

        if (e.type == EventType.Layout)
            HandleUtility.AddDefaultControl(controlId);

        if (hasHit)
        {
            Quaternion rot = ComputeRotation();
            Handles.color = JamStudioStyle.OkColor;
            Handles.DrawWireDisc(hitPoint + hitNormal * 0.02f, hitNormal, 0.45f);
            Vector3 fwd = rot * Vector3.forward;
            Handles.ArrowHandleCap(0, hitPoint + Vector3.up * 0.1f, Quaternion.LookRotation(fwd, Vector3.up), 0.7f, EventType.Repaint);
            Handles.Label(hitPoint + Vector3.up * 0.55f, $"{activeItem.Name} ({yawDegrees:0}°)");

            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                StampPrefab(hitPoint, rot);
                e.Use();
            }
        }

        if (e.type == EventType.MouseMove) sceneView.Repaint();
    }

    private Quaternion ComputeRotation()
    {
        Quaternion yaw = Quaternion.Euler(0f, yawDegrees, 0f);
        if (!alignToNormal) return yaw;
        return Quaternion.FromToRotation(Vector3.up, hitNormal) * yaw;
    }

    private void StampPrefab(Vector3 pos, Quaternion rot)
    {
        Transform parent = Selection.activeTransform != null && Selection.activeGameObject.scene.IsValid() && Selection.activeGameObject.transform.childCount > 0 && !PrefabUtility.IsPartOfPrefabInstance(Selection.activeGameObject)
            ? Selection.activeTransform
            : null;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(activeItem.Prefab, parent);
        if (instance == null) return;
        instance.transform.SetPositionAndRotation(pos, rot);
        Undo.RegisterCreatedObjectUndo(instance, "Prefab yerleştir: " + activeItem.Name);
        Selection.activeGameObject = instance;
    }
}
