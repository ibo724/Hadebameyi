using UnityEngine;

/// <summary>Plays a SoundCue from this object: on enable, or from a UnityEvent via Play().</summary>
[AddComponentMenu("Hadebameyi/Ses/Ses Kaynağı")]
public sealed class SoundEmitter : MonoBehaviour
{
    public SoundCue cue;
    [Tooltip("Etkinleşince çalsın (döngülü ortam sesleri için).")] public bool playOnEnable;
    [Tooltip("Ses bu nesneyi takip etsin.")] public bool follow = true;

    private AudioSource playing;

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    private void OnDisable()
    {
        if (playing != null && cue != null && cue.loop) playing.Stop();
        playing = null;
    }

    public void Play()
    {
        playing = AudioService.Play(cue, transform.position, follow ? transform : null);
    }

    public void Stop()
    {
        AudioService.Stop(playing);
        playing = null;
    }
}
