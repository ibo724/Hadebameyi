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
            // The importer keeps one InputActionReference sub-asset per action; only those survive in a prefab
            // (InputActionReference.Create makes an unsaved object that serializes as null: no mouse in menus).
            // The module's own setters swap in fresh unsaved references, so the fields are written directly.
            var so = new SerializedObject(module);
            foreach (var (field, action) in new[]
            {
                ("m_PointAction", "UI/Point"), ("m_LeftClickAction", "UI/Click"), ("m_RightClickAction", "UI/RightClick"),
                ("m_MiddleClickAction", "UI/MiddleClick"), ("m_ScrollWheelAction", "UI/ScrollWheel"), ("m_MoveAction", "UI/Navigate"),
                ("m_SubmitAction", "UI/Submit"), ("m_CancelAction", "UI/Cancel"),
            })
                so.FindProperty(field).objectReferenceValue = Ref(actions, action);
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, EventSystemPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static InputActionReference Ref(InputActionAsset actions, string path)
    {
        InputAction action = actions.FindAction(path);
        if (action == null) return null;
        foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(actions)))
            if (o is InputActionReference r && r.action != null && r.action.id == action.id) return r;
        return null;
    }
}
