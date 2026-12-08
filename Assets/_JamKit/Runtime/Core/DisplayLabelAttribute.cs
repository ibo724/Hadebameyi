using UnityEngine;

/// <summary>
/// Shows a field under a Turkish label in the Inspector (the field keeps its English name in code).
/// Write it before [Range] / [Min]: Unity draws a field with its first attribute's drawer.
/// </summary>
public sealed class DisplayLabelAttribute : PropertyAttribute
{
    public readonly string Text;
    public DisplayLabelAttribute(string text) => Text = text;
}
