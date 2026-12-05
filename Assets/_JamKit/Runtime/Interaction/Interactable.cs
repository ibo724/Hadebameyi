using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// General-purpose "use" target: button, lever, terminal, item. Wire what happens with the
/// UnityEvents. Put it on the object that has (or is above) the collider the player looks at.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Etkileşim/Etkileşimli Nesne")]
public sealed class Interactable : MonoBehaviour, IInteractable
{
    [Tooltip("Ekranda görünecek eylem: \"Düğmeye bas\", \"Al\", \"Oku\".")]
    public string prompt = "Kullan";
    [Tooltip("Kilitliyken görünecek yazı.")]
    public string lockedPrompt = "Kilitli";
    [Min(0f), Tooltip("0 = bir kez bas; değilse bu kadar saniye basılı tut.")]
    public float holdSeconds;
    [Tooltip("Kilitliyken kullanılamaz; Unlock() ile açılır.")]
    public bool locked;
    [Tooltip("Yalnız bir kez kullanılabilir; sonra istem görünmez.")]
    public bool singleUse;
    [Min(0f), Tooltip("İki kullanım arasındaki en kısa süre (sn).")]
    public float cooldown = 0.2f;

    public UnityEvent onInteract = new UnityEvent();
    [Tooltip("Kilitliyken basılınca.")]
    public UnityEvent onDenied = new UnityEvent();
    [Tooltip("Oyuncu bakmaya başlayınca / bakmayı bırakınca (ışık yakmak, çerçeve göstermek için).")]
    public UnityEvent onFocus = new UnityEvent();
    public UnityEvent onBlur = new UnityEvent();

    public bool Used { get; private set; }
    public float HoldSeconds => holdSeconds;
    private float lastUse = float.NegativeInfinity;

    public string GetPrompt(Interactor who)
    {
        if (!isActiveAndEnabled || (singleUse && Used)) return "";
        return locked ? lockedPrompt : prompt;
    }

    public bool CanInteract(Interactor who) => !locked && Time.time - lastUse >= cooldown && !(singleUse && Used);

    public void Interact(Interactor who)
    {
        if (!CanInteract(who)) return;
        Used = true;
        lastUse = Time.time;
        onInteract.Invoke();
    }

    public void Deny(Interactor who) => onDenied.Invoke();

    public void SetFocused(bool focused)
    {
        if (focused) onFocus.Invoke();
        else onBlur.Invoke();
    }

    public void Lock() => locked = true;
    public void Unlock() => locked = false;
    public void SetLocked(bool value) => locked = value;
    /// <summary>Makes a single-use object usable again.</summary>
    public void ResetUse() => Used = false;
}
