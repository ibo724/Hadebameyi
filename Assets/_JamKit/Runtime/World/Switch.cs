using UnityEngine;
using UnityEngine.Events;

/// <summary>Lever or button with on/off state. Rotates or pushes its handle; raises events and an optional signal.</summary>
[DisallowMultipleComponent]
[AddComponentMenu("Hadebameyi/Dünya/Şalter")]
public sealed class Switch : MonoBehaviour, IInteractable
{
    public string onPrompt = "Şalteri kaldır";
    public string offPrompt = "Şalteri indir";
    [Tooltip("Açık mı başlasın.")] public bool startOn;
    [Tooltip("Bir kez açılınca geri kapanmaz (tek yönlü düğme).")] public bool oneWay;
    [Tooltip("Açıldıktan bu kadar saniye sonra kendiliğinden kapanır (0 = kapanmaz). Basmalı düğme için.")] public float autoReset;
    public bool locked;
    public string lockedPrompt = "Çalışmıyor";

    [Header("Görsel")]
    [Tooltip("Dönecek ya da itilecek parça.")] public Transform handle;
    public Vector3 onRotation = new Vector3(-40f, 0f, 0f);
    public Vector3 offRotation = new Vector3(40f, 0f, 0f);
    public Vector3 onOffset;

    [Header("Ses ve olaylar")]
    public SoundCue sound;
    public GameSignal raiseWhenOn;
    public UnityEvent onTurnedOn = new UnityEvent();
    public UnityEvent onTurnedOff = new UnityEvent();

    public bool IsOn { get; private set; }
    public float HoldSeconds => 0f;
    private Vector3 handleHome;
    private float resetAt = -1f;

    private void Awake()
    {
        if (handle != null) handleHome = handle.localPosition;
        IsOn = startOn;
        ApplyVisual();
    }

    private void Update()
    {
        if (resetAt > 0f && Time.time >= resetAt)
        {
            resetAt = -1f;
            Set(false);
        }
    }

    public void Set(bool on)
    {
        if (on == IsOn || (oneWay && IsOn)) return;
        IsOn = on;
        ApplyVisual();
        if (sound != null) AudioService.Play(sound, transform.position);
        if (on)
        {
            onTurnedOn.Invoke();
            if (raiseWhenOn != null) raiseWhenOn.Raise();
            if (autoReset > 0f) resetAt = Time.time + autoReset;
        }
        else
        {
            onTurnedOff.Invoke();
        }
    }

    public void TurnOn() => Set(true);
    public void TurnOff() => Set(false);
    public void Flip() => Set(!IsOn);
    public void Unlock() => locked = false;
    public void Lock() => locked = true;

    private void ApplyVisual()
    {
        if (handle == null) return;
        handle.localRotation = Quaternion.Euler(IsOn ? onRotation : offRotation);
        handle.localPosition = handleHome + (IsOn ? onOffset : Vector3.zero);
    }

    public string GetPrompt(Interactor who)
    {
        if (oneWay && IsOn) return "";
        if (locked) return lockedPrompt;
        return IsOn ? offPrompt : onPrompt;
    }

    public bool CanInteract(Interactor who) => !locked && !(oneWay && IsOn) && resetAt < 0f;
    public void Interact(Interactor who) => Flip();
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }
}
