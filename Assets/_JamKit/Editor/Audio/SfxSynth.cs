using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Offline synthesiser behind the SFX Lab: renders an SfxPatch into mono samples. Deterministic
/// (own xorshift noise), so a patch saved in a clip's .meta renders to the same sound again.
/// Loops are seamless: sustained layers snap to whole cycles and filters/reverb are pre-warmed.
/// </summary>
public static class SfxSynth
{
    public const int SampleRate = 44100;
    private const float TwoPi = Mathf.PI * 2f;
    private const float Ceiling = 0.89f;
    private static readonly int[] CombLengths = { 1116, 1188, 1277, 1356, 1422, 1491 };
    private static readonly int[] AllpassLengths = { 556, 441, 341 };

    public static float[] Render(SfxPatch patch, int sampleRate = SampleRate)
    {
        float length = Mathf.Max(patch.loop ? 1f : 0.02f, patch.duration);
        float tail = !patch.loop && patch.room > 0.001f ? 0.15f + patch.roomSize * 1.2f : 0f;
        var buffer = new float[Mathf.CeilToInt((length + tail) * sampleRate)];
        for (int i = 0; i < patch.layers.Count; i++)
            if (patch.layers[i] != null && patch.layers[i].enabled) RenderLayer(buffer, patch.layers[i], patch, i, sampleRate);
        if (patch.drive > 0.001f) Saturate(buffer, patch.drive);
        if (patch.room > 0.001f) Reverb(buffer, patch, sampleRate);
        if (!patch.loop) buffer = TrimSilence(buffer, sampleRate);
        Finish(buffer, patch, sampleRate);
        return buffer;
    }

    private static void RenderLayer(float[] buffer, SfxLayer layer, SfxPatch patch, int index, int sr)
    {
        var noise = new Noise((uint)(patch.seed * 7919 + index * 104729 + 17));
        float[] steps = ParseSteps(layer.steps);
        bool sustain = layer.shape == SfxShape.Sustain;
        int repeats = sustain ? 1 : Mathf.Clamp(layer.repeats, 1, 64);
        int n = buffer.Length;
        float loopSeconds = n / (float)sr;
        float lfoRate = layer.lfoRate;
        if (patch.loop && lfoRate > 0f) lfoRate = Snap(lfoRate, loopSeconds);
        float lowPass = OnePole(layer.highCut, sr);
        float highPass = layer.lowCut > 0f ? OnePole(layer.lowCut, sr) : 0f;
        for (int r = 0; r < repeats; r++)
        {
            float mul = steps.Length > 0 ? Mathf.Pow(2f, steps[r % steps.Length] / 12f) : 1f;
            int s0 = Mathf.RoundToInt(Mathf.Max(0f, layer.delay + r * layer.gap) * sr);
            int count = sustain ? n : Mathf.CeilToInt(Length(layer) * sr);
            if (!patch.loop) count = Mathf.Min(count, n - s0);
            if (count <= 0) continue;
            float from = layer.pitch * mul, to = layer.pitchEnd * mul, sweep = layer.sweep;
            if (patch.loop && sustain)
            {
                from = to = Snap(from, loopSeconds);
                sweep = 0f;
            }
            // A sustained loop is rendered twice so the filters enter the captured pass already
            // settled: the seam then sees the same filter history as every other sample.
            int passes = patch.loop && sustain ? 2 : 1;
            float lp = 0f, hp = 0f;
            for (int pass = 0; pass < passes; pass++)
            {
                noise.Reset();
                double phase = 0d, phase2 = 0d;
                for (int k = 0; k < count; k++)
                {
                    float t = k / (float)sr;
                    float f = sweep > 0f ? to + (from - to) * Mathf.Exp(-t / sweep) : from;
                    float dt = f / sr;
                    phase += dt;
                    phase -= Math.Floor(phase);
                    phase2 += dt * 1.487f;
                    phase2 -= Math.Floor(phase2);
                    float x = Oscillator(layer.source, (float)phase, (float)phase2, dt, noise);
                    if (lowPass < 1f) { lp += lowPass * (x - lp); x = lp; }
                    if (highPass > 0f) { hp += highPass * (x - hp); x -= hp; }
                    if (pass < passes - 1) continue;
                    int idx = s0 + k;
                    if (patch.loop) idx %= n;
                    else if (idx >= n) break;
                    float lfo = lfoRate > 0f && layer.lfoDepth > 0f
                        ? 1f - layer.lfoDepth * 0.5f * (1f - Mathf.Cos(TwoPi * lfoRate * idx / sr)) : 1f;
                    buffer[idx] += x * Envelope(layer, t, patch.loop) * layer.gain * lfo;
                }
            }
        }
    }

