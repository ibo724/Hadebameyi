using UnityEngine;

/// <summary>The shared tactic weights in Resources.</summary>
[CreateAssetMenu(fileName = "JamKitTactics", menuName = "Hadebameyi/Taktik Profili")]
public sealed class TacticsProfile : ScriptableObject
{
    public const string ResourcePath = "JamKitTactics";
    public TacticWeights weights = new TacticWeights();

    private static TacticsProfile active;

    public static TacticWeights Active
    {
        get
        {
            if (active == null) active = Resources.Load<TacticsProfile>(ResourcePath);
            return active != null && active.weights != null ? active.weights : EnemyTactics.Defaults;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active = null;
}
