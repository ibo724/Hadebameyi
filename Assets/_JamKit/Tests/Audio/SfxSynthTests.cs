using NUnit.Framework;
using UnityEngine;

public sealed class SfxSynthTests
{
    [Test]
    public void AllPresets_RenderAudibleAndInRange()
    {
        foreach (var preset in SfxPresets.All())
        {
            float[] s = SfxSynth.Render(preset.make());
            Assert.Greater(s.Length, 100, preset.menu);
            float peak = SfxSynth.Peak(s);
            Assert.Greater(peak, 0.01f, preset.menu);
            Assert.LessOrEqual(peak, 1f, preset.menu);
            foreach (float x in s) Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), preset.menu);
        }
    }

    [Test]
    public void Render_IsDeterministic_SeedChangesNoise()
    {
        SfxPatch a = SfxPresets.Random(SfxCategory.Weapon, 42);
        CollectionAssert.AreEqual(SfxSynth.Render(a), SfxSynth.Render(a.Clone()));
        SfxPatch b = a.Clone();
        b.seed++;
        CollectionAssert.AreNotEqual(SfxSynth.Render(a), SfxSynth.Render(b));
    }

    [Test]
    public void Loops_HaveNoClickAtTheSeam()
    {
        foreach (var preset in SfxPresets.All())
        {
            SfxPatch p = preset.make();
            if (!p.loop) continue;
            float[] s = SfxSynth.Render(p);
            Assert.AreEqual(Mathf.CeilToInt(p.duration * SfxSynth.SampleRate), s.Length, preset.menu);
            float largestStep = 0f;
            for (int i = 1; i < s.Length; i++) largestStep = Mathf.Max(largestStep, Mathf.Abs(s[i] - s[i - 1]));
            Assert.LessOrEqual(Mathf.Abs(s[0] - s[s.Length - 1]), largestStep * 1.05f, preset.menu);
        }
    }

    [Test]
    public void Random_EveryCategoryRenders()
    {
        foreach (SfxCategory category in System.Enum.GetValues(typeof(SfxCategory)))
            for (int seed = 1; seed <= 5; seed++)
                Assert.Greater(SfxSynth.Peak(SfxSynth.Render(SfxPresets.Random(category, seed))), 0.01f, $"{category} {seed}");
    }

    [Test]
    public void Mutate_KeepsStructure_ChangesValues()
    {
        SfxPatch a = SfxPresets.Random(SfxCategory.Impact, 7);
        SfxPatch b = SfxPresets.Mutate(a, 99, 0.15f);
        Assert.AreEqual(a.layers.Count, b.layers.Count);
        Assert.AreEqual(a.category, b.category);
        Assert.AreNotEqual(a.layers[0].gain, b.layers[0].gain);
    }

    [Test]
    public void Wav_HeaderAndSize()
    {
        byte[] wav = SfxSynth.ToWav(new[] { 0f, 0.5f, -0.5f, 1f });
        Assert.AreEqual(44 + 8, wav.Length);
        Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.AreEqual(SfxSynth.SampleRate, System.BitConverter.ToInt32(wav, 24));
        Assert.AreEqual(short.MaxValue, System.BitConverter.ToInt16(wav, 44 + 6));
    }

    [Test]
    public void SafeName_FoldsTurkishAndSpaces()
    {
        Assert.AreEqual("KapiAcilis", SfxPresets.SafeName("Kapı açılış"));
        Assert.AreEqual("GucluSes", SfxPresets.SafeName("güçlü ses"));
        Assert.AreEqual("Ses", SfxPresets.SafeName("  ...  "));
        Assert.AreEqual("SFX_Footstep_Tas", SfxPresets.FileName(new SfxPatch { name = "taş", category = SfxCategory.Footstep }));
    }

    [Test]
    public void Steps_ParseWithInvariantCulture()
    {
        CollectionAssert.AreEqual(new[] { 0f, 4f, -7f, 1.5f }, SfxSynth.ParseSteps("0 4, -7 1.5"));
        Assert.AreEqual(0, SfxSynth.ParseSteps("").Length);
    }
}
