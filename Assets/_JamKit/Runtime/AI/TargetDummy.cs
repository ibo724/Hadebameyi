using System.Collections;
using UnityEngine;

/// <summary>Practice target: flashes when hit, falls when killed and stands up again after a delay.</summary>
[RequireComponent(typeof(Health))]
[AddComponentMenu("Hadebameyi/Savaş/Hedef Mankeni")]
public sealed class TargetDummy : MonoBehaviour
{
    [Min(0.5f)] public float standUpAfter = 2.5f;
    public Transform visual;
    private Health health;
    private static MaterialPropertyBlock blockStore;
    // Created on first use: Unity forbids creating it during type initialisation of a MonoBehaviour.
    private static MaterialPropertyBlock block => blockStore ?? (blockStore = new MaterialPropertyBlock());

    private void Awake()
    {
        health = GetComponent<Health>();
        if (visual == null) visual = transform;
    }

    private void OnEnable()
    {
        health.Damaged += OnHit;
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Damaged -= OnHit;
        health.Died -= OnDied;
    }

    private void OnHit(DamageInfo info) => StartCoroutine(Flash());

    private void OnDied(DamageInfo info) => StartCoroutine(FallAndRise());

    private IEnumerator Flash()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            foreach (Renderer r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetFloat("_FlashAmount", (1f - t) * 0.8f);
                r.SetPropertyBlock(block);
            }
            yield return null;
        }
    }

    private IEnumerator FallAndRise()
    {
        Quaternion up = visual.localRotation, down = up * Quaternion.Euler(-85f, 0f, 0f);
        yield return Ease.Tween(0.3f, t => visual.localRotation = Quaternion.Slerp(up, down, t), Ease.OutCubic, false);
        yield return new WaitForSeconds(standUpAfter);
        yield return Ease.Tween(0.4f, t => visual.localRotation = Quaternion.Slerp(down, up, t), Ease.OutBack, false);
        health.Restore();
    }
}
