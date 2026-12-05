using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>Makes the kit actions project-wide and builds the shared EventSystem prefab.</summary>
public static class JamKitInputSetup
{
    public const string ActionsPath = "Assets/_JamKit/Settings/JamKit_Input.inputactions";
    public const string EventSystemPath = "Assets/_JamKit/Prefabs/UI/UI_EventSystem.prefab";

    [MenuItem("Tools/Hadebameyi/Kurulum/Girdi ayarlarını uygula")]
    public static void Apply()
    {
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        if (actions == null) throw new InvalidOperationException("Eylem dosyası bulunamadı: " + ActionsPath);
        InputSystem.actions = actions;
        BuildEventSystemPrefab(actions);
        AssetDatabase.SaveAssets();
    }

    private static void BuildEventSystemPrefab(InputActionAsset actions)
    {
        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Prefabs/UI");
        var root = new GameObject("UI_EventSystem");
        try
        {
            root.AddComponent<EventSystem>();
            var module = root.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = actions;
            module.point = InputActionReference.Create(actions.FindAction("UI/Point"));
            module.leftClick = InputActionReference.Create(actions.FindAction("UI/Click"));
            module.rightClick = InputActionReference.Create(actions.FindAction("UI/RightClick"));
            module.middleClick = InputActionReference.Create(actions.FindAction("UI/MiddleClick"));
            module.scrollWheel = InputActionReference.Create(actions.FindAction("UI/ScrollWheel"));
            module.move = InputActionReference.Create(actions.FindAction("UI/Navigate"));
            module.submit = InputActionReference.Create(actions.FindAction("UI/Submit"));
            module.cancel = InputActionReference.Create(actions.FindAction("UI/Cancel"));
            PrefabUtility.SaveAsPrefabAsset(root, EventSystemPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
