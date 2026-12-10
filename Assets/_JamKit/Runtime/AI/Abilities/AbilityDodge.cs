using UnityEngine;

/// <summary>
/// Combat roll: when the player holds the crosshair on it, it throws itself sideways out of the line
/// of fire (a crouched burst of speed), then shoots back. The roll has a cooldown, so the answer is
/// to make it waste the roll (aim, wait, fire right after) or to snap-aim and fire at once.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Yuvarlanma")]
public sealed class AbilityDodge : EnemyAbility
{
    [DisplayLabel("Nişan süresi")] [Min(0f), Tooltip("Oyuncu bu kadar süre nişan tutunca yuvarlanır (sn).")]
    public float aimedSeconds = 0.3f;
    [DisplayLabel("Mesafe")] [Min(0.5f), Tooltip("Yuvarlanma mesafesi (m).")] public float distance = 3.2f;
    [DisplayLabel("Süre")] [Min(0.1f), Tooltip("Yuvarlanma süresi (sn).")] public float duration = 0.35f;
    [DisplayLabel("Olasılık")] [Range(0f, 1f), Tooltip("Her nişan alınışta yuvarlanma olasılığı.")] public float chance = 0.85f;
    [DisplayLabel("Siperdeyken de")] [Tooltip("Siperdeyken de yuvarlanır (kapalıysa yalnız açıktayken).")] public bool fromCover;
    [DisplayLabel("Haykırış")] public string bark = "Nişan aldı!";

    private Vector3 direction;
    private float length;
    private bool rolledForThisAim;

    public override string Label => "Yuvarlanma";
    public override float BodyCrouch => 0.6f;

    private void Reset() => cooldown = 3.5f;

    private void Update()
    {
        if (Brain == null || Brain.State != EnemyState.Combat) return;
        if (Brain.AimedAtSeconds <= 0f)
        {
            rolledForThisAim = false;
            return;
        }
        if (rolledForThisAim || !Ready || Brain.AimedAtSeconds < aimedSeconds || !Brain.SeesPlayer) return;
        if (!fromCover && Brain.InCover) return;
        rolledForThisAim = true; // one roll of the dice per aim
        if (Random.value <= chance) TryActivate();
    }

    protected override bool OnBegin()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player == null) return false;
        // Sideways to the player's line of fire, toward the side with more room.
        Vector3 side = Vector3.Cross(Vector3.up, AbilityMotion.Flat(transform.position - player.transform.position)).normalized;
        float left = AbilityMotion.ClearRun(transform.position, side, distance);
        float right = AbilityMotion.ClearRun(transform.position, -side, distance);
        bool goLeft = Mathf.Abs(left - right) < 0.5f ? Random.value < 0.5f : left > right;
        direction = goLeft ? side : -side;
        length = Mathf.Max(left, right);
        if (length < 1.2f) return false;
        Brain.ReleaseCover();
        Brain.Stop();
        Brain.Shout(bark, false);
        Vfx.Play(VfxKind.Dust, transform.position + Vector3.up * 0.15f, -direction, 1.4f);
        return true;
    }

    protected override bool OnTick()
    {
        PlayerMotor player = Brain.CurrentTarget;
        if (player != null) Brain.Face(player.transform.position, 900f);
        AbilityMotion.Step(Brain, direction, length / duration * Time.deltaTime);
        return Elapsed < duration;
    }

    protected override void OnEnd(bool interrupted) => Brain.DelayAttack(0.1f);
}
