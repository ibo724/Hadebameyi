using UnityEngine;

public enum SurfaceType
{
    [InspectorName("Beton / taş")] Concrete,
    [InspectorName("Metal")] Metal,
    [InspectorName("Ahşap")] Wood,
    [InspectorName("Çim / toprak")] Grass,
    [InspectorName("Su")] Water,
    [InspectorName("Yumuşak (halı, kum)")] Soft
}

/// <summary>
/// Marks what an object is made of, for footstep and bullet-impact sounds. Optional: without it the
/// surface is guessed from the physics or render material name (M_LVL_Metal → metal).
/// </summary>
[AddComponentMenu("Hadebameyi/Ses/Yüzey")]
public sealed class Surface : MonoBehaviour
{
    public SurfaceType type;
}
