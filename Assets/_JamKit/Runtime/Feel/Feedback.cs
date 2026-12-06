using System.Collections;
using UnityEngine;

/// <summary>
/// One component that answers a game event: shake, hit-stop, flash, punch scale, FOV kick,
/// sound and an effect prefab. Call Play() from any UnityEvent (or PlayAt from code).
/// </summary>
[AddComponentMenu("Hadebameyi/His/Geri Bildirim")]
public sealed class Feedback : MonoBehaviour
{
    [Header("Kamera")]
    [Range(0f, 1f), Tooltip("Sarsıntı (0 = yok, 1 = çok güçlü).")] public float shake;
    [Range(-20f, 20f), Tooltip("Görüş açısı vuruşu (derece). Eksi = yakınlaştırma.")] public float fovKick;
    [Range(0.05f, 1f)] public float fovKickDuration = 0.25f;

    [Header("Zaman")]
    [Range(0f, 0.3f), Tooltip("Hit-stop süresi (sn). Büyük vuruşlarda 0,05–0,08.")] public float hitStop;

    [Header("Ekran flaşı")]
    public Color flashColor = new Color(1f, 1f, 1f, 0f);
    [Range(0.05f, 1f)] public float flashDuration = 0.2f;

    [Header("Ölçek vuruşu")]
    [Tooltip("Boşsa bu nesne.")] public Transform punchTarget;
    [Range(0f, 1f), Tooltip("0,25 = %25 büyüyüp geri döner.")] public float punchScale;
    [Range(0.05f, 1f)] public float punchDuration = 0.18f;

    [Header("Ses ve efekt")]
    public SoundCue sound;
    [Tooltip("Kitin hazır efektlerinden biri.")] public VfxKind vfx = VfxKind.None;
    [Tooltip("Havuzdan çıkarılacak efekt prefab'ı (parçacık).")] public GameObject effect;
    [Min(0f)] public float effectLifetime = 2f;

    private Vector3 baseScale;
    private bool hasBaseScale;
    private Coroutine punchRoutine;
    private readonly object fovOwner = new object();

    public void Play() => PlayAt(transform.position);

    public void PlayAt(Vector3 position)
    {
        if (shake > 0f) CameraShake.Add(shake);
        if (hitStop > 0f) HitStop.Do(hitStop);
        if (flashColor.a > 0f) ScreenFlash.Flash(flashColor, flashDuration);
        if (sound != null) AudioService.Play(sound, position);
        if (effect != null) Pool.Spawn(effect, position, transform.rotation, effectLifetime);
        if (vfx != VfxKind.None) Vfx.Play(vfx, position, Vector3.up);
        if (punchScale > 0f && isActiveAndEnabled)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(Punch());
        }
        if (!Mathf.Approximately(fovKick, 0f) && PlayerMotor.Current != null && isActiveAndEnabled)
            StartCoroutine(FovKick(PlayerMotor.Current));
    }

    private IEnumerator Punch()
    {
        Transform target = punchTarget != null ? punchTarget : transform;
        if (!hasBaseScale)
        {
            baseScale = target.localScale;
            hasBaseScale = true;
        }
        yield return Ease.Tween(punchDuration, t =>
        {
            float bump = Mathf.Sin(t * Mathf.PI);
            target.localScale = baseScale * (1f + punchScale * bump);
        }, Ease.Linear);
        target.localScale = baseScale;
        punchRoutine = null;
    }

    private IEnumerator FovKick(PlayerMotor player)
    {
        yield return Ease.Tween(fovKickDuration, t => player.SetFovOffset(fovOwner, fovKick * (1f - t)));
        player.ClearFovOffset(fovOwner);
    }
}
