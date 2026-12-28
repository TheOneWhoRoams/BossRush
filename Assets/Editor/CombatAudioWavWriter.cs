using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class CombatAudioWavWriter
{
    public const int SampleRate = 44100;
    public const float TwoPi = 6.28318530718f;

    public struct NoiseRng
    {
        private uint _state;

        public NoiseRng(uint seed)
        {
            if (seed == 0u)
            {
                seed = 2463534242u;
            }
            _state = seed;
        }

        public float NextSigned()
        {
            uint x = _state;
            x = x ^ (x << 13);
            x = x ^ (x >> 17);
            x = x ^ (x << 5);
            _state = x;
            float zeroToOne = (x & 0x00FFFFFFu) / 16777215.0f;
            return (zeroToOne * 2.0f) - 1.0f;
        }
    }

    public static float[] CreateBuffer(float durationSeconds)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(durationSeconds * SampleRate));
        return new float[count];
    }

    public static void WriteMonoWav16(string absolutePath, float[] samples)
    {
        if (samples == null || samples.Length == 0)
        {
            return;
        }

        string dir = Path.GetDirectoryName(absolutePath);
        if (string.IsNullOrEmpty(dir) == false && Directory.Exists(dir) == false)
        {
            Directory.CreateDirectory(dir);
        }

        int sampleCount = samples.Length;
        int dataBytes = sampleCount * 2;
        int riffSize = 36 + dataBytes;

        using (FileStream fs = new FileStream(absolutePath, FileMode.Create, FileAccess.Write))
        {
            using (BinaryWriter writer = new BinaryWriter(fs, Encoding.ASCII))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(riffSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1); // PCM
                writer.Write((short)1); // Mono
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2); // ByteRate
                writer.Write((short)2); // BlockAlign
                writer.Write((short)16); // BitsPerSample

                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);

                for (int i = 0; i < sampleCount; i++)
                {
                    float clamped = Mathf.Clamp(samples[i], -1.0f, 1.0f);
                    short pcm = (short)Mathf.RoundToInt(clamped * 32767.0f);
                    writer.Write(pcm);
                }
            }
        }
    }

    public static void AddSubImpact(
        float[] buffer,
        float startSec,
        float startHz,
        float endHz,
        float durationSec,
        float amplitude)
    {
        int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
        int len = Mathf.Max(1, Mathf.RoundToInt(durationSec * SampleRate));
        float phase = 0f;

        for (int i = 0; i < len; i++)
        {
            int idx = startIdx + i;
            if (idx >= buffer.Length)
            {
                break;
            }

            float u = (float)i / len;
            float freq = Mathf.Lerp(startHz, endHz, Mathf.Pow(u, 0.45f));
            phase = phase + (TwoPi * freq / SampleRate);

            float attack = Mathf.Clamp01(i / (SampleRate * 0.004f));
            float env = attack * Mathf.Exp(-u * 4.8f);
            float body = Mathf.Sin(phase) + (0.28f * Mathf.Sin(phase * 2.0f) * (1f - u));
            buffer[idx] = buffer[idx] + (body * env * amplitude);
        }
    }

    public static void AddWoodModalHit(
        float[] buffer,
        float startSec,
        float baseFreq,
        float decaySec,
        float amplitude,
        uint seed)
    {
        int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
        int len = Mathf.Max(1, Mathf.RoundToInt(decaySec * SampleRate));
        float[] ratios = new float[] { 1.0f, 2.71f, 4.92f, 7.38f };
        float[] weights = new float[] { 1.0f, 0.55f, 0.28f, 0.14f };
        float[] decays = new float[] { 5.2f, 8.5f, 13.0f, 18.0f };

        NoiseRng rng = new NoiseRng(seed);
        float lp = 0f;
        float bpLow = 0f;
        float bpBand = 0f;

        for (int i = 0; i < len; i++)
        {
            int idx = startIdx + i;
            if (idx >= buffer.Length)
            {
                break;
            }

            float t = (float)i / SampleRate;
            float u = (float)i / len;
            float attack = Mathf.Clamp01(t / 0.0025f);

            float modalSum = 0f;
            for (int m = 0; m < ratios.Length; m++)
            {
                float env = Mathf.Exp(-u * decays[m]);
                modalSum = modalSum + (Mathf.Sin(TwoPi * (baseFreq * ratios[m]) * t) * weights[m] * env);
            }

            // Short woody bark crack transient
            float n = rng.NextSigned();
            lp = lp + (0.28f * (n - lp));
            StepSvf(n, baseFreq * 3.8f, 0.45f, ref bpLow, ref bpBand);
            float crackEnv = Mathf.Exp(-t * 55.0f);
            float crack = ((bpBand * 0.7f) + (lp * 0.3f)) * crackEnv * 0.85f;

            buffer[idx] = buffer[idx] + (((modalSum * 0.60f) + crack) * attack * amplitude);
        }
    }

    public static void AddArcaneCrystalChime(
        float[] buffer,
        float startSec,
        float baseFreq,
        float decaySec,
        float amplitude)
    {
        int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
        int len = Mathf.Max(1, Mathf.RoundToInt(decaySec * SampleRate));
        float[] ratios = new float[] { 1.0f, 2.003f, 3.18f, 4.76f, 6.42f };
        float[] weights = new float[] { 0.90f, 0.65f, 0.38f, 0.22f, 0.12f };
        float[] decays = new float[] { 3.2f, 4.4f, 6.5f, 9.2f, 12.5f };

        for (int i = 0; i < len; i++)
        {
            int idx = startIdx + i;
            if (idx >= buffer.Length)
            {
                break;
            }

            float t = (float)i / SampleRate;
            float u = (float)i / len;
            float attack = Mathf.Clamp01(t / 0.003f);

            float sum = 0f;
            for (int m = 0; m < ratios.Length; m++)
            {
                float shimmer = 1.0f + (0.08f * Mathf.Sin(TwoPi * (4.5f + m) * t));
                float env = Mathf.Exp(-u * decays[m]);
                sum = sum + (Mathf.Sin(TwoPi * (baseFreq * ratios[m]) * t) * weights[m] * env * shimmer);
            }

            buffer[idx] = buffer[idx] + (sum * 0.48f * attack * amplitude);
        }
    }

    public static void AddBandpassNoiseSweep(
        float[] buffer,
        float startSec,
        float durationSec,
        float startHz,
        float peakHz,
        float endHz,
        float peakTimeNorm,
        float dampingQ,
        float amplitude,
        uint seed)
    {
        int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
        int len = Mathf.Max(1, Mathf.RoundToInt(durationSec * SampleRate));
        NoiseRng rng = new NoiseRng(seed);

        float low = 0f;
        float band = 0f;

        for (int i = 0; i < len; i++)
        {
            int idx = startIdx + i;
            if (idx >= buffer.Length)
            {
                break;
            }

            float u = (float)i / len;
            float freq;
            float env;
            if (u < peakTimeNorm)
            {
                float a = u / Mathf.Max(0.01f, peakTimeNorm);
                freq = Mathf.Lerp(startHz, peakHz, a);
                env = Mathf.Sin(a * Mathf.PI * 0.5f);
            }
            else
            {
                float b = (u - peakTimeNorm) / Mathf.Max(0.01f, 1.0f - peakTimeNorm);
                freq = Mathf.Lerp(peakHz, endHz, b);
                env = Mathf.Cos(b * Mathf.PI * 0.5f);
                env = env * env;
            }

            StepSvf(rng.NextSigned(), freq, dampingQ, ref low, ref band);
            buffer[idx] = buffer[idx] + (band * env * amplitude);
        }
    }

    public static void StepSvf(float input, float cutoffHz, float damping, ref float low, ref float band)
    {
        float clampedHz = Mathf.Clamp(cutoffHz, 40f, SampleRate * 0.24f);
        float f = 2.0f * Mathf.Sin(Mathf.PI * clampedHz / SampleRate);
        float clampedDamp = Mathf.Clamp(damping, 0.12f, 1.8f);

        float high = input - low - (clampedDamp * band);
        band = band + (f * high);
        low = low + (f * band);
    }

    public static void ApplyStoneArenaReverb(float[] buffer, float wetMix, float feedback)
    {
        if (buffer == null || buffer.Length == 0 || wetMix <= 0.001f)
        {
            return;
        }

        int[] tapLengths = new int[] { 1013, 1627, 2341, 3137 };
        float[][] delayLines = new float[tapLengths.Length][];
        int[] cursors = new int[tapLengths.Length];
        float[] dampStates = new float[tapLengths.Length];

        for (int t = 0; t < tapLengths.Length; t++)
        {
            delayLines[t] = new float[tapLengths[t]];
            cursors[t] = 0;
            dampStates[t] = 0f;
        }

        float clampedFb = Mathf.Clamp(feedback, 0.05f, 0.65f);
        for (int i = 0; i < buffer.Length; i++)
        {
            float dry = buffer[i];
            float wetSum = 0f;

            for (int t = 0; t < tapLengths.Length; t++)
            {
                float[] line = delayLines[t];
                int cur = cursors[t];
                float delayed = line[cur];

                // Gentle low-pass damping so reverb feels like stone, not tin can
                dampStates[t] = dampStates[t] + (0.42f * (delayed - dampStates[t]));
                line[cur] = dry + (dampStates[t] * clampedFb);

                cur = cur + 1;
                if (cur >= line.Length)
                {
                    cur = 0;
                }
                cursors[t] = cur;
                wetSum = wetSum + dampStates[t];
            }

            buffer[i] = dry + ((wetSum * 0.25f) * wetMix);
        }
    }

    public static void MakeSeamlessLoop(float[] buffer, float crossfadeSeconds)
    {
        if (buffer == null || buffer.Length < 64)
        {
            return;
        }

        int fadeSamples = Mathf.Clamp(Mathf.RoundToInt(crossfadeSeconds * SampleRate), 32, buffer.Length / 4);
        int loopLen = buffer.Length - fadeSamples;

        float[] wrapped = new float[loopLen];
        for (int i = 0; i < loopLen; i++)
        {
            wrapped[i] = buffer[i];
        }

        for (int i = 0; i < fadeSamples; i++)
        {
            float u = (float)i / fadeSamples;
            float fadeIn = Mathf.Sin(u * Mathf.PI * 0.5f);
            float fadeOut = Mathf.Cos(u * Mathf.PI * 0.5f);
            wrapped[i] = (wrapped[i] * fadeIn) + (buffer[loopLen + i] * fadeOut);
        }

        // Copy back into resized-style output by writing wrapped over full buffer length via periodic fill
        for (int i = 0; i < buffer.Length; i++)
        {
            buffer[i] = wrapped[i % loopLen];
        }
    }

    public static float[] TrimSeamlessLoop(float[] rawWithExtraTail, float targetSeconds)
    {
        int targetLen = Mathf.Max(64, Mathf.RoundToInt(targetSeconds * SampleRate));
        int extraTail = rawWithExtraTail.Length - targetLen;
        if (extraTail <= 32)
        {
            return rawWithExtraTail;
        }

        float[] result = new float[targetLen];
        for (int i = 0; i < targetLen; i++)
        {
            result[i] = rawWithExtraTail[i];
        }

        int blendLen = Mathf.Min(extraTail, targetLen / 3);
        for (int i = 0; i < blendLen; i++)
        {
            float u = (float)i / blendLen;
            float fadeIn = Mathf.Sin(u * Mathf.PI * 0.5f);
            float fadeOut = Mathf.Cos(u * Mathf.PI * 0.5f);
            result[i] = (result[i] * fadeIn) + (rawWithExtraTail[targetLen + i] * fadeOut);
        }

        return result;
    }

    public static void NormalizeAndSoftLimit(float[] buffer, float targetPeak, bool applyEndFades)
    {
        if (buffer == null || buffer.Length == 0)
        {
            return;
        }

        float peak = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float abs = Mathf.Abs(buffer[i]);
            if (abs > peak)
            {
                peak = abs;
            }
        }

        if (peak < 0.0001f)
        {
            return;
        }

        float gain = targetPeak / peak;
        for (int i = 0; i < buffer.Length; i++)
        {
            float scaled = buffer[i] * gain;
            // Warm soft saturation
            buffer[i] = (float)Math.Tanh(scaled * 1.15f) * 0.96f;
        }

        if (applyEndFades == true)
        {
            int fadeIn = Mathf.Min(110, buffer.Length / 10);
            for (int i = 0; i < fadeIn; i++)
            {
                buffer[i] = buffer[i] * ((float)i / fadeIn);
            }

            int fadeOut = Mathf.Min(440, buffer.Length / 6);
            for (int i = 0; i < fadeOut; i++)
            {
                int idx = buffer.Length - 1 - i;
                buffer[idx] = buffer[idx] * ((float)i / fadeOut);
            }
        }
    }
}
