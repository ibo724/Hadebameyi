using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates (or reopens) a lesson scene with the greybox materials ready.</summary>
public static class LDLessonSceneSetup
{
    public const string ScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders01_Arena.unity";
    private const string Root = "Assets/_LevelProject/LevelDesign";

    public static void CreateOrOpen() => CreateOrOpen(ScenePath);

    public static void CreateOrOpen(string scenePath)
    {
        if (Application.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        LDMaterials.EnsureAll();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null)
        {
            EditorSceneManager.OpenScene(scenePath);
            return;
        }

        if (!AssetDatabase.IsValidFolder(Root + "/Scenes")) AssetDatabase.CreateFolder(Root, "Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("Arena");
        EditorSceneManager.SaveScene(scene, scenePath);
    }
}
