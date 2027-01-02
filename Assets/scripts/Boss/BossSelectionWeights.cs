using System;
using UnityEngine;

[Serializable]
public class BossSelectionWeights
{
    [Header("Mode")]
    public bool useWeightedSelection = true;

    [Header("Per-Attack Base Weights")]
    [Min(0f)] public float vineLashWeight = 1.30f;
    [Min(0f)] public float rootSweepWeight = 1.05f;
    [Min(0f)] public float focusLensWeight = 1.00f;
    [Min(0f)] public float glyphRuptureWeight = 0.85f;
    [Min(0f)] public float bloomWeight = 0.45f;
    [Min(0f)] public float radialShockwaveWeight = 0.90f;
    [Min(0f)] public float roundRobinBeamsWeight = 0.95f;
    [Min(0f)] public float buzzsawCoreWeight = 0.95f;

    [Header("Crystalline Warden Base Weights")]
    [Min(0f)] public float wardenSpearRushWeight = 1.25f;
    [Min(0f)] public float wardenTwinSwordCrossWeight = 1.35f;
    [Min(0f)] public float wardenJavelinThrowWeight = 1.15f;
    [Min(0f)] public float wardenCavalryChargeWeight = 0.95f;
    [Min(0f)] public float wardenReflectedLaserWeight = 1.20f;
    [Min(0f)] public float wardenShardAssaultWeight = 1.05f;
    [Min(0f)] public float wardenAscensionWeight = 0.85f;
    [Min(0f)] public float wardenFinalMeasureWeight = 0.80f;

    [Header("Priority & Anti-Spam")]
    [Range(0.1f, 1.0f)] public float priorityRankFalloff = 0.78f;
    [Range(0f, 1.0f)] public float consecutiveRepeatMultiplier = 0.20f;
    [Range(0f, 1.0f)] public float bloomActiveHazardMultiplier = 0.15f;
    [Min(1)] public int bloomHardSuppressVolatileCount = 3;
    [Min(1)] public int bloomHardSuppressMineCount = 4;

    public float GetBaseWeight(BossCommandType commandType)
    {
        if (commandType == BossCommandType.VineLashCombo)
        {
            return ClampNonNegative(vineLashWeight);
        }

        if (commandType == BossCommandType.RootSweep)
        {
            return ClampNonNegative(rootSweepWeight);
        }

        if (commandType == BossCommandType.FocusLens)
        {
            return ClampNonNegative(focusLensWeight);
        }

        if (commandType == BossCommandType.GlyphRupture)
        {
            return ClampNonNegative(glyphRuptureWeight);
        }

        if (commandType == BossCommandType.Bloom)
        {
            return ClampNonNegative(bloomWeight);
        }

        if (commandType == BossCommandType.RoundRobinBeams)
        {
            return ClampNonNegative(roundRobinBeamsWeight);
        }

        if (commandType == BossCommandType.BuzzsawCore)
        {
            return ClampNonNegative(buzzsawCoreWeight);
        }

        if (commandType == BossCommandType.WardenSpearRush)
        {
            return ClampNonNegative(wardenSpearRushWeight);
        }

        if (commandType == BossCommandType.WardenTwinSwordCross)
        {
            return ClampNonNegative(wardenTwinSwordCrossWeight);
        }

        if (commandType == BossCommandType.WardenJavelinThrow)
        {
            return ClampNonNegative(wardenJavelinThrowWeight);
        }

        if (commandType == BossCommandType.WardenCavalryCharge)
        {
            return ClampNonNegative(wardenCavalryChargeWeight);
        }

        if (commandType == BossCommandType.WardenReflectedLaser)
        {
            return ClampNonNegative(wardenReflectedLaserWeight);
        }

        if (commandType == BossCommandType.WardenShardAssault)
        {
            return ClampNonNegative(wardenShardAssaultWeight);
        }

        if (commandType == BossCommandType.WardenAscension)
        {
            return ClampNonNegative(wardenAscensionWeight);
        }

        if (commandType == BossCommandType.WardenFinalMeasure)
        {
            return ClampNonNegative(wardenFinalMeasureWeight);
        }

        return ClampNonNegative(radialShockwaveWeight);
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value;
    }
}
