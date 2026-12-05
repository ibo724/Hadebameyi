using UnityEngine;
using UnityEngine.Events;

public enum LogicMode
{
    [InspectorName("VE: hepsi açık")] And,
    [InspectorName("VEYA: en az biri açık")] Or,
    [InspectorName("TEK: yalnız biri açık")] Xor
}

/// <summary>
/// Combines on/off inputs ("both levers up AND the plate pressed"). Call InputOn(i) / InputOff(i)
/// from other objects' events; onTrue/onFalse fire when the result changes.
/// </summary>
[AddComponentMenu("Hadebameyi/Akış/Mantık Kapısı")]
public sealed class LogicGate : MonoBehaviour
{
    public LogicMode mode = LogicMode.And;
    [Range(1, 8)] public int inputCount = 2;
    [Tooltip("Sonuç bir kez doğru olunca kilitlensin.")] public bool latch;
    public UnityEvent onTrue = new UnityEvent();
    public UnityEvent onFalse = new UnityEvent();

    public bool Result { get; private set; }
    private bool[] inputs;

    private bool[] Inputs => inputs != null && inputs.Length == inputCount ? inputs : (inputs = new bool[inputCount]);

    public void InputOn(int index) => SetInput(index, true);
    public void InputOff(int index) => SetInput(index, false);

    public void SetInput(int index, bool value)
    {
        if (index < 0 || index >= Inputs.Length || (latch && Result)) return;
        Inputs[index] = value;
        bool next = Evaluate(mode, Inputs);
        if (next == Result) return;
        Result = next;
        if (next) onTrue.Invoke();
        else onFalse.Invoke();
    }

    public static bool Evaluate(LogicMode mode, bool[] values)
    {
        int on = 0;
        foreach (bool v in values) if (v) on++;
        switch (mode)
        {
            case LogicMode.And: return on == values.Length;
            case LogicMode.Or: return on > 0;
            default: return on == 1;
        }
    }
}
