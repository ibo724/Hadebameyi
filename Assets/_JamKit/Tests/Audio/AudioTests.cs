using NUnit.Framework;
using UnityEngine;

public sealed class AudioTests
{
    [Test]
    public void PickClip_AvoidsRepeat()
    {
        var cue = ScriptableObject.CreateInstance<SoundCue>();
        var a = AudioClip.Create("a", 10, 1, 22050, false);
        var b = AudioClip.Create("b", 10, 1, 22050, false);
        cue.clips = new[] { a, b };
        AudioClip first = cue.PickClip(n => 0);
        AudioClip second = cue.PickClip(n => 0);
        Assert.AreNotEqual(first, second);
        Object.DestroyImmediate(cue);
    }

    [Test]
    public void Pitch_StaysInsideVariance()
    {
        var cue = ScriptableObject.CreateInstance<SoundCue>();
        cue.pitch = 1f;
        cue.pitchVariance = 0.1f;
        Assert.AreEqual(0.9f, cue.RandomPitch(0f), 1e-5f);
        Assert.AreEqual(1.1f, cue.RandomPitch(1f), 1e-5f);
        Object.DestroyImmediate(cue);
    }

    [Test]
    public void Decibels()
    {
        Assert.AreEqual(0f, AudioService.LinearToDecibel(1f), 1e-4f);
        Assert.AreEqual(-80f, AudioService.LinearToDecibel(0f));
        Assert.AreEqual(-6.0206f, AudioService.LinearToDecibel(0.5f), 1e-3f);
    }

    [Test]
    public void ParameterNames()
    {
        Assert.AreEqual("MasterVol", AudioConfig.VolumeParameter(null));
        Assert.AreEqual("MusicVol", AudioConfig.VolumeParameter(AudioBus.Music));
        Assert.AreEqual("SFXVol", AudioConfig.VolumeParameter(AudioBus.Sfx));
    }
}
