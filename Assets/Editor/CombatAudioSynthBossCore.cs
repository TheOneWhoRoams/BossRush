using UnityEngine;

public static class CombatAudioSynthBossCore
{
    public static float[] BuildCoreCrit(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.68f);
        float pitchMult = 0.98f + (variant * 0.05f);

        // Signature arcane cyan glass weakpoint crit + meaty confirm punch
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 210f, 68f, 0.19f, 0.65f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, 740f * pitchMult, 0.62f, 0.85f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.018f, 1110f * pitchMult, 0.58f, 0.72f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.035f, 1850f * pitchMult, 0.45f, 0.48f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.09f, 4200f, 2900f, 1400f, 0.20f, 0.45f, 0.42f, (uint)(2101 + (variant * 37)));

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.30f, 0.42f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.94f, true);
        return buf;
    }

    public static float[] BuildBarkRetract()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.44f);
        // Rapid cascade of 4 bark slabs snapping back around the Core
        float[] times = new float[] { 0.00f, 0.055f, 0.115f, 0.18f };
        float[] freqs = new float[] { 245f, 215f, 190f, 160f };
        for (int i = 0; i < times.Length; i++)
        {
            CombatAudioWavWriter.AddWoodModalHit(buf, times[i], freqs[i], 0.16f, 0.65f + (i * 0.08f), (uint)(2201 + (i * 41)));
        }
        CombatAudioWavWriter.AddSubImpact(buf, 0.17f, 150f, 52f, 0.18f, 0.62f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.22f, 0.32f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildStaggerCollapse()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(1.45f);
        // Cracking timber collapse into massive trunk ground impact
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.00f, 140f, 0.28f, 0.65f, 2301u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.05f, 112f, 0.36f, 0.92f, 2309u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.11f, 210f, 0.25f, 0.68f, 2317u);
        CombatAudioWavWriter.AddSubImpact(buf, 0.02f, 128f, 32f, 0.85f, 1.05f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.02f, 0.72f, 950f, 420f, 140f, 0.16f, 0.60f, 0.78f, 2333u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.36f, 0.48f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.95f, true);
        return buf;
    }

    public static float[] BuildCoreBounce(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.40f);
        float baseFreq = 510f + (variant * 42f);

        // Glassy-stone hollow crystal ping-pong knock
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0f, baseFreq, 0.34f, 0.78f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 280f + (variant * 25f), 0.14f, 0.55f, (uint)(2401 + (variant * 67)));
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 185f, 72f, 0.11f, 0.45f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.24f, 0.36f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.90f, true);
        return buf;
    }

    public static float[] BuildPhase2Roar()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(2.15f);
        CombatAudioWavWriter.NoiseRng rng = new CombatAudioWavWriter.NoiseRng(2501u);

        // Organic wood-rending ancient tree bellow + splintering bark burst + earth tremor
        CombatAudioWavWriter.AddSubImpact(buf, 0.02f, 128f, 30f, 1.35f, 1.00f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.00f, 118f, 0.40f, 0.80f, 2511u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.09f, 152f, 0.38f, 0.72f, 2521u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.22f, 198f, 0.32f, 0.65f, 2539u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.38f, 134f, 0.36f, 0.58f, 2551u);

        // Deep formant-filtered noisy timber bellow (two throat/hollow-trunk resonances, no harsh synth buzz)
        float lowA = 0f;
        float bandA = 0f;
        float lowB = 0f;
        float bandB = 0f;
        float lowRumble = 0f;
        float bandRumble = 0f;
        float hornPhase = 0f;

        for (int i = 0; i < buf.Length; i++)
        {
            float t = (float)i / CombatAudioWavWriter.SampleRate;
            float u = (float)i / buf.Length;

            float swell = Mathf.Clamp01(t / 0.16f) * Mathf.Exp(-Mathf.Max(0f, u - 0.22f) * 2.4f);
            float grit = rng.NextSigned();

            // Lower hollow-trunk formant sweeping 260 -> 130 Hz
            float fA = Mathf.Lerp(275f, 125f, u) + (18f * Mathf.Sin(t * 28f));
            CombatAudioWavWriter.StepSvf(grit, fA, 0.24f, ref lowA, ref bandA);

            // Upper raspy splintering bark formant sweeping 880 -> 340 Hz
            float fB = Mathf.Lerp(920f, 320f, u);
            CombatAudioWavWriter.StepSvf(grit, fB, 0.35f, ref lowB, ref bandB);

            // Deep ground root tremor
            CombatAudioWavWriter.StepSvf(grit, 95f, 0.65f, ref lowRumble, ref bandRumble);

            // Subtle dark organic horn fundamental underneath
            float hornHz = Mathf.Lerp(66f, 44f, u);
            hornPhase = hornPhase + (CombatAudioWavWriter.TwoPi * hornHz / CombatAudioWavWriter.SampleRate);
            float horn = (Mathf.Sin(hornPhase) * 0.45f) + (Mathf.Sin(hornPhase * 1.5f) * 0.18f);

            float mixed = (bandA * 0.58f) + (bandB * 0.36f) + (lowRumble * 0.55f) + (horn * 0.32f);
            buf[i] = buf[i] + (mixed * swell * 0.92f);
        }

        // Faint corrupted crystal overtone at the crest of the roar
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.12f, 293.66f, 1.30f, 0.24f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.42f, 0.54f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.95f, true);
        return buf;
    }

    public static float[] BuildBossDeath()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(2.60f);

        // Shattering arcane Core + collapsing corrupted trunk
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.00f, 980f, 0.85f, 0.72f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.09f, 740f, 0.90f, 0.68f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.21f, 520f, 1.00f, 0.64f);
        CombatAudioWavWriter.AddArcaneCrystalChime(buf, 0.36f, 340f, 1.20f, 0.60f);

        CombatAudioWavWriter.AddWoodModalHit(buf, 0.14f, 145f, 0.45f, 0.75f, 2601u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.42f, 118f, 0.50f, 0.85f, 2617u);
        CombatAudioWavWriter.AddSubImpact(buf, 0.04f, 135f, 30f, 1.55f, 1.00f);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.12f, 1.50f, 1800f, 650f, 140f, 0.20f, 0.55f, 0.72f, 2633u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.45f, 0.55f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.94f, true);
        return buf;
    }

    public static float[] BuildVineCoilTelegraph(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.50f);
        float pitchMult = 0.95f + (variant * 0.08f);

        // Taut woody-thorn coil pull so Vine Lash is clearly heard before whipping
        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, 0.46f,
            340f * pitchMult, 1250f * pitchMult, 880f * pitchMult,
            0.78f, 0.28f, 0.85f, (uint)(2701 + (variant * 59))
        );
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.02f, 260f * pitchMult, 0.22f, 0.45f, (uint)(2731 + (variant * 29)));

        // Subtle sinister rising tension hum
        int len = buf.Length;
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float u = (float)i / len;
            float freq = Mathf.Lerp(175f, 410f, u * u) * pitchMult;
            phase = phase + (CombatAudioWavWriter.TwoPi * freq / CombatAudioWavWriter.SampleRate);
            float env = Mathf.Sin(u * Mathf.PI) * 0.32f;
            buf[i] = buf[i] + (Mathf.Sin(phase) * env);
        }

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.20f, 0.30f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.88f, true);
        return buf;
    }

    public static float[] BuildVineWhip(int variant)
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.34f);
        float pitchMult = 0.93f + (variant * 0.07f);

        // Fast sweeping air lash climaxing in a sharp thorny whip crack
        CombatAudioWavWriter.AddBandpassNoiseSweep(
            buf, 0f, 0.26f,
            520f * pitchMult, 3100f * pitchMult, 780f * pitchMult,
            0.34f, 0.42f, 0.92f, (uint)(2801 + (variant * 73))
        );
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.085f, 520f * pitchMult, 0.11f, 0.78f, (uint)(2843 + (variant * 31)));
        CombatAudioWavWriter.AddSubImpact(buf, 0.08f, 220f * pitchMult, 72f, 0.14f, 0.52f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.22f, 0.34f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.94f, true);
        return buf;
    }

    public static float[] BuildTrunkSlamImpact()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.95f);

        // Colossal timber slam into stone floor (strong mid-range crack + deep sub-boom)
        CombatAudioWavWriter.AddSubImpact(buf, 0f, 145f, 34f, 0.72f, 1.05f);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0f, 132f, 0.34f, 0.92f, 2901u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.025f, 240f, 0.22f, 0.65f, 2917u);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.48f, 1600f, 520f, 160f, 0.14f, 0.55f, 0.80f, 2939u);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.35f, 0.46f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.95f, true);
        return buf;
    }

    public static float[] BuildRootSweepWindup()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(0.75f);

        // Grinding underground earth & emerging gnarled roots
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 0.72f, 130f, 440f, 260f, 0.65f, 0.50f, 0.90f, 3001u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.08f, 165f, 0.24f, 0.52f, 3019u);
        CombatAudioWavWriter.AddWoodModalHit(buf, 0.26f, 195f, 0.24f, 0.58f, 3037u);
        CombatAudioWavWriter.AddSubImpact(buf, 0.05f, 95f, 52f, 0.58f, 0.62f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.26f, 0.36f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.88f, true);
        return buf;
    }

    public static float[] BuildRootSweepWhoosh()
    {
        float[] buf = CombatAudioWavWriter.CreateBuffer(1.25f);

        // Massive 360-degree low heavy-timber sweep across the stone arena
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0f, 1.20f, 190f, 760f, 210f, 0.46f, 0.45f, 1.00f, 3101u);
        CombatAudioWavWriter.AddBandpassNoiseSweep(buf, 0.12f, 0.95f, 480f, 1420f, 380f, 0.44f, 0.62f, 0.52f, 3121u);
        CombatAudioWavWriter.AddSubImpact(buf, 0.04f, 115f, 46f, 0.85f, 0.55f);

        CombatAudioWavWriter.ApplyStoneArenaReverb(buf, 0.30f, 0.40f);
        CombatAudioWavWriter.NormalizeAndSoftLimit(buf, 0.92f, true);
        return buf;
    }
}
