using UnityEngine;

public enum AlarmMotion
{
    [InspectorName("Döner (çakar)")] Rotate,
    [InspectorName("Nabız")] Pulse,
    [InspectorName("Yanıp sönme")] Blink
}

/// <summary>
/// Warning light: a rotating beacon, a pulse or a blink in the palette's danger colour, with an
/// optional looping siren. Off until Activate() (wire it to a trigger, an alarm signal or the
/// enemies' alert); Deactivate() stops it. Can also raise the music to combat while active.
/// </summary>
[AddComponentMenu("Hadebameyi/Işık/Alarm Işığı")]
public sealed class AlarmLight : MonoBehaviour
{
    public AlarmMotion motion = AlarmMotion.Rotate;
    [Tooltip("Başta açık.")] public bool activeOnStart;
    [Tooltip("Boşsa paletin Tehlike rengi.")] public Color color = new Color(0f, 0f, 0f, 0f);
    [Min(0.1f)] public float intensity = 12f;
    [Min(1f)] public float range = 12f;
    [Min(0.05f), Tooltip("Tur ya da yanıp sönme hızı (saniyede).")] public float speed = 1.2f;
    [Tooltip("Döngülü siren sesi.")] public SoundCue siren;
    [Tooltip("Açıkken müziği çatışma düzeyinde tut.")] public bool raiseMusic;

    public bool Active { get; private set; }

    private Light beam;
    private AudioSource sirenSource;
    private float startedAt;

    private void Awake()
    {
        var go = new GameObject("Alarm_Isigi");
        go.transform.SetParent(transform, false);
        beam = go.AddComponent<Light>();
        beam.type = motion == AlarmMotion.Rotate ? LightType.Spot : LightType.Point;
        beam.spotAngle = 50f;
        beam.range = range;
        beam.shadows = LightShadows.None;
        Color c = color;
        if (c.a <= 0f)
        {
            Palette p = Palette.Active;
            c = p != null && p.Has("Tehlike") ? p.Get("Tehlike") : new Color(0.9f, 0.2f, 0.15f);
        }
        beam.color = c;
        beam.enabled = false;
    }

    private void Start()
    {
        if (activeOnStart) Activate();
    }

    public void Activate()
    {
        if (Active) return;
        Active = true;
        startedAt = Time.time;
        if (siren != null) sirenSource = AudioService.Play(siren, transform.position, transform);
    }

    public void Deactivate()
    {
        if (!Active) return;
        Active = false;
        beam.enabled = false;
        if (sirenSource != null) sirenSource.Stop();
        sirenSource = null;
    }

    public void Toggle()
    {
        if (Active) Deactivate();
        else Activate();
    }

    private void Update()
    {
        if (!Active) return;
        float t = (Time.time - startedAt) * speed;
        beam.enabled = true;
        switch (motion)
        {
            case AlarmMotion.Rotate:
                beam.transform.localRotation = Quaternion.Euler(10f, t * 360f, 0f);
                beam.intensity = intensity;
                break;
            case AlarmMotion.Pulse:
                beam.intensity = intensity * (0.15f + 0.85f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f)));
                break;
            default:
                beam.intensity = Mathf.Repeat(t, 1f) < 0.5f ? intensity : 0f;
                break;
        }
        if (raiseMusic && MusicDirector.Current != null) MusicDirector.Current.Hold(2, 0.5f);
    }

    private void OnDisable() => Deactivate();
}