    private static float Oscillator(SfxSource source, float p, float p2, float dt, Noise noise)
    {
        switch (source)
        {
            case SfxSource.Sine: return Mathf.Sin(TwoPi * p);
            case SfxSource.Triangle: return 1f - 4f * Mathf.Abs(p - 0.5f);
            case SfxSource.Square: return (p < 0.5f ? 1f : -1f) + Blep(p, dt) - Blep((p + 0.5f) % 1f, dt);
            case SfxSource.Saw: return 2f * p - 1f - Blep(p, dt);
            case SfxSource.Warm: return Mathf.Sin(TwoPi * p) * 0.75f + Mathf.Sin(TwoPi * 2f * p) * 0.17f + Mathf.Sin(TwoPi * 3f * p) * 0.06f;
            case SfxSource.Metal: return Mathf.Sin(TwoPi * p) + Mathf.Sin(TwoPi * p2) * 0.38f;
            default: return noise.Next();
        }
    }

    /// <summary>PolyBLEP step correction: keeps square and saw from aliasing into a cheap buzz.</summary>
    private static float Blep(float t, float dt)
    {
        if (dt <= 0f) return 0f;
        if (t < dt) { t /= dt; return t + t - t * t - 1f; }
        if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
        return 0f;
    }

    private static float Envelope(SfxLayer l, float t, bool loop)
    {
        switch (l.shape)
        {
            case SfxShape.Sustain:
                return loop ? 1f : Mathf.Clamp01(t / Mathf.Max(1e-4f, l.attack));
            case SfxShape.Swell:
                if (t < l.attack) { float a = Mathf.Sin(Mathf.PI * 0.5f * t / l.attack); return a * a; }
                float rest = t - Mathf.Max(0f, l.attack);
                if (rest >= l.decay) return 0f;
                float d = Mathf.Cos(Mathf.PI * 0.5f * rest / Mathf.Max(1e-4f, l.decay));
                return d * d;
            default:
                return (1f - Mathf.Exp(-t / Mathf.Max(1e-5f, l.attack))) * Mathf.Exp(-t / Mathf.Max(1e-4f, l.decay));
        }
    }

    /// <summary>Seconds a single hit of the layer lasts (where its envelope is effectively silent).</summary>
    public static float Length(SfxLayer l) =>
        l.shape == SfxShape.Swell ? Mathf.Max(0.001f, l.attack + l.decay) : l.attack * 5f + l.decay * 8f;

    private static float OnePole(float cutoff, int sr) => cutoff <= 0f || cutoff >= sr * 0.45f ? 1f : 1f - Mathf.Exp(-TwoPi * cutoff / sr);

    private static float Snap(float hz, float loopSeconds) => Mathf.Max(1f, Mathf.Round(hz * loopSeconds)) / loopSeconds;

    private static void Saturate(float[] s, float drive)
    {
        float k = 1f + drive * 5f;
        float norm = (float)Math.Tanh(k);
        for (int i = 0; i < s.Length; i++) s[i] = (float)Math.Tanh(s[i] * k) / norm;
    }

    /// <summary>Small Schroeder/Freeverb-style room: six damped combs into three allpasses.</summary>
    private static void Reverb(float[] s, SfxPatch patch, int sr)
    {
        float rate = sr / 44100f;
        float size = rate * (0.5f + patch.roomSize);
        float feedback = 0.70f + 0.26f * patch.roomSize;
        const float damp = 0.3f;
        var combs = new float[CombLengths.Length][];
        var combAt = new int[CombLengths.Length];
        var combLow = new float[CombLengths.Length];
        for (int c = 0; c < combs.Length; c++) combs[c] = new float[Mathf.Max(8, Mathf.RoundToInt(CombLengths[c] * size))];
        var passes = new float[AllpassLengths.Length][];
        var passAt = new int[AllpassLengths.Length];
        for (int a = 0; a < passes.Length; a++) passes[a] = new float[Mathf.Max(8, Mathf.RoundToInt(AllpassLengths[a] * rate))];
        var wet = new float[s.Length];
        // Loops run twice so the tail of the end of the loop rings into its start.
        int runs = patch.loop ? 2 : 1;
        for (int run = 0; run < runs; run++)
        {
            for (int i = 0; i < s.Length; i++)
            {
                float input = s[i] * 0.05f;
                float sum = 0f;
                for (int c = 0; c < combs.Length; c++)
                {
                    float[] line = combs[c];
                    int j = combAt[c];
                    float o = line[j];
                    combLow[c] = o * (1f - damp) + combLow[c] * damp;
                    line[j] = input + combLow[c] * feedback;
                    combAt[c] = j + 1 == line.Length ? 0 : j + 1;
                    sum += o;
                }
                for (int a = 0; a < passes.Length; a++)
                {
                    float[] line = passes[a];
                    int j = passAt[a];
                    float b = line[j];
                    line[j] = sum + b * 0.5f;
                    sum = b - sum;
                    passAt[a] = j + 1 == line.Length ? 0 : j + 1;
                }
                wet[i] = sum;
            }
        }
        float mix = patch.room;
        for (int i = 0; i < s.Length; i++) s[i] = s[i] * (1f - mix * 0.3f) + wet[i] * mix * 2.4f;
    }

