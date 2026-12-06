using UnityEngine;

/// <summary>Showcase helper: projects one of each decal onto the wall behind it when play starts.</summary>
[AddComponentMenu("")]
public sealed class VitrinDecalSamples : MonoBehaviour
{
    private void Start()
    {
        Vector3 normal = -transform.forward;
        Decals.Spawn(DecalKind.BulletHole, transform.position + transform.right * -3.5f, normal, 0.4f, 0f);
        Decals.Spawn(DecalKind.Scorch, transform.position + transform.right * -6f, normal, 1.6f, 0f);
        Decals.Spawn(DecalKind.Splat, transform.position + transform.right * 5f, normal, 1.2f, 0f);
    }
}
