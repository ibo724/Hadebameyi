using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Combination lock made of digit dials. Each dial is a child with a CodeDial component that the
/// player turns with E. When all dials show the code, onSolved runs once.
/// </summary>
[AddComponentMenu("Hadebameyi/Dünya/Şifreli Kilit")]
public sealed class CodeLock : MonoBehaviour
{
    [Tooltip("Doğru şifre, kadran sırasıyla (örnek: 4721).")] public string code = "1234";
    public SoundCue solvedSound;
    public UnityEvent onSolved = new UnityEvent();

    public bool Solved { get; private set; }
    private CodeDial[] dials;

    private void Awake()
    {
        dials = GetComponentsInChildren<CodeDial>();
        for (int i = 0; i < dials.Length; i++) dials[i].Setup(this, i);
    }

    public void Check()
    {
        if (Solved || !Matches(Current(), code)) return;
        Solved = true;
        if (solvedSound != null) AudioService.Play(solvedSound, transform.position);
        onSolved.Invoke();
    }

    public string Current()
    {
        var chars = new char[dials.Length];
        for (int i = 0; i < dials.Length; i++) chars[i] = (char)('0' + dials[i].Value);
        return new string(chars);
    }

    public static bool Matches(string current, string code) => !string.IsNullOrEmpty(code) && current == code.Trim();
}
