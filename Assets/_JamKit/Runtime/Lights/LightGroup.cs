using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Switches a set of lights together: on, off, a short flicker, or a blackout where each light
/// flickers and dies one after another (by default from the far end towards the player). Wire
/// Blackout to a trigger volume for the classic "lights go out down the corridor" moment.
/// </summary>
[AddComponentMenu("Hadebameyi/Işık/Işık Grubu")]
public sealed class LightGroup : MonoBehaviour
{
    [Tooltip("Boşsa bu nesnenin altındaki bütün ışıklar.")] public Light[] lights = new Light[0];
    [Tooltip("Işıklarla birlikte açılıp kapanan nesneler (lamba parıltısı, ekran).")] public GameObject[] litOnly = new GameObject[0];
    [Tooltip("Başta kapalı.")] public bool startOff;
    [Min(0f), Tooltip("Karartmada ışıklar arası gecikme (sn).")] public float cascade = 0.3f;
    [Min(0f), Tooltip("Her ışık sönmeden önce bu kadar titrer (sn).")] public float flickerBeforeOff = 0.6f;
    [Tooltip("Karartma en uzaktaki ışıktan oyuncuya doğru ilerler.")] public bool towardPlayer = true;
    [Tooltip("Her ışık sönünce, ışığın yerinde çalar.")] public SoundCue offSound;
    public SoundCue onSound;
    public UnityEvent onTurnedOff = new UnityEvent();
    public UnityEvent onTurnedOn = new UnityEvent();

    public bool IsOn { get; private set; } = true;

    private enum Running { None, Blackout, Flicker }
    private Running running;

    private void Awake()
    {
        if (lights == null || lights.Length == 0)
        {
            // Alarm beacons make their own beams at runtime; those are not lamps of this group.
            var found = new List<Light>();
            foreach (Light l in GetComponentsInChildren<Light>(true))
                if (l.GetComponentInParent<AlarmLight>() == null && l.GetComponentInParent<Flashlight>() == null) found.Add(l);
            lights = found.ToArray();
        }
        if (startOff) Apply(false);
    }

    private void OnDisable()
    {
        // Coroutines die with the object: land on the state the effect was heading to.
        if (running == Running.Blackout)
        {
            Apply(false);
            onTurnedOff.Invoke();
        }
        else if (running == Running.Flicker)
        {
            Apply(true);
        }
        running = Running.None;
    }

    public void TurnOn()
    {
        StopAllCoroutines();
        running = Running.None;
        Apply(true);
        AudioService.Play(onSound, transform.position);
        onTurnedOn.Invoke();
    }

    public void TurnOff()
    {
        StopAllCoroutines();
        running = Running.None;
        Apply(false);
        onTurnedOff.Invoke();
    }

    public void Toggle()
    {
        if (IsOn) TurnOff();
        else TurnOn();
    }

    /// <summary>Each light flickers and goes out, one after another.</summary>
    public void Blackout()
    {
        if (!IsOn || !isActiveAndEnabled) return;
        StopAllCoroutines();
        running = Running.Blackout;
        StartCoroutine(BlackoutRoutine());
    }

    /// <summary>All lights stutter for a while, then come back.</summary>
    public void Flicker(float seconds)
    {
        if (!IsOn || !isActiveAndEnabled) return;
        StopAllCoroutines();
        running = Running.Flicker;
        StartCoroutine(FlickerRoutine(seconds));
    }

    private IEnumerator BlackoutRoutine()
    {
        IsOn = false;
        var order = new List<Light>(lights);
        PlayerMotor player = PlayerMotor.Current;
        if (towardPlayer && player != null)
        {
            Vector3 p = player.transform.position;
            order.Sort((a, b) => Distance(b, p).CompareTo(Distance(a, p)));
        }
        for (int i = 0; i < order.Count; i++)
        {
            StartCoroutine(DieRoutine(order[i]));
            if (cascade > 0f) yield return new WaitForSeconds(cascade);
        }
        yield return new WaitForSeconds(flickerBeforeOff);
        SetLitObjects(false);
        running = Running.None;
        onTurnedOff.Invoke();
    }

    private IEnumerator DieRoutine(Light light)
    {
        if (light == null) yield break;
        float end = Time.time + flickerBeforeOff;
        while (Time.time < end)
        {
            light.enabled = Random.value > 0.45f;
            yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
        }
        light.enabled = false;
        AudioService.Play(offSound, light.transform.position);
    }

    private IEnumerator FlickerRoutine(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end)
        {
            bool lit = Random.value > 0.4f;
            foreach (Light l in lights) if (l != null) l.enabled = lit;
            SetLitObjects(lit);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
        }
        running = Running.None;
        Apply(true);
    }

    private void Apply(bool on)
    {
        IsOn = on;
        foreach (Light l in lights) if (l != null) l.enabled = on;
        SetLitObjects(on);
    }

    private void SetLitObjects(bool on)
    {
        foreach (GameObject go in litOnly) if (go != null) go.SetActive(on);
    }

    private static float Distance(Light l, Vector3 p) => l != null ? (l.transform.position - p).sqrMagnitude : 0f;
}
