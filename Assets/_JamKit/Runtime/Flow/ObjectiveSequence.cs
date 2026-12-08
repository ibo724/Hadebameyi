using System;
using UnityEngine;
using UnityEngine.Events;

public enum ObjectiveKind
{
    [InspectorName("Sinyal bekle")] Signal,
    [InspectorName("Nesneyi kullan")] Interact,
    [InspectorName("Eşya topla (N tane)")] Collect,
    [InspectorName("Alana ulaş")] ReachArea,
    [InspectorName("Hedefleri yok et")] Destroy,
    [InspectorName("Süre boyunca dayan")] Survive,
    [InspectorName("Elle (CompleteCurrent çağrılır)")] Manual
}

/// <summary>
/// The level's goals in order. Shows the current one on the HUD (with a marker), completes it
/// when its condition is met and moves on; the last one can win the run.
/// </summary>
[AddComponentMenu("Hadebameyi/Akış/Görev Zinciri")]
public sealed class ObjectiveSequence : MonoBehaviour
{
    [Serializable]
    public sealed class Step
    {
        [Tooltip("HUD'da görünen hedef. Süreli adımda {0} kalan saniyeyi, toplama adımında eldeki sayıyı gösterir.")] public string text = "Hedefe ulaş";
        public ObjectiveKind kind = ObjectiveKind.ReachArea;
        public GameSignal signal;
        public Interactable interactable;
        public ItemDefinition item;
        [Min(1)] public int count = 1;
        public TriggerVolume area;
        public Health[] targets = new Health[0];
        [Min(0f)] public float seconds = 30f;
        [Tooltip("HUD'daki hedef işareti (boşsa yok).")] public Transform marker;
        public UnityEvent onComplete = new UnityEvent();
    }

    public Step[] steps = new Step[0];
    [Tooltip("Son adım bitince oyun kazanılsın.")] public bool winWhenDone = true;
    public string winReason = "Görev tamamlandı";
    public SoundCue stepSound;
    public UnityEvent onAllComplete = new UnityEvent();

    public int CurrentIndex { get; private set; } = -1;
    public Step Current => CurrentIndex >= 0 && CurrentIndex < steps.Length ? steps[CurrentIndex] : null;

    private float timer, nextRetarget;
    private bool started;
    private int shownCount = -1;
    private Transform liveMarker;

    private void OnEnable() => GameLoop.StateChanged += OnState;
    private void OnDisable() { GameLoop.StateChanged -= OnState; Unhook(Current); }

    private void Start()
    {
        if (GameLoop.Current == null || GameLoop.Current.IsRunning) Begin();
    }

    private void OnState(RunState previous, RunState next)
    {
        if (next == RunState.Running && !started) Begin();
    }

    private void Begin()
    {
        if (started) return;
        started = true;
        Activate(0);
    }

    private void Update()
    {
        Step step = Current;
        if (step == null) return;
        switch (step.kind)
        {
            case ObjectiveKind.Collect:
                if (PlayerInventory.Current != null && PlayerInventory.Current.Has(step.item, step.count))
                {
                    CompleteCurrent();
                    break;
                }
                // "{0} / 3" in the text shows how many are in hand.
                int have = PlayerInventory.Current != null ? PlayerInventory.Current.Count(step.item) : 0;
                if (have != shownCount && step.text.Contains("{0}"))
                {
                    shownCount = have;
                    HudController.SetObjective(string.Format(step.text, have));
                }
                // The marked item was taken: point at the nearest one still lying around.
                if (step.marker != null && Time.time >= nextRetarget && (liveMarker == null || !liveMarker.gameObject.activeInHierarchy))
                {
                    nextRetarget = Time.time + 0.4f;
                    liveMarker = NearestPickup(step.item);
                    HudController.SetObjectiveMarker(liveMarker);
                }
                break;
            case ObjectiveKind.Destroy:
                if (AllDown(step.targets)) CompleteCurrent();
                break;
            case ObjectiveKind.Survive:
                timer -= Time.deltaTime;
                HudController.SetObjective(string.Format(step.text, Mathf.CeilToInt(Mathf.Max(0f, timer))));
                if (timer <= 0f) CompleteCurrent();
                break;
        }
    }

    /// <summary>Finishes the current step (for Manual steps or from any UnityEvent).</summary>
    public void CompleteCurrent()
    {
        Step step = Current;
        if (step == null) return;
        Unhook(step);
        step.onComplete.Invoke();
        if (stepSound != null) AudioService.Play2D(stepSound);
        Activate(CurrentIndex + 1);
    }

    private void Activate(int index)
    {
        CurrentIndex = index;
        Step step = Current;
        if (step == null)
        {
            HudController.SetObjective("");
            HudController.SetObjectiveMarker(null);
            onAllComplete.Invoke();
            if (winWhenDone && GameLoop.Current != null) GameLoop.Current.Win(winReason);
            return;
        }
        timer = step.seconds;
        shownCount = -1;
        liveMarker = step.marker;
        HudController.SetObjective(step.kind == ObjectiveKind.Survive || step.kind == ObjectiveKind.Collect ? string.Format(step.text, step.kind == ObjectiveKind.Survive ? Mathf.CeilToInt(timer) : 0) : step.text);
        HudController.SetObjectiveMarker(step.marker != null ? step.marker
            : step.area != null ? step.area.transform
            : step.interactable != null ? step.interactable.transform : null);
        if (index > 0) HudController.Toast("Yeni hedef: " + StripFormat(step.text), 2f);
        Hook(step);
    }

    private void Hook(Step step)
    {
        switch (step.kind)
        {
            case ObjectiveKind.Signal when step.signal != null: step.signal.Raised += CompleteCurrent; break;
            case ObjectiveKind.Interact when step.interactable != null: step.interactable.onInteract.AddListener(CompleteCurrent); break;
            case ObjectiveKind.ReachArea when step.area != null: step.area.Entered += OnAreaEntered; break;
        }
    }

    private void Unhook(Step step)
    {
        if (step == null) return;
        if (step.signal != null) step.signal.Raised -= CompleteCurrent;
        if (step.interactable != null) step.interactable.onInteract.RemoveListener(CompleteCurrent);
        if (step.area != null) step.area.Entered -= OnAreaEntered;
    }

    private void OnAreaEntered(GameObject who)
    {
        if (who.GetComponent<PlayerMotor>() != null) CompleteCurrent();
    }

    public static bool AllDown(Health[] targets)
    {
        if (targets == null || targets.Length == 0) return false;
        foreach (Health h in targets)
            if (h != null && h.Alive && h.gameObject.activeInHierarchy) return false;
        return true;
    }

    private static string StripFormat(string text) => text.Replace("{0}", "").Trim();

    private Transform NearestPickup(ItemDefinition item)
    {
        Transform best = null;
        float bestDistance = float.MaxValue;
        Vector3 from = PlayerMotor.Current != null ? PlayerMotor.Current.transform.position : transform.position;
        foreach (Pickup p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
        {
            if (p.kind != PickupKind.Item || p.item != item) continue;
            float d = (p.transform.position - from).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = p.transform; }
        }
        return best;
    }
}
