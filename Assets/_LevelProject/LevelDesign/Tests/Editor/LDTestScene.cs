using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Gives scene-based tests an empty active scene and removes what they created.</summary>
public sealed class LDTestScene
{
    private readonly List<GameObject> created = new List<GameObject>();
    private Scene previous, scratch;

    // Unity can't add a scene next to an unsaved untitled one (as in batch runs); that scene is used as is.
    public void Open()
    {
        previous = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(previous.path)) return;
        scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scratch);
    }

    public GameObject Track(GameObject go)
    {
        created.Add(go);
        return go;
    }

    public void Close()
    {
        foreach (GameObject go in created)
            if (go != null) Object.DestroyImmediate(go);
        created.Clear();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            Object.DestroyImmediate(root);
        if (!scratch.IsValid()) return;
        SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scratch, true);
    }
}
