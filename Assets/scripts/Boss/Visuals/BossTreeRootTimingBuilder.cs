using UnityEngine;

public static class BossTreeRootTimingBuilder
{
    public static float ComputeRandomizedTimings(
        Transform[] enrageOffshoots,
        int[] enrageOffshootGenerations,
        int[] enrageOffshootRootGroups,
        int[] enrageOffshootParentIndices,
        float[] enrageOffshootDistNorms,
        float[] enrageOffshootAttachFractions,
        float[] enrageOffshootDelays,
        float[] enrageOffshootGrowDurations,
        float[] rootSpeedBiases,
        float cascadeSpreadDuration,
        float gen2WaveOffset,
        float gen3WaveOffset,
        float minTendrilGrowDuration,
        float maxTendrilGrowDuration,
        float maxTendrilStartJitter,
        float minRootSpeedBias,
        float maxRootSpeedBias)
    {
        if (enrageOffshoots == null || enrageOffshoots.Length == 0)
        {
            return 1.5f;
        }

        float safeMinBias = Mathf.Max(0.35f, minRootSpeedBias);
        float safeMaxBias = Mathf.Max(safeMinBias, maxRootSpeedBias);
        for (int r = 0; r < rootSpeedBiases.Length; r++)
        {
            rootSpeedBiases[r] = UnityEngine.Random.Range(safeMinBias, safeMaxBias);
        }

        float safeMinDur = Mathf.Max(0.25f, minTendrilGrowDuration);
        float safeMaxDur = Mathf.Max(safeMinDur, maxTendrilGrowDuration);
        float safeJitter = Mathf.Max(0f, maxTendrilStartJitter);
        float spread = Mathf.Max(0.4f, cascadeSpreadDuration);

        AssignGen1Timings(
            enrageOffshoots.Length,
            enrageOffshootGenerations,
            enrageOffshootRootGroups,
            enrageOffshootDistNorms,
            enrageOffshootDelays,
            enrageOffshootGrowDurations,
            rootSpeedBiases,
            safeMinDur,
            safeMaxDur,
            safeJitter,
            spread
        );

        AssignChildGenTimings(
            2,
            enrageOffshoots.Length,
            enrageOffshootGenerations,
            enrageOffshootRootGroups,
            enrageOffshootParentIndices,
            enrageOffshootDistNorms,
            enrageOffshootAttachFractions,
            enrageOffshootDelays,
            enrageOffshootGrowDurations,
            rootSpeedBiases,
            safeMinDur,
            safeMaxDur,
            spread,
            gen2WaveOffset,
            0.90f,
            0.95f,
            0.85f,
            1.20f
        );

        AssignChildGenTimings(
            3,
            enrageOffshoots.Length,
            enrageOffshootGenerations,
            enrageOffshootRootGroups,
            enrageOffshootParentIndices,
            enrageOffshootDistNorms,
            enrageOffshootAttachFractions,
            enrageOffshootDelays,
            enrageOffshootGrowDurations,
            rootSpeedBiases,
            safeMinDur,
            safeMaxDur,
            spread,
            gen3WaveOffset,
            0.85f,
            0.90f,
            0.80f,
            1.15f
        );

        float maxEnd = 1.5f;
        for (int i = 0; i < enrageOffshoots.Length; i++)
        {
            float endTime = enrageOffshootDelays[i] + enrageOffshootGrowDurations[i];
            if (endTime > maxEnd)
            {
                maxEnd = endTime;
            }
        }

        return maxEnd;
    }

    private static void AssignGen1Timings(
        int count,
        int[] generations,
        int[] rootGroups,
        float[] distNorms,
        float[] delays,
        float[] durations,
        float[] rootSpeedBiases,
        float safeMinDur,
        float safeMaxDur,
        float safeJitter,
        float spread)
    {
        for (int i = 0; i < count; i++)
        {
            if (generations[i] != 1)
            {
                continue;
            }

            float bias = rootSpeedBiases[rootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur, safeMaxDur) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur, safeMaxDur * 1.25f);
            float jitter = UnityEngine.Random.Range(0f, safeJitter);

            delays[i] = (distNorms[i] * spread * bias) + jitter;
            durations[i] = clampedDur;
        }
    }

    private static void AssignChildGenTimings(
        int generation,
        int count,
        int[] generations,
        int[] rootGroups,
        int[] parentIndices,
        float[] distNorms,
        float[] attachFractions,
        float[] delays,
        float[] durations,
        float[] rootSpeedBiases,
        float safeMinDur,
        float safeMaxDur,
        float spread,
        float fallbackWaveOffset,
        float rangeMinScale,
        float rangeMaxScale,
        float clampMinScale,
        float clampMaxScale)
    {
        for (int i = 0; i < count; i++)
        {
            if (generations[i] != generation)
            {
                continue;
            }

            float bias = rootSpeedBiases[rootGroups[i]];
            float rawDur = UnityEngine.Random.Range(safeMinDur * rangeMinScale, safeMaxDur * rangeMaxScale) * bias;
            float clampedDur = Mathf.Clamp(rawDur, safeMinDur * clampMinScale, safeMaxDur * clampMaxScale);
            durations[i] = clampedDur;

            int parentIdx = parentIndices[i];
            if (parentIdx >= 0)
            {
                delays[i] = delays[parentIdx] + (durations[parentIdx] * attachFractions[i]);
            }
            else
            {
                delays[i] = (distNorms[i] * spread) + fallbackWaveOffset;
            }
        }
    }
}
