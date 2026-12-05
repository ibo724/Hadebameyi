using UnityEngine;

/// <summary>Which palette and atmosphere the project currently uses. Lives in Resources.</summary>
public sealed class KitStyle : ScriptableObject
{
    public const string ResourcePath = "JamKitStyle";
    public Palette palette;
}
