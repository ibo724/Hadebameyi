using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates a ready-to-play level scene: game loop, player spawn, HUD, menus, EventSystem,
/// layered music, atmosphere and a 32x32 floor. Real levels go to _Game/Scenes (and Build Settings),
/// personal tests to _Game/Scenes/Sandbox.
/// </summary>
public sealed class NewLevelWizard : EditorWindow
{
    private string levelName = "Level01";
    private bool sandbox;
    private bool titleScreen;
    private int atmosphereIndex;
    private string[] atmosphereNames = new string[0];
    private AtmospherePreset[] atmospheres = new AtmospherePreset[0];

    [MenuItem("Tools/Hadebameyi/Yeni level sahnesi", priority = 0)]
    private static void Open()
    {
        var window = GetWindow<NewLevelWizard>(true, "Yeni level sahnesi");
        window.minSize = new Vector2(380f, 220f);
    }

    private void OnEnable()
    {
        string[] guids = AssetDatabase.FindAssets("t:AtmospherePreset");
        atmospheres = new AtmospherePreset[guids.Length];
        atmosphereNames = new string[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            atmospheres[i] = AssetDatabase.LoadAssetAtPath<AtmospherePreset>(AssetDatabase.GUIDToAssetPath(guids[i]));
            atmosphereNames[i] = atmospheres[i].name.Replace("ATM_", "");
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Ad Türkçe karakter ve boşluk içermemeli (örnek: Level01_Depo).", MessageType.None);
        levelName = EditorGUILayout.TextField("Sahne adı", levelName);
        sandbox = EditorGUILayout.Toggle(new GUIContent("Kişisel deneme (Sandbox)", "Sandbox_<Ad> olarak Scenes/Sandbox altına kaydedilir; Build Settings'e eklenmez."), sandbox);
        titleScreen = EditorGUILayout.Toggle(new GUIContent("Başlık ekranıyla başla", "Kapalıysa Play'e basınca oyun hemen başlar."), titleScreen);
        if (atmospheres.Length > 0) atmosphereIndex = EditorGUILayout.Popup("Atmosfer", atmosphereIndex, atmosphereNames);
        string path = TargetPath();
        EditorGUILayout.LabelField("Kaydedilecek yer", path, EditorStyles.miniLabel);
        string problem = Validate(levelName, path);
        if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
        using (new EditorGUI.DisabledScope(problem != null))
        {
            if (GUILayout.Button("Oluştur ve aç", GUILayout.Height(30)) && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Create(path, !sandbox, titleScreen, atmospheres.Length > 0 ? atmospheres[atmosphereIndex] : null);
                Close();
            }
        }
    }

    private string TargetPath() => sandbox
        ? $"Assets/_Game/Scenes/Sandbox/Sandbox_{levelName}.unity"
        : $"Assets/_Game/Scenes/{levelName}.unity";

    public static string Validate(string name, string path)
    {
        if (string.IsNullOrWhiteSpace(name)) return "Bir ad yaz.";
        foreach (char ch in name)
            if (!(ch < 128 && (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-')))
                return "Adda yalnız İngilizce harf, rakam, _ ve - kullan.";
        if (File.Exists(path)) return "Bu adla bir sahne zaten var.";
        return null;
    }

    public static Scene Create(string path, bool addToBuild, bool titleScreen, AtmospherePreset atmosphere)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var loop = new GameObject("Akis").AddComponent<GameLoop>();
        loop.startImmediately = !titleScreen;

        var music = loop.gameObject.AddComponent<MusicDirector>();
        music.set = AssetDatabase.LoadAssetAtPath<MusicSet>(JamKitAudioSetup.MusicSetPath);

        var spawn = new GameObject("OyuncuGirisi").AddComponent<PlayerSpawn>();
        spawn.transform.position = Vector3.zero;
        spawn.playerPrefab = JamKitPlayerAssets.Prefab;

        foreach (GameObject prefab in new[] { JamKitHudBuilder.Prefab, JamKitMenuBuilder.Prefab,
                     AssetDatabase.LoadAssetAtPath<GameObject>(JamKitInputSetup.EventSystemPath) })
            if (prefab != null) PrefabUtility.InstantiatePrefab(prefab);

        var floor = AssetDatabase.LoadAssetAtPath<GameObject>(VitrinContext.LibraryRoot + "01_Zemin/ZMN_32x32.prefab");
        if (floor != null)
        {
            var level = new GameObject("Level").transform;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(floor, level);
            instance.transform.position = new Vector3(-16f, 0f, -16f);
        }

        if (atmosphere != null) AtmosphereTools.Apply(atmosphere);

        JamKitEditorUtil.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        EditorSceneManager.SaveScene(scene, path);
        if (addToBuild) JamKitBuildScenes.Add(path);
        return scene;
    }
}
