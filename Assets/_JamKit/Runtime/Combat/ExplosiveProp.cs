using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Explosive barrel, gas tank, mine: when its Health runs out it explodes after a short fuse
/// (so barrels chain), hurting everything around, with flash, smoke, scorch, shake and noise.
/// </summary>
[RequireComponent(typeof(Health))]
[AddComponentMenu("Hadebameyi/Savaş/Patlayıcı Nesne")]
public sealed class ExplosiveProp : MonoBehaviour
{
    [Min(0.5f)] public float radius = 5f;
    [Min(0f)] public float damage = 80f;
    [Min(0f), Tooltip("İtme (m/sn).")] public float force = 10f;
    [Range(0f, 1f), Tooltip("Vurulduktan sonra patlamaya kalan süre (zincirleme için kısa bir gecikme).")] public float fuse = 0.15f;
    public SoundCue sound;
    public UnityEvent onExploded = new UnityEvent();

    private bool exploded;

    private void Awake() => GetComponent<Health>().Died += OnDied;

    private void OnDied(DamageInfo info)
    {
        if (!exploded) StartCoroutine(Explode());
    }

    private IEnumerator Explode()
    {
        exploded = true;
        if (fuse > 0f) yield return new WaitForSeconds(fuse);
        Vector3 center = transform.position + Vector3.up * 0.5f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Damage.Radial(center, radius, damage, DamageType.Explosion, gameObject, force);
        Vfx.Play(VfxKind.Explosion, center, Vector3.up, radius / 4f);
        if (Physics.Raycast(center, Vector3.down, out RaycastHit ground, 3f, GameLayers.ShotMask, QueryTriggerInteraction.Ignore))
            Decals.Spawn(DecalKind.Scorch, ground.point, ground.normal, radius * 0.7f, 40f);
        if (sound != null) AudioService.Play(sound, center);
        NoiseSystem.Emit(center, 35f, gameObject);
        if (PlayerMotor.Current != null)
        {
            float distance = Vector3.Distance(PlayerMotor.Current.transform.position, center);
            CameraShake.Add(Mathf.Clamp01(1f - distance / (radius * 3f)) * 0.8f);
        }
        onExploded.Invoke();
        yield return new WaitForSeconds(0.1f);
        gameObject.SetActive(false);
    }
}
