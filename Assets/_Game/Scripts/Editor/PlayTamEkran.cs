using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Play opens the Game view maximized (Play Maximized) for everyone on the team, so a test run looks like
/// the full-screen game. Each person can turn it off from the menu; the choice is kept per machine.
/// A built game already starts full screen (Player Settings: Fullscreen Window, native resolution).
/// </summary>
[InitializeOnLoad]
public static class PlayTamEkran
{
    private const string Pref = "Hadebameyi.PlayTamEkran";
    private const string MenuPath = "Tools/Hadebameyi/Play'de tam ekran";

    static PlayTamEkran()
    {
        // The Game view reads the setting before ExitingEditMode, so it is set ahead of time: when the editor
        // loads and whenever Play ends (a Game view opened in between picks it up on the next run).
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) Apply();
        };
    }

    public static bool Enabled
    {
        get => EditorPrefs.GetBool(Pref, true);
        set => EditorPrefs.SetBool(Pref, value);
    }

    [MenuItem(MenuPath, priority = 30)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }

    /// <summary>Sets every open Game view to Play Maximized (or back to Play Focused).</summary>
    public static void Apply()
    {
        Type gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
        PropertyInfo behavior = gameView?.GetProperty("enterPlayModeBehavior", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (behavior == null) return;   // the editor changed its internals: leave the window as it is
        object value = Enum.Parse(behavior.PropertyType, Enabled ? "PlayMaximized" : "PlayFocused");
        foreach (UnityEngine.Object window in Resources.FindObjectsOfTypeAll(gameView)) behavior.SetValue(window, value);
    }
}
