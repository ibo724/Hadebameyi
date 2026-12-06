using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put on a 3D TextMesh so walls hide it: swaps the built-in font material (which draws on top of
/// everything once a screen-space canvas has rendered) for a depth-tested Jam/WorldText material
/// that follows the font's atlas when it is rebuilt.
/// </summary>
[RequireComponent(typeof(TextMesh))]
[AddComponentMenu("Hadebameyi/Görünüm/Dünya Yazısı")]
public sealed class WorldText : MonoBehaviour
{
    private static readonly Dictionary<Font, Material> materials = new Dictionary<Font, Material>();
    private static bool listening;

    private void Awake()
    {
        var mesh = GetComponent<TextMesh>();
        Material m = MaterialFor(mesh.font);
        if (m != null) GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    /// <summary>The shared depth-tested material for a font (null if the shader is missing).</summary>
    public static Material MaterialFor(Font font)
    {
        if (font == null) return null;
        if (materials.TryGetValue(font, out Material existing) && existing != null) return existing;
        Shader shader = VfxConfig.Find("Jam/WorldText");
        if (shader == null) return null;
        var m = new Material(shader) { name = "WorldText_" + font.name, mainTexture = font.material.mainTexture };
        materials[font] = m;
        if (!listening)
        {
            Font.textureRebuilt += OnFontRebuilt;
            listening = true;
        }
        return m;
    }

    private static void OnFontRebuilt(Font font)
    {
        if (materials.TryGetValue(font, out Material m) && m != null) m.mainTexture = font.material.mainTexture;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        materials.Clear();
        if (listening) Font.textureRebuilt -= OnFontRebuilt;
        listening = false;
    }
}
