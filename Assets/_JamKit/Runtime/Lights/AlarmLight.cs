using UnityEngine;

public enum AlarmMotion
{
    [InspectorName("Döner (çakar)")] Rotate,
    [InspectorName("Nabız")] Pulse,
    [InspectorName("Yanıp sönme")] Blink
}

/// <summary>
/// Warning light: a rotating beacon (two opposite beams and a glow), a pulse or a blink in the
/// palette's danger colour, with an optional looping siren. Off until Activate() (wire it to a
/// trigger, an alarm signal or the enemies' alert); Deactivate() stops it. Can also keep the music
/// at combat level while active. Disabling the object pauses it; enabling resumes.
/// </summary>
[AddComponentMenu("Hadebameyi/Işık/Alarm Işığı")]
public sealed class AlarmLight : MonoBehaviour
{
    public AlarmMotion motion = AlarmMotion.Rotate;
    [Tooltip("Başta açık.")] public bool activeOnStart;
    [Tooltip("Boşsa paletin Tehlike rengi.")] public Color color = new Color(0f, 0f, 0f, 0f);
    [Min(0.1f)] public float intensity = 25f;
    [Min(1f)] public float range = 12f;
    [Min(0.05f), Tooltip("Tur ya da yanıp sönme hızı (saniyede).")] public float speed = 1.2f;
    [Tooltip("Döngülü siren sesi.")] public SoundCue siren;
    [Tooltip("Açıkken müziği çatışma düzeyinde tut.")] public bool raiseMusic;

    public bool Active { get; private set; }

    private Light beam, beamBack, glow;
    private AudioSource sirenSource;
    private float startedAt;
    private bool resumeOnEnable;

    private void Awake()
    {
        Color c = color;
        if (c.a <= 0f)
        {
            Palette p = Palette.Active;
            c = p != null && p.Has("Tehlike") ? p.Get("Tehlike") : new Color(0.9f, 0.2f, 0.15f);
        }
        // All three are made up front so 'motion' can change at any time.
        beam = MakeLight("Alarm_Isigi", c, range);
        beamBack = MakeLight("Alarm_Isigi_Arka", c, range);
        glow = MakeLight("Alarm_Parilti", c, 2.5f);
        glow.type = LightType.Point;
    }

    private Light MakeLight(string name, Color c, float lightRange)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var l = go.AddComponent<Light>();
        l.spotAngle = 45f;
        l.innerSpotAngle = 20f;
        l.range = lightRange;
        l.shadows = LightShadows.None;
        l.color = c;
        l.enabled = false;
        return l;
    }

    private void Start()
    {
        if (activeOnStart) Activate();
    }

    private void OnEnable()
    {
        if (resumeOnEnable) Activate();
        resumeOnEnable = false;
    }

    private void OnDisable()
    {
        resumeOnEnable = Active;
        Deactivate();
    }

    public void Activate()
    {
        if (Active || !isActiveAndEnabled) return;
        Active = true;
        startedAt = Time.time;
        StartSiren();
    }

    public void Deactivate()
    {
        if (!Active) return;
        Active = false;
        if (beam != null) beam.enabled = false;
        if (beamBack != null) beamBack.enabled = false;
        if (glow != null) glow.enabled = false;
        // The source comes from AudioService's pool: stop it only if it is still playing our siren.
        if (sirenSource != null && siren != null && sirenSource.isPlaying && System.Array.IndexOf(siren.clips, sirenSource.clip) >= 0)
            sirenSource.Stop();
        sirenSource = null;
    }

    public void Toggle()
    {
        if (Active) Deactivate();
        else Activate();
    }

    private void StartSiren()
    {
        if (siren != null) sirenSource = AudioService.Play(siren, transform.position, transform);
    }

    private void Update()
    {
        if (!Active) return;
        // A full voice pool can refuse the siren; keep asking until it plays.
        if (siren != null && siren.HasClips && sirenSource == null) StartSiren();
        float t = (Time.time - startedAt) * speed;
        bool rotate = motion == AlarmMotion.Rotate;
        beam.type = rotate ? LightType.Spot : LightType.Point;
        beam.enabled = true;
        beamBack.enabled = rotate;
        glow.enabled = rotate;
        switch (motion)
        {
            case AlarmMotion.Rotate:
                beam.transform.localRotation = Quaternion.Euler(8f, t * 360f, 0f);
                beamBack.transform.localRotation = Quaternion.Euler(8f, t * 360f + 180f, 0f);
                beam.intensity = beamBack.intensity = intensity;
                glow.intensity = intensity * 0.15f;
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
}
