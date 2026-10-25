using UnityEngine;

public enum LDZoneType
{
    [InspectorName("Başlangıç")] Baslangic,
    [InspectorName("Gerilim")] Gerilim,
    [InspectorName("Çatışma")] Catisma,
    [InspectorName("Dinlenme")] Dinlenme,
    [InspectorName("Çıkış")] Cikis
}

/// <summary>Marks a stretch of the level by its pacing role: start, tension, combat, rest or exit. Data only.</summary>
[AddComponentMenu("Level Design/LD Bölge")]
public sealed class LDZone : MonoBehaviour
{
    public LDZoneType type;
    [Tooltip("Bölgenin kutusu (metre), nesnenin konumu merkezdir.")]
    public Vector3 size = new Vector3(6, 3, 6);

    public Bounds Bounds => new Bounds(transform.position, size);

    private void OnDrawGizmos()
    {
        Gizmos.color = ColorOf(type);
        Gizmos.DrawWireCube(transform.position, size);
    }

    public static Color ColorOf(LDZoneType t)
    {
        switch (t)
        {
            case LDZoneType.Gerilim: return new Color(0.95f, 0.75f, 0.2f, 0.8f);
            case LDZoneType.Catisma: return new Color(0.95f, 0.3f, 0.25f, 0.8f);
            case LDZoneType.Dinlenme: return new Color(0.3f, 0.8f, 0.5f, 0.8f);
            default: return new Color(0.4f, 0.7f, 1f, 0.8f);
        }
    }
}
