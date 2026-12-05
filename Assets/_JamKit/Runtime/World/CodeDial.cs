using UnityEngine;

/// <summary>One digit of a CodeLock. E turns it 0→9; the visual rotates 36° per step and a label shows the digit.</summary>
[AddComponentMenu("Hadebameyi/Dünya/Şifre Kadranı")]
public sealed class CodeDial : MonoBehaviour, IInteractable
{
    [Range(0, 9)] public int startValue;
    [Tooltip("Dönen parça (boşsa bu nesne).")] public Transform wheel;
    [Tooltip("Rakamı gösteren yazı (TextMesh ya da TMP).")] public Component label;
    public SoundCue clickSound;

    public int Value { get; private set; }
    public float HoldSeconds => 0f;
    private CodeLock owner;
    private int index;

    public void Setup(CodeLock lockOwner, int dialIndex)
    {
        owner = lockOwner;
        index = dialIndex;
        Value = startValue;
        Refresh();
    }

    public void Turn()
    {
        if (owner != null && owner.Solved) return;
        Value = (Value + 1) % 10;
        Refresh();
        if (clickSound != null) AudioService.Play(clickSound, transform.position);
        if (owner != null) owner.Check();
    }

    private void Refresh()
    {
        Transform w = wheel != null ? wheel : transform;
        w.localRotation = Quaternion.Euler(Value * 36f, 0f, 0f);
        if (label is TextMesh mesh) mesh.text = Value.ToString();
        else if (label is TMPro.TMP_Text tmp) tmp.text = Value.ToString();
    }

    public string GetPrompt(Interactor who) => owner != null && owner.Solved ? "" : $"Kadranı çevir ({index + 1}. hane: {Value})";
    public bool CanInteract(Interactor who) => owner == null || !owner.Solved;
    public void Interact(Interactor who) => Turn();
    public void Deny(Interactor who) { }
    public void SetFocused(bool focused) { }
}