    private static float[] TrimSilence(float[] s, int sr)
    {
        float peak = 0f;
        for (int i = 0; i < s.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(s[i]));
        if (peak <= 0f) return s;
        float threshold = peak * 0.0015f;
        int last = s.Length - 1;
        while (last > 0 && Mathf.Abs(s[last]) < threshold) last--;
        int length = Mathf.Min(s.Length, last + 1 + sr / 100);
        if (length >= s.Length) return s;
        var trimmed = new float[Mathf.Max(length, sr / 50)];
        Array.Copy(s, trimmed, Mathf.Min(trimmed.Length, s.Length));
        return trimmed;
    }

    private static void Finish(float[] s, SfxPatch patch, int sr)
    {
        if (s.Length == 0) return;
        double total = 0d;
        for (int i = 0; i < s.Length; i++) total += s[i];
        float mean = (float)(total / s.Length);
        float peak = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float fade = 1f;
            if (!patch.loop)
            {
                // Tiny fades so the clip never starts or ends with a click; a loop must not dip at its seam.
                float t = i / (float)sr;
                float remaining = (s.Length - 1 - i) / (float)sr;
                fade = Mathf.Clamp01(t / 0.001f) * Mathf.Clamp01(remaining / 0.008f);
            }
            s[i] = (s[i] - mean) * fade;
            peak = Mathf.Max(peak, Mathf.Abs(s[i]));
        }
        // Without normalize only overs are reduced, so quiet recipes (soft steps) stay quieter than shots.
        float gain = patch.normalize ? (peak > 1e-6f ? Ceiling / peak : 1f) : (peak > Ceiling ? Ceiling / peak : 1f);
        gain *= patch.volume;
        for (int i = 0; i < s.Length; i++) s[i] = Mathf.Clamp(s[i] * gain, -0.99f, 0.99f);
    }

    public static float[] ParseSteps(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return new float[0];
        string[] parts = text.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        var values = new System.Collections.Generic.List<float>();
        foreach (string part in parts)
            if (float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) values.Add(v);
        return values.ToArray();
    }

    public static float Peak(float[] s)
    {
        float peak = 0f;
        for (int i = 0; i < s.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(s[i]));
        return peak;
    }

    public static AudioClip ToClip(float[] samples, string name)
    {
        var clip = AudioClip.Create(name, Mathf.Max(1, samples.Length), 1, SampleRate, false);
        clip.SetData(samples, 0);
        clip.hideFlags = HideFlags.HideAndDontSave;
        return clip;
    }

    /// <summary>16-bit PCM mono WAV.</summary>
    public static byte[] ToWav(float[] samples, int sampleRate = SampleRate)
    {
        int bytes = samples.Length * sizeof(short);
        using (var stream = new MemoryStream(44 + bytes))
        {
            using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + bytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1); // Linear PCM.
                writer.Write((short)1); // Mono.
                writer.Write(sampleRate);
                writer.Write(sampleRate * sizeof(short));
                writer.Write((short)sizeof(short));
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(bytes);
                for (int i = 0; i < samples.Length; i++)
                    writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue));
            }
            return stream.ToArray();
        }
    }

    // Explicit xorshift keeps output independent of System.Random implementation changes.
    private sealed class Noise
    {
        private readonly uint seed;
        private uint state;
        public Noise(uint seed) { this.seed = seed == 0 ? 1u : seed; state = this.seed; }
        public void Reset() => state = seed;
        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state >> 8) * (2f / 16777215f) - 1f;
        }
    }
}
