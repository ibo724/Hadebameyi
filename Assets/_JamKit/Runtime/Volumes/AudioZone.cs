using UnityEngine;

/// <summary>Fades a looping ambience in while the player is inside (room tone, rain on a roof, machine hum).</summary>
[AddComponentMenu("Hadebameyi/Hacim/Ses Bölgesi")]
public sealed class AudioZone : TriggerVolume
{
    [Tooltip("Döngülü ortam sesi (loop açık olmalı).")] public SoundCue ambience;
    [Min(0.05f)] public float fadeSeconds = 1.2f;

    private AudioSource source;
    private float baseVolume;
    protected override Color GizmoColor => new Color(0.6f, 0.4f, 1f, 0.2f);

    protected override void Awake()
    {
        base.Awake();
        filter = TriggerFilter.Player;
        once = false;
    }

    protected override void Update()
    {
        base.Update();
        bool playerInside = inside.Count > 0;
        if (playerInside && source == null && ambience != null)
        {
            source = AudioService.Play2D(ambience);
            if (source != null)
            {
                baseVolume = source.volume;
                source.volume = 0f;
            }
        }
        if (source == null) return;
        float target = playerInside ? baseVolume : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, baseVolume / fadeSeconds * Time.deltaTime);
        if (!playerInside && source.volume <= 0.001f)
        {
            source.Stop();
            source = null;
        }
    }
}
