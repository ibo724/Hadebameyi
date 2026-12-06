using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Pure C# WAV (PCM 16/24-bit and IEEE float 32-bit) decoder/encoder and batch DSP audio processor
/// for normalizing, trimming silence, applying anti-click fades and folding to mono.
/// </summary>
public static class JamAudioProcessor
{
    public sealed class WavData
    {
        public int SampleRate;
        public int Channels;
        public int BitsPerSample;
        /// <summary>Interleaved samples in [-1, 1]. Length = FrameCount * Channels.</summary>
        public float[] Samples;

        public int FrameCount => Channels > 0 && Samples != null ? Samples.Length / Channels : 0;
        public float DurationSeconds => SampleRate > 0 ? (float)FrameCount / SampleRate : 0f;
    }

    public struct Metrics
    {
        public float PeakLinear;
        public float PeakDb;
        public float RmsDb;
        public float LeadingSilenceSeconds;
        public float TrailingSilenceSeconds;
        public float DurationSeconds;
        public bool Clipping;
    }

    public struct ProcessOptions
    {
        public bool TrimSilence;
        public float SilenceThresholdDb;
        public float TrimPadMs;
        public bool Normalize;
        public float TargetPeakDb;
        public bool ApplyEdgeFades;
        public float FadeMs;
        public bool ForceMono;

        public static ProcessOptions RecommendedSfx => new ProcessOptions
        {
            TrimSilence = true,
            SilenceThresholdDb = -48f,
            TrimPadMs = 8f,
            Normalize = true,
            TargetPeakDb = -1f,
            ApplyEdgeFades = true,
            FadeMs = 5f,
            ForceMono = true,
        };

        public static ProcessOptions RecommendedMusic => new ProcessOptions
        {
            TrimSilence = false,
            SilenceThresholdDb = -55f,
            TrimPadMs = 0f,
            Normalize = true,
            TargetPeakDb = -2f,
            ApplyEdgeFades = true,
            FadeMs = 5f,
            ForceMono = false,
        };
    }

    public static float LinearToDb(float linear) => linear <= 1e-6f ? -120f : 20f * Mathf.Log10(linear);
    public static float DbToLinear(float db) => db <= -120f ? 0f : Mathf.Pow(10f, db / 20f);

    /// <summary>Reads a standard RIFF WAVE file (PCM 16/24-bit or IEEE float 32-bit).</summary>
    public static bool TryDecodeWav(byte[] bytes, out WavData wav, out string error)
    {
        wav = null;
        error = null;
        if (bytes == null || bytes.Length < 44)
        {
            error = "Dosya çok kısa veya geçersiz WAV.";
            return false;
        }
        using (var ms = new MemoryStream(bytes, false))
        using (var r = new BinaryReader(ms, Encoding.ASCII))
        {
            if (new string(r.ReadChars(4)) != "RIFF")
            {
                error = "RIFF başlığı yok.";
                return false;
            }
            r.ReadInt32(); // file size
            if (new string(r.ReadChars(4)) != "WAVE")
            {
                error = "WAVE kimliği yok.";
                return false;
            }

            ushort audioFormat = 0;
            ushort channels = 0;
            int sampleRate = 0;
            ushort bitsPerSample = 0;
            byte[] dataChunk = null;

            while (ms.Position + 8 <= ms.Length)
            {
                string id = new string(r.ReadChars(4));
                int size = r.ReadInt32();
                if (size < 0 || ms.Position + size > ms.Length) break;
                long next = ms.Position + size + (size & 1);
                if (id == "fmt " && size >= 16)
                {
                    audioFormat = r.ReadUInt16();
                    channels = r.ReadUInt16();
                    sampleRate = r.ReadInt32();
                    r.ReadInt32(); // byteRate
                    r.ReadUInt16(); // blockAlign
                    bitsPerSample = r.ReadUInt16();
                }
                else if (id == "data")
                {
                    dataChunk = r.ReadBytes(size);
                }
                ms.Position = Math.Min(ms.Length, next);
            }

            if (dataChunk == null || channels == 0 || sampleRate <= 0)
            {
                error = "WAV biçim veya veri bölümü eksik.";
                return false;
            }

            float[] samples;
            if (audioFormat == 1 && bitsPerSample == 16)
            {
                int count = dataChunk.Length / 2;
                samples = new float[count];
                for (int i = 0; i < count; i++)
                {
                    short s = (short)(dataChunk[i * 2] | (dataChunk[i * 2 + 1] << 8));
                    samples[i] = s / 32768f;
                }
            }
            else if (audioFormat == 1 && bitsPerSample == 24)
            {
                int count = dataChunk.Length / 3;
                samples = new float[count];
                for (int i = 0; i < count; i++)
                {
                    int b0 = dataChunk[i * 3];
                    int b1 = dataChunk[i * 3 + 1];
                    int b2 = dataChunk[i * 3 + 2];
                    int raw = b0 | (b1 << 8) | (b2 << 16);
                    if ((raw & 0x800000) != 0) raw |= unchecked((int)0xFF000000);
                    samples[i] = raw / 8388608f;
                }
            }
            else if (audioFormat == 3 && bitsPerSample == 32)
            {
                int count = dataChunk.Length / 4;
                samples = new float[count];
                Buffer.BlockCopy(dataChunk, 0, samples, 0, count * 4);
            }
            else
            {
                error = $"Desteklenmeyen WAV formatı (kod {audioFormat}, {bitsPerSample} bit). 16/24-bit PCM veya 32-bit float desteklenir.";
                return false;
            }

            wav = new WavData
            {
                SampleRate = sampleRate,
                Channels = channels,
                BitsPerSample = bitsPerSample,
                Samples = samples,
            };
            return true;
        }
    }

