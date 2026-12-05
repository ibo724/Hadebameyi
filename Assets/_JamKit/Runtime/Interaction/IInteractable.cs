/// <summary>Something the player can look at and use with the Interact key.</summary>
public interface IInteractable
{
    /// <summary>Prompt shown on the HUD ("Kapıyı aç"). Empty means: not interactable right now, show nothing.</summary>
    string GetPrompt(Interactor who);
    /// <summary>False shows the prompt as unavailable (e.g. locked) and pressing does nothing but deny.</summary>
    bool CanInteract(Interactor who);
    /// <summary>0 = press once; otherwise the key must be held this many seconds.</summary>
    float HoldSeconds { get; }
    void Interact(Interactor who);
    /// <summary>Called when the player presses on an interactable that refuses (locked door sound).</summary>
    void Deny(Interactor who);
    void SetFocused(bool focused);
}
