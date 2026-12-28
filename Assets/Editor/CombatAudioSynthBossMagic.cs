using UnityEngine;

public static class CombatAudioSynthBossMagic
{
    public static float[] BuildFocusChargeLoop()
    {
        float targetSec = 2.0f;
        float[] raw = CombatAudioWavWriter.CreateBuffer(targetSec + 0.40f);
        CombatAudioWavWriter.NoiseRng rng = new CombatAudioWavWriter.NoiseRng(4101u);
        float low = 0f;
        float band = 0f;

        // Exact integer cycle counts over 2.0s for seamless looping arcane hum
        float f1 = 165.0f;
        float f2 = 330.0f;
        float f3 = 496.5f; // 993 cycles -> tense arcane shimmer beat
        float lfo = 4.0f;  // 8 cycles in 2s

        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float pulse = 0.78f + (0.22f * Mathf.Sin(CombatAudioWavWriter.TwoPi * lfo * t));

            float hum = (Mathf.Sin(CombatAudioWavWriter.TwoPi * f1 * t) * 0.45f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f2 * t) * 0.34f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f3 * t) * 0.22f);

            CombatAudioWavWriter.StepSvf(rng.NextSigned(), 1650f + (500f * pulse), 0.32f, ref low, ref band);
            raw[i] = (hum * pulse * 0.65f) + (band * 0.24f);
        }

        float[] looped = CombatAudioWavWriter.TrimSeamlessLoop(raw, targetSec);
        CombatAudioWavWriter.NormalizeAndSoftLimit(looped, 0.78f, false);
        return looped;
    }

    public static float[] BuildFocusLockSnap()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.24f);

        // Razor-sharp crystalline lock-on cue 0.11s before laser fire (i-frame dodge signal!)
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, 1760f, 0.20f, 0.90f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.015f, 2640f, 0.18f, 0.75f);
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 320f, 110f, 0.08f, 0.50f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.07f, 4600f, 3200f, 1800f, 0.25f, 0.35f, 0.45f, 4201u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.16f, 0.26f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.94f, true);
        return buf;
    }

    public static float[] BuildFocusBeamFire(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.70f);
        float pitchMult = 0.96f + (variant * 0.07f);

        // Explosive arcane beam blast: heavy low punch + high-energy FM laser sweep + crystal snap
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 195f * pitchMult, 44f, 0.48f, 0.95f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, 1040f * pitchMult, 0.40f, 0.55f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.58f, 3600f, 1450f, 420f, 0.15f, 0.48f, 0.80f, (uint)(4301 + (variant * 67)));

        int len = Mathf.RoundToInt(0.45f * CombatAudioWavWriter.SampleRate);
        float carrierPhase = 0f;
        float modPhase = 0f;
        for (int i = 0; i < len; i++)
        {
            float u = (float)i / len;
            float hz = Mathf.Lerp(820f, 170f, Mathf.Pow(u, 0.52f)) * pitchMult;
            modPhase = modPhase + (CombatAudioWavWriter.TwoPi * (hz * 2.02f) / CombatAudioWavWriter.SampleRate);
            carrierPhase = carrierPhase + (CombatAudioWavWriter.TwoPi * hz / CombatAudioWavWriter.SampleRate);
            float env = Mathf.Exp(-u * 3.6f);
            float beam = Mathf.Sin(carrierPhase + (Mathf.Sin(modPhase) * 1.8f * (1f - u)));
            buf[i] = buf[i] + (beam * env * 0.58f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.28f, 0.40f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.95f, true);
        return buf;
    }

    public static float[] BuildFocusChasingLoop()
    {
        float targetSec = 2.0f;
        float[] raw = CombatAudioWavWriter.CreateBuffer(targetSec + 0.40f);
        CombatAudioWavWriter.NoiseRng rng = new CombatAudioWavWriter.NoiseRng(4401u);
        float low = 0f;
        float band = 0f;

        float f1 = 110.0f;
        float f2 = 220.0f;
        float f3 = 331.5f;
        float modHz = 12.0f; // 24 cycles in 2s

        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float buzz = 0.85f + (0.15f * Mathf.Sin(CombatAudioWavWriter.TwoPi * modHz * t));

            float beamCore = (Mathf.Sin(CombatAudioWavWriter.TwoPi * f1 * t) * 0.42f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f2 * t) * 0.34f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f3 * t) * 0.26f);

            CombatAudioWavWriter.StepSvf(rng.NextSigned(), 2100f, 0.42f, ref low, ref band);
            raw[i] = (beamCore * buzz * 0.62f) + (band * 0.38f);
        }

        float[] looped = CombatAudioWavWriter.TrimSeamlessLoop(raw, targetSec);
        CombatAudioWavWriter.NormalizeAndSoftLimit(looped, 0.84f, false);
        return looped;
    }

    public static float[] BuildBloomCastAlert()
    {
        // Unmistakable 2D offscreen alert: eerie hollow forest-glass double chime + spore breath swell
        // Distinct mid-high pitch (587 Hz -> 440 Hz) cuts cleanly through melee swings & tinny speakers!
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.90f);

        // Chime 1 (D5 hollow arcane-wood bell)
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.00f, 587.33f, 0.48f, 0.82f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.00f, 293.66f, 0.25f, 0.48f, 4501u);

        // Chime 2 (A4 eerie descending answer 0.16s later)
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.16f, 440.00f, 0.68f, 0.90f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.16f, 220.00f, 0.32f, 0.52f, 4519u);

        // Breathy spore swell underneath
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.02f, 0.62f, 420f, 1380f, 640f, 0.45f, 0.35f, 0.46f, 4547u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.36f, 0.48f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }

    public static float[] BuildBloomEmerge(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.46f);
        float pitchMult = 0.94f + (variant * 0.10f);

        // Rising earthen bud pop + leafy unfurl
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.40f, 260f * pitchMult, 1250f * pitchMult, 540f * pitchMult, 0.52f, 0.45f, 0.80f, (uint)(4601 + (variant * 53)));

        int popStart = Mathf.RoundToInt(0.14f * CombatAudioWavWriter.SampleRate);
        int popLen = Mathf.RoundToInt(0.14f * CombatAudioWavWriter.SampleRate);
        float phase = 0f;
        for (int i = 0; i < popLen; i++)
        {
            int idx = popStart + i;
            if (idx >= buf.Length)
            {
                break;
            }
            float u = (float)i / popLen;
            float freq = Mathf.Lerp(210f, 690f, Mathf.Pow(u, 0.6f)) * pitchMult;
            phase = phase + (CombatAudioWavWriter.TwoPi * freq / CombatAudioWavWriter.SampleRate);
            float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.6f);
            buf[idx] = buf[idx] + (Mathf.Sin(phase) * env * 0.62f);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.20f, 0.32f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.88f, true);
        return buf;
    }

    public static float[] BuildVolatileArmBeep(int variant)
    {
        // Rapid 2-pip ascending arcane spore fuse warning matching the 0.26s arming fuse!
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.26f);
        float pitchMult = 0.97f + (variant * 0.06f);

        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.00f, 820f * pitchMult, 0.11f, 0.80f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.115f, 1240f * pitchMult, 0.13f, 0.95f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.12f, 0.22f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildVolatileExplode(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.46f);
        float pitchMult = 0.92f + (variant * 0.08f);

        // Tight punchy organic-arcane spore detonation
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 175f * pitchMult, 44f, 0.28f, 0.95f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 230f * pitchMult, 0.15f, 0.55f, (uint)(4701 + (variant * 43)));
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.36f, 2400f, 920f, 280f, 0.14f, 0.52f, 0.85f, (uint)(4751 + (variant * 37)));

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.24f, 0.34f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }

    public static float[] BuildRuneChargeLoop()
    {
        float targetSec = 2.0f;
        float[] raw = CombatAudioWavWriter.CreateBuffer(targetSec + 0.40f);
        CombatAudioWavWriter.NoiseRng rng = new CombatAudioWavWriter.NoiseRng(4801u);
        float low = 0f;
        float band = 0f;

        // Ominous trembling floor rune wave hum (integer cycles over 2.0s)
        float f1 = 82.5f;   // 165 cycles
        float f2 = 123.5f;  // 247 cycles
        float f3 = 247.0f;  // 494 cycles
        float throbHz = 3.0f; // 6 pulses in 2s

        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float throb = 0.68f + (0.32f * Mathf.Sin(CombatAudioWavWriter.TwoPi * throbHz * t));

            float hum = (Mathf.Sin(CombatAudioWavWriter.TwoPi * f1 * t) * 0.50f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f2 * t) * 0.32f)
                + (Mathf.Sin(CombatAudioWavWriter.TwoPi * f3 * t) * 0.20f);

            CombatAudioWavWriter.StepSvf(rng.NextSigned(), 680f + (420f * throb), 0.30f, ref low, ref band);
            raw[i] = (hum * throb * 0.68f) + (band * 0.25f);
        }

        float[] looped = CombatAudioWavWriter.TrimSeamlessLoop(raw, targetSec);
        CombatAudioWavWriter.NormalizeAndSoftLimit(looped, 0.80f, false);
        return looped;
    }

    public static float[] BuildCoreShockwaveBoom()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(1.40f);

        // Brief vacuum pull -> colossal concentric Core shockwave + bark shatter
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.055f, 350f, 1600f, 2200f, 0.85f, 0.45f, 0.45f, 4901u);

        float boomStart = 0.045f;
        CombatAudioWavWriter.AddSubImpact(buf, boomStart, 160f, 30f, 1.05f, 1.15f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, boomStart, 620f, 0.72f, 0.62f);
        CombatAudioWavWriter.AddWoodModalHit(buf, boomStart, 155f, 0.36f, 0.78f, 4919u);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, boomStart, 0.92f, 2600f, 760f, 160f, 0.12f, 0.50f, 0.92f, 4937u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.42f, 0.52f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.96f, true);
        return buf;
    }

    public static float[] BuildOuterRingBurst()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.98f);

        // Wide perimeter bloom-fire ring eruption
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 130f, 38f, 0.68f, 0.92f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.02f, 185f, 0.26f, 0.58f, 4961u);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.85f, 1900f, 880f, 210f, 0.18f, 0.48f, 0.98f, 4987u);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.01f, 480f, 0.52f, 0.36f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.36f, 0.46f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.94f, true);
        return buf;
    }
}
