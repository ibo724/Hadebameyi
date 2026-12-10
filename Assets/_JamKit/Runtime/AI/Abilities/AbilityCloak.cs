using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Optical camouflage: once it knows about the player it vanishes; only two red eye glints and its
/// footsteps give it away. It shows itself a moment before it strikes (a shimmer and a hiss: the
/// tell), when it is hit, and while the player's flashlight is on it. The answer: listen, light it
/// up, and shoot when it appears.
/// </summary>
[AddComponentMenu("Hadebameyi/Yapay Zekâ/Yetenek: Görünmezlik")]
public sealed class AbilityCloak : EnemyAbility
{
    [DisplayLabel("Görünme mesafesi")] [Min(0f), Tooltip("Oyuncuya bu kadar yaklaşınca saldırmadan önce görünür (m).")] public float revealDistance = 3.4f;
    [DisplayLabel("Saldırı uyarısı")] [Min(0f), Tooltip("Görünüp saldırana kadar geçen süre (sn).")] public float strikeTell = 0.45f;
    [DisplayLabel("Vurulunca görünme")] [Min(0f), Tooltip("Vurulunca görünür kaldığı süre (sn).")] public float revealOnHit = 2.5f;
    [DisplayLabel("Yeniden gizlenme")] [Min(0f), Tooltip("Görünür olduktan sonra yeniden kaybolmadan önce en az süre (sn).")] public float recloakDelay = 1.5f;
    [DisplayLabel("Fener gösterir")] [Tooltip("Oyuncunun feneri üstündeyken görünür.")] public bool flashlightReveals = true;
    [DisplayLabel("Her zaman görünen")] [Tooltip("Gizliyken de görünen parçalar (göz parıltısı).")] public Renderer[] glints = new Renderer[0];
    [DisplayLabel("Görünme sesi")] public SoundCue revealSound;
    [DisplayLabel("Haykırış: saldırı")] public string barkStrike = "Arkandayım.";

    private readonly List<Renderer> hidden = new List<Renderer>();
    private Renderer label;
    private bool cloaked, closeTold;
    private float revealUntil, cloakFrom;

    public override string Label => "Görünmezlik";
    public override bool Passive => true;
    public bool Cloaked => cloaked;

    private void Start()
    {
        if (Brain == null) return;
        if (Brain.barkLabel != null) label = Brain.barkLabel.GetComponent<Renderer>();
        if (Brain.Health != null) Brain.Health.Damaged += OnHit;
    }

    private void OnDestroy()
    {
        if (Brain != null && Brain.Health != null) Brain.Health.Damaged -= OnHit;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        SetCloaked(false);
    }

    private void OnHit(DamageInfo info) => Reveal(revealOnHit);

    private void Reveal(float seconds)
    {
        revealUntil = Mathf.Max(revealUntil, Time.time + seconds);
        cloakFrom = Mathf.Max(cloakFrom, revealUntil + recloakDelay);
    }

    private void Update()
    {
        if (Brain == null) return;
        EnemyState state = Brain.State;
        if (state == EnemyState.Dead || Brain.dormant || state == EnemyState.Patrol)
        {
            SetCloaked(false); // on patrol it can be spotted first: it vanishes the moment it notices you
            return;
        }
        PlayerMotor player = Brain.CurrentTarget;
        if (flashlightReveals && Brain.IsLitByFlashlight()) Reveal(0.6f);
        if (state == EnemyState.Combat && player != null)
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance <= revealDistance && !closeTold)
            {
                // About to strike: show itself first, a fair moment to react.
                closeTold = true;
                Reveal(strikeTell + 1f);
                Brain.DelayAttack(strikeTell);
                Brain.FlashBody(0.6f);
                AudioService.Play(revealSound, transform.position + Vector3.up);
                Brain.Bark(barkStrike, 0f);
            }
            else if (distance > revealDistance + 2f) closeTold = false;
        }
        bool want = Time.time >= revealUntil && Time.time >= cloakFrom;
        if (want && !cloaked) AudioService.Play(revealSound, transform.position + Vector3.up);
        SetCloaked(want);
    }

    private void LateUpdate()
    {
        if (label != null && cloaked) label.enabled = false; // a shout must not show where it is
        else if (label != null) label.enabled = true;
    }

    private void SetCloaked(bool on)
    {
        if (on == cloaked) return;
        cloaked = on;
        if (on)
        {
            hidden.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled || r is LineRenderer || r == label || System.Array.IndexOf(glints, r) >= 0) continue;
                r.enabled = false;
                hidden.Add(r);
            }
        }
        else
        {
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
        }
        foreach (Renderer g in glints) if (g != null) g.enabled = true;
    }
}
