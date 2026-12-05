using UnityEditor;

/// <summary>Small helpers shared by kit editor tools.</summary>
public static class JamKitEditorUtil
{
    /// <summary>Creates every missing folder of an "Assets/..." path through the AssetDatabase.</summary>
    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }
}
