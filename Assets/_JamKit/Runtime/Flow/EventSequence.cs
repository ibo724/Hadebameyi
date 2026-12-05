using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Runs a list of steps with delays: "lights off → 1 s → alarm → 2 s → door opens". Call Play().</summary>
[AddComponentMenu("Hadebameyi/Akış/Olay Sırası")]
public sealed class EventSequence : MonoBehaviour
{
    [Serializable]
    public sealed class Step
    {
        public string note;
        [Min(0f), Tooltip("Bu adımdan önce beklenecek süre (sn).")] public float delay;
        public UnityEvent action = new UnityEvent();
    }

    [Tooltip("Etkinleşince kendiliğinden başlasın.")] public bool playOnStart;
    [Tooltip("Yalnız bir kez çalışsın.")] public bool once = true;
    public Step[] steps = new Step[0];

    private bool played;
    private Coroutine running;

    private void Start()
    {
        if (playOnStart) Play();
    }

    public void Play()
    {
        if (once && played) return;
        played = true;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    public void Stop()
    {
        if (running != null) StopCoroutine(running);
        running = null;
    }

    private IEnumerator Run()
    {
        foreach (Step step in steps)
        {
            if (step.delay > 0f) yield return new WaitForSeconds(step.delay);
            step.action.Invoke();
        }
        running = null;
    }
}
