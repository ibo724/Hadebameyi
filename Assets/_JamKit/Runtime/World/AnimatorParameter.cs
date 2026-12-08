using UnityEngine;

/// <summary>
/// Drives one Animator parameter from UnityEvents, without code: hook SetTrue / SetFalse / Toggle /
/// Fire to a switch, trigger, button or signal. Made for the AssetPack moving props (laser door "Acik",
/// barrier "Acik", chest "Acik", lift "Yukari", turret "Ates").
/// </summary>
[AddComponentMenu("Hadebameyi/Dünya/Animatör Parametresi")]
public sealed class AnimatorParameter : MonoBehaviour
{
    [Tooltip("Boşsa bu nesnede ya da altındaki ilk Animator.")] public Animator animator;
    [Tooltip("Parametre adı (ör. Acik, Yukari, Ates).")] public string parameter = "Acik";
    [Tooltip("Başlangıç değeri (bool parametreler için).")] public bool startValue;
    [Tooltip("Açılınca / kapanınca çalan ses (isteğe bağlı).")] public SoundCue onSound, offSound;
    [Tooltip("Değer doğruyken kapanan çarpıştırıcılar (ör. lazer kapı açılınca geçilebilsin).")] public Collider[] blockWhileFalse = new Collider[0];

    public bool Value { get; private set; }

    private Animator Target => animator != null ? animator : (animator = GetComponentInChildren<Animator>());

    private void Start() => Set(startValue, false);

    public void SetTrue() => Set(true, true);
    public void SetFalse() => Set(false, true);
    public void Toggle() => Set(!Value, true);

    /// <summary>True for a moment, then false: a pressed button that springs back.</summary>
    public void Pulse()
    {
        Set(true, true);
        CancelInvoke(nameof(Release));
        Invoke(nameof(Release), 0.25f);
    }

    private void Release() => Set(false, false);

    /// <summary>For trigger parameters (Fire, Taunt...).</summary>
    public void Fire()
    {
        if (Target != null) Target.SetTrigger(parameter);
        AudioService.Play(onSound, transform.position);
    }

    public void SetFloat(float value)
    {
        if (Target != null) Target.SetFloat(parameter, value);
    }

    private void Set(bool value, bool withSound)
    {
        Value = value;
        if (Target != null) Target.SetBool(parameter, value);
        foreach (Collider c in blockWhileFalse) if (c != null) c.enabled = !value;
        if (withSound) AudioService.Play(value ? onSound : offSound, transform.position);
    }
}
