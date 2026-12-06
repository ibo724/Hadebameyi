using NUnit.Framework;
using UnityEngine;

public sealed class JamAudioProcessorTests
{
    [Test]
    public void Wav16_RoundTrip_PreservesSampleRateChannelsAndSignal()
    {
        int sr = 44100;
        var src = new JamAudioProcessor.WavData
        {
            SampleRate = sr,
            Channels = 1,
            BitsPerSample = 16,
            Samples = new float[441],
        };
        for (int i = 0; i < src.Samples.Length; i++)
            src.Samples[i] = Mathf.Sin(2f * Mathf.PI * 440f * i / sr) * 0.5f;

        byte[] bytes = JamAudioProcessor.EncodeWav16(src);
        Assert.IsTrue(JamAudioProcessor.TryDecodeWav(bytes, out JamAudioProcessor.WavData dst, out string err), err);
        Assert.AreEqual(sr, dst.SampleRate);
        Assert.AreEqual(1, dst.Channels);
        Assert.AreEqual(src.Samples.Length, dst.Samples.Length);
        Assert.AreEqual(src.Samples[100], dst.Samples[100], 0.001f);
    }

    [Test]
    public void Process_TrimsSilence_NormalizesPeak_AppliesFade_AndFoldsMono()
    {
        int sr = 10000;
        // 0.2s silence + 0.2s stereo tone at 0.25 amplitude + 0.2s silence
        int totalFrames = 6000;
        var samples = new float[totalFrames * 2];
        for (int f = 2000; f < 4000; f++)
        {
            float v = Mathf.Sin(2f * Mathf.PI * 200f * f / sr) * 0.25f;
            samples[f * 2] = v;
            samples[f * 2 + 1] = v;
        }
        var input = new JamAudioProcessor.WavData { SampleRate = sr, Channels = 2, BitsPerSample = 16, Samples = samples };
        JamAudioProcessor.Metrics before = JamAudioProcessor.Analyze(input, -48f);
        Assert.Greater(before.LeadingSilenceSeconds, 0.15f);
        Assert.Greater(before.TrailingSilenceSeconds, 0.15f);
        Assert.AreEqual(JamAudioProcessor.LinearToDb(0.25f), before.PeakDb, 0.3f);

        JamAudioProcessor.WavData output = JamAudioProcessor.Process(input, JamAudioProcessor.ProcessOptions.RecommendedSfx);
        Assert.AreEqual(1, output.Channels);
        Assert.Less(output.DurationSeconds, 0.30f); // trimmed ~0.4s of silence
        Assert.Greater(output.DurationSeconds, 0.18f);

        JamAudioProcessor.Metrics after = JamAudioProcessor.Analyze(output, -48f);
        Assert.AreEqual(-1f, after.PeakDb, 0.25f);
        Assert.AreEqual(0f, output.Samples[0], 0.001f);
        Assert.AreEqual(0f, output.Samples[output.Samples.Length - 1], 0.001f);
    }

    [Test]
    public void CheckAudioFileName_EnforcesPrefixAndAscii()
    {
        Assert.IsNull(JamAudioProcessor.CheckAudioFileName("Assets/_Game/Audio/SFX/SFX_Silah_Ates.wav"));
        Assert.IsNull(JamAudioProcessor.CheckAudioFileName("Assets/_Game/Audio/Music/MUS_AnaTema_Zemin.wav"));
        Assert.IsNotNull(JamAudioProcessor.CheckAudioFileName("Assets/_Game/Audio/SFX/Kapı Açılış.wav"));
        Assert.IsNotNull(JamAudioProcessor.CheckAudioFileName("Assets/_Game/Audio/Music/SFX_YanlisKlasor.wav"));
        Assert.IsNotNull(JamAudioProcessor.CheckAudioFileName("Assets/_Game/Audio/SFX/OnekYok.wav"));
    }
}