    /// <summary>Encodes interleaved float samples [-1, 1] as standard 16-bit PCM WAV.</summary>
    public static byte[] EncodeWav16(WavData wav)
    {
        if (wav == null || wav.Samples == null) throw new ArgumentNullException(nameof(wav));
        int sampleCount = wav.Samples.Length;
        int dataBytes = sampleCount * 2;
        using (var ms = new MemoryStream(44 + dataBytes))
        using (var w = new BinaryWriter(ms, Encoding.ASCII))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataBytes);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1); // PCM
            w.Write((short)wav.Channels);
            w.Write(wav.SampleRate);
            w.Write(wav.SampleRate * wav.Channels * 2);
            w.Write((short)(wav.Channels * 2));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataBytes);
            for (int i = 0; i < sampleCount; i++)
            {
                float v = Mathf.Clamp(wav.Samples[i], -1f, 1f);
                short s = (short)Mathf.RoundToInt(v * 32767f);
                w.Write(s);
            }
            return ms.ToArray();
        }
    }

    /// <summary>Measures peak, RMS and leading/trailing silence durations.</summary>
    public static Metrics Analyze(WavData wav, float silenceThresholdDb = -48f)
    {
        var m = new Metrics();
        if (wav == null || wav.Samples == null || wav.Samples.Length == 0 || wav.SampleRate <= 0 || wav.Channels <= 0)
            return m;

        int frames = wav.FrameCount;
        int ch = wav.Channels;
        float thresh = DbToLinear(silenceThresholdDb);
        float peak = 0f;
        double sumSq = 0d;
        int firstNonSilent = -1;
        int lastNonSilent = -1;

        for (int f = 0; f < frames; f++)
        {
            float frameMax = 0f;
            int offset = f * ch;
            for (int c = 0; c < ch; c++)
            {
                float a = Mathf.Abs(wav.Samples[offset + c]);
                if (a > frameMax) frameMax = a;
                sumSq += a * a;
            }
            if (frameMax > peak) peak = frameMax;
            if (frameMax >= thresh)
            {
                if (firstNonSilent < 0) firstNonSilent = f;
                lastNonSilent = f;
            }
        }

        m.PeakLinear = peak;
        m.PeakDb = LinearToDb(peak);
        m.RmsDb = LinearToDb((float)Math.Sqrt(sumSq / wav.Samples.Length));
        m.DurationSeconds = wav.DurationSeconds;
        m.Clipping = peak >= 0.995f;
        if (firstNonSilent < 0)
        {
            m.LeadingSilenceSeconds = m.DurationSeconds;
            m.TrailingSilenceSeconds = 0f;
        }
        else
        {
            m.LeadingSilenceSeconds = (float)firstNonSilent / wav.SampleRate;
            m.TrailingSilenceSeconds = (float)(frames - 1 - lastNonSilent) / wav.SampleRate;
        }
        return m;
    }

    /// <summary>Applies mono folddown, silence trim, peak normalization and anti-click edge fades.</summary>
    public static WavData Process(WavData input, ProcessOptions opt)
    {
        if (input == null || input.Samples == null) return null;
        int channels = input.Channels;
        int sampleRate = input.SampleRate;
        float[] samples = (float[])input.Samples.Clone();

        // 1. Mono folddown
        if (opt.ForceMono && channels > 1)
        {
            int frames = samples.Length / channels;
            var mono = new float[frames];
            float inv = 1f / channels;
            for (int f = 0; f < frames; f++)
            {
                float sum = 0f;
                int o = f * channels;
                for (int c = 0; c < channels; c++) sum += samples[o + c];
                mono[f] = sum * inv;
            }
            samples = mono;
            channels = 1;
        }

        // 2. Silence trim with pad
        if (opt.TrimSilence && samples.Length > 0)
        {
            int frames = samples.Length / channels;
            float thresh = DbToLinear(opt.SilenceThresholdDb);
            int first = -1, last = -1;
            for (int f = 0; f < frames; f++)
            {
                float framePeak = 0f;
                int o = f * channels;
                for (int c = 0; c < channels; c++)
                {
                    float a = Mathf.Abs(samples[o + c]);
                    if (a > framePeak) framePeak = a;
                }
                if (framePeak >= thresh)
                {
                    if (first < 0) first = f;
                    last = f;
                }
            }
            if (first >= 0 && last >= first)
            {
                int pad = Mathf.RoundToInt(opt.TrimPadMs * 0.001f * sampleRate);
                int start = Mathf.Max(0, first - pad);
                int end = Mathf.Min(frames - 1, last + pad);
                int newFrames = end - start + 1;
                if (newFrames < frames && newFrames > 0)
                {
                    var trimmed = new float[newFrames * channels];
                    Array.Copy(samples, start * channels, trimmed, 0, trimmed.Length);
                    samples = trimmed;
                }
            }
        }

        // 3. Peak normalize
        if (opt.Normalize && samples.Length > 0)
        {
            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Mathf.Abs(samples[i]);
                if (a > peak) peak = a;
            }
            if (peak > 1e-5f)
            {
                float target = DbToLinear(opt.TargetPeakDb);
                float gain = target / peak;
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = Mathf.Clamp(samples[i] * gain, -1f, 1f);
            }
        }

        // 4. Anti-click edge fade-in / fade-out
        if (opt.ApplyEdgeFades && opt.FadeMs > 0f && samples.Length > 0)
        {
            int frames = samples.Length / channels;
            int fadeFrames = Mathf.Min(frames / 2, Mathf.Max(1, Mathf.RoundToInt(opt.FadeMs * 0.001f * sampleRate)));
            for (int f = 0; f < fadeFrames; f++)
            {
                float g = (float)f / fadeFrames;
                int oStart = f * channels;
                int oEnd = (frames - 1 - f) * channels;
                for (int c = 0; c < channels; c++)
                {
                    samples[oStart + c] *= g;
                    samples[oEnd + c] *= g;
                }
            }
        }

        return new WavData
        {
            SampleRate = sampleRate,
            Channels = channels,
            BitsPerSample = 16,
            Samples = samples,
        };
    }

    /// <summary>Checks whether a clip filename follows Hadebameyi audio naming conventions.</summary>
    public static string CheckAudioFileName(string assetPath)
    {
        string name = Path.GetFileNameWithoutExtension(assetPath);
        if (!JamStudioStyle.IsValidAsciiName(name))
            return "Türkçe karakter veya boşluk içeriyor.";
        bool isMusicFolder = assetPath.IndexOf("/Music/", StringComparison.OrdinalIgnoreCase) >= 0;
        if (isMusicFolder && !name.StartsWith("MUS_"))
            return "Müzik klasöründeki dosyalar 'MUS_' önekiyle başlamalı.";
        if (!isMusicFolder && !name.StartsWith("SFX_") && !name.StartsWith("MUS_"))
            return "Önek eksik ('SFX_' veya 'MUS_' önerilir).";
        return null;
    }
}
