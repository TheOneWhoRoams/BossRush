using UnityEngine;

public static class CombatAudioSynthPlayer
{
    public static float[] BuildLightSwing(int variant)
    {
        float dur = 0.24f + (variant * 0.015f);
        float[] buf = CombatAudioWavWriter.CreateBuffer(dur);
        float pitchMult = 0.94f + (variant * 0.06f);

        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, dur * 0.90f,
            420f * pitchMult, 2150f * pitchMult, 650f * pitchMult,
            0.34f, 0.55f, 0.85f, (uint)(1101 + (variant * 97))
        );

        // Crisp subtle blade edge slice
        int len = buf.Length;
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float u = (float)i / len;
            float freq = Mathf.Lerp(2600f, 1300f, u) * pitchMult;
            phase = phase + (CombatAudioWavWriter.TwoPi * freq / CombatAudioWavWriter.SampleRate);
            float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 2.8f);
            buf[i] = buf[i] + (Mathf.Sin(phase) * env * 0.12f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.10f, 0.24f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.86f, true);
        return buf;
    }

    public static float[] BuildHeavySwing(int variant)
    {
        float dur = 0.42f + (variant * 0.02f);
        float[] buf = CombatAudioWavWriter.CreateBuffer(dur);
        float pitchMult = 0.96f + (variant * 0.05f);

        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, dur * 0.92f,
            240f * pitchMult, 1320f * pitchMult, 310f * pitchMult,
            0.40f, 0.50f, 0.95f, (uint)(1201 + (variant * 131))
        );
        CombatAudioWavWriter.AddSubImpact(buf, 0.04f, 155f * pitchMult, 58f * pitchMult, 0.28f, 0.55f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.15f, 0.30f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildMeleeHit(int variant)
    {
        float dur = 0.28f;
        float[] buf = CombatAudioWavWriter.CreateBuffer(dur);
        float pitchMult = 0.93f + (variant * 0.07f);

        // Solid woody bark chop + punchy sub thud
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 195f * pitchMult, 0.20f, 0.85f, (uint)(1301 + (variant * 71)));
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 155f * pitchMult, 48f, 0.17f, 0.78f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, 0.08f,
            1800f, 2600f, 900f,
            0.20f, 0.65f, 0.48f, (uint)(1399 + (variant * 43))
        );

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.16f, 0.28f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }

    public static float[] BuildRangedChargeLoop()
    {
        float targetSec = 2.0f;
        float[] raw = CombatAudioWavWriter.CreateBuffer(targetSec + 0.40f);
        CombatAudioWavWriter.NoiseRng rng = new CombatAudioWavWriter.NoiseRng(1401u);
        float low = 0f;
        float band = 0f;

        // Exact integer cycle counts over 2.0s for click-free loop
        float f1 = 220.0f;
        float f2 = 330.0f;
        float f3 = 661.0f; // 1322 cycles in 2s -> slow 1 Hz shimmer beat
        float lfo = 2.5f;  // 5 cycles in 2s

        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float pulse = 0.82f + (0.18f * Mathf.Sin(CombatAudioWavWriter.TwoPi * lfo * t));

            float tone = (Mathf.Sin(CombatAudioWavWriter.TwoPi * f1 * t) * 0.45f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f2 * t) * 0.28f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f3 * t) * 0.16f);

            CombatAudioWavWriter.StepSvf(rng.NextSigned(), 2400f + (350f * pulse), 0.35f, ref low, ref band);
            raw[i] = (tone * pulse * 0.65f) + (band * 0.12f);
        }

        float[] looped = CombatAudioWavWriter.TrimSeamlessLoop(raw, targetSec);
        CombatAudioWavWriter.NormalizeAndSoftLimit(looped, 0.72f, false);
        return looped;
    }

    public static float[] BuildRangedChargeReady()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.42f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, 880f, 0.34f, 0.75f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.045f, 1320f, 0.36f, 0.85f);
        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.22f, 0.34f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.88f, true);
        return buf;
    }

    public static float[] BuildRangedShot(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.44f);
        float pitchMult = 0.96f + (variant * 0.07f);

        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, 1180f * pitchMult, 0.26f, 0.65f);
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 240f * pitchMult, 65f, 0.20f, 0.65f);

        // Downward arcane bolt chirp
        int chirpLen = Mathf.RoundToInt(0.18f * CombatAudioWavWriter.SampleRate);
        float phase = 0f;
        for (int i = 0; i < chirpLen; i++)
        {
            float u = (float)i / chirpLen;
            float freq = Mathf.Lerp(1900f, 290f, Mathf.Pow(u, 0.55f)) * pitchMult;
            phase = phase + (CombatAudioWavWriter.TwoPi * freq / CombatAudioWavWriter.SampleRate);
            float env = Mathf.Exp(-u * 4.5f);
            buf[i] = buf[i] + (Mathf.Sin(phase) * env * 0.42f);
        }

        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, 0.24f,
            3200f, 1600f, 550f,
            0.15f, 0.50f, 0.50f, (uint)(1501 + (variant * 61))
        );

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.20f, 0.32f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }

    public static float[] BuildRollLeap()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.28f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.26f, 300f, 920f, 380f, 0.35f, 0.72f, 0.85f, 1601u);
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 135f, 62f, 0.12f, 0.42f);
        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.10f, 0.22f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.82f, true);
        return buf;
    }

    public static float[] BuildRollSkid()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.32f);
        // Boot landing thud + stone/gravel friction slide
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 125f, 48f, 0.11f, 0.65f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 145f, 0.09f, 0.35f, 1655u);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.02f, 0.27f, 1450f, 1050f, 540f, 0.22f, 0.65f, 0.82f, 1689u);
        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.12f, 0.24f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.82f, true);
        return buf;
    }

    public static float[] BuildJump()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.22f);
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 110f, 70f, 0.09f, 0.48f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.01f, 0.19f, 280f, 780f, 450f, 0.42f, 0.70f, 0.70f, 1701u);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.80f, true);
        return buf;
    }

    public static float[] BuildFlaskDrink()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.95f);

        // 3 organic muffled liquid swallows (bandpass water noise + soft low throat thump)
        float[] gulpTimes = new float[] { 0.03f, 0.19f, 0.35f };
        for (int g = 0; g < gulpTimes.Length; g++)
        {
            float startSec = gulpTimes[g];
            CombatAudioWavWriter.AddBandpassNoiseSweep(
                buf, startSec, 0.12f,
                380f + (g * 30f), 860f + (g * 45f), 420f,
                0.55f, 0.28f, 0.62f, (uint)(1751 + (g * 37))
            );
            CombatAudioWavWriter.AddSubImpact(buf, startSec + 0.03f, 170f + (g * 12f), 95f, 0.09f, 0.34f);
        }

        // Warm emerald healing chime swell
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.40f, 392.0f, 0.54f, 0.50f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.47f, 587.3f, 0.48f, 0.44f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.54f, 784.0f, 0.42f, 0.34f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.24f, 0.35f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.88f, true);
        return buf;
    }

    public static float[] BuildPlayerHurt(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.32f);
        float pitchMult = 0.94f + (variant * 0.08f);

        CombatAudioWavWriter.AddSubImpact(buf, 0f, 165f * pitchMult, 42f, 0.24f, 0.92f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 160f * pitchMult, 0.16f, 0.65f, (uint)(1801 + (variant * 53)));
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.16f, 1400f, 820f, 320f, 0.25f, 0.55f, 0.65f, (uint)(1855 + (variant * 31)));

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.18f, 0.30f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }

    public static float[] BuildPlayerDeath()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(1.30f);
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 130f, 34f, 0.65f, 0.90f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.08f, 125f, 0.32f, 0.55f, 1901u);

        // Dark descending shadow tone
        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float u = (float)i / buf.Length;
            float env = Mathf.Clamp01(t / 0.06f) * Mathf.Exp(-u * 2.8f);
            float f1 = Mathf.Lerp(146.8f, 110.0f, u);
            float f2 = Mathf.Lerp(155.5f, 116.5f, u);
            float drone = (Mathf.Sin(CombatAudioWavWriter.TwoPi * f1 * t) * 0.5f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f2 * t) * 0.35f);
            buf[i] = buf[i] + (drone * env * 0.55f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.38f, 0.48f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildUiVictory()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(2.35f);
        // Solemn resonant D-major Soulslike victory swell + crystal bell
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 110f, 55f, 0.90f, 0.55f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.02f, 293.66f, 2.20f, 0.70f); // D4
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.08f, 440.00f, 2.10f, 0.62f); // A4
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.16f, 587.33f, 2.00f, 0.58f); // D5
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.24f, 739.99f, 1.90f, 0.42f); // F#5

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float u = (float)i / buf.Length;
            float env = Mathf.Clamp01(t / 0.18f) * Mathf.Exp(-u * 2.1f);
            float pad = (Mathf.Sin(CombatAudioWavWriter.TwoPi * 73.42f * t) * 0.55f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * 146.83f * t) * 0.40f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * 220.00f * t) * 0.28f);
            buf[i] = buf[i] + (pad * env * 0.45f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.42f, 0.52f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildUiDefeat()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(2.15f);
        // Brooding low bell toll + minor/dissonant swell
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 92f, 36f, 1.15f, 0.72f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.02f, 146.83f, 1.95f, 0.55f); // D3
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.06f, 155.56f, 1.85f, 0.35f); // Eb3 dark tension

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float u = (float)i / buf.Length;
            float env = Mathf.Clamp01(t / 0.14f) * Mathf.Exp(-u * 2.2f);
            float drone = (Mathf.Sin(CombatAudioWavWriter.TwoPi * 73.42f * t) * 0.60f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * 110.00f * t) * 0.35f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * 138.59f * t) * 0.22f);
            buf[i] = buf[i] + (drone * env * 0.52f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.44f, 0.54f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }
}
