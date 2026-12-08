using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>Draws a field marked [DisplayLabel] with its Turkish label; keeps [Range] sliders and [Min] limits. Put [DisplayLabel] first.</summary>
[CustomPropertyDrawer(typeof(DisplayLabelAttribute))]
public sealed class DisplayLabelDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUI.GetPropertyHeight(property, label, true);

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var content = new GUIContent(((DisplayLabelAttribute)attribute).Text, label.tooltip);
        RangeAttribute range = fieldInfo != null ? fieldInfo.GetCustomAttribute<RangeAttribute>() : null;
        if (range != null && property.propertyType == SerializedPropertyType.Float)
            EditorGUI.Slider(position, property, range.min, range.max, content);
        else if (range != null && property.propertyType == SerializedPropertyType.Integer)
            EditorGUI.IntSlider(position, property, (int)range.min, (int)range.max, content);
        else
            EditorGUI.PropertyField(position, property, content, true);
        MinAttribute min = fieldInfo != null ? fieldInfo.GetCustomAttribute<MinAttribute>() : null;
        if (min != null && property.propertyType == SerializedPropertyType.Float && property.floatValue < min.min) property.floatValue = min.min;
        if (min != null && property.propertyType == SerializedPropertyType.Integer && property.intValue < min.min) property.intValue = (int)min.min;
    }
}
