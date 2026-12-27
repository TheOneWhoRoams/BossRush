using System;
using System.Collections.Generic;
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

public class BossRuleSelector
{
    private const int InitialCandidateCapacity = 16;

    private readonly List<ConditionalCommand> _eligibleRules;
    private readonly List<float> _eligibleWeights;

    public BossRuleSelector()
    {
        _eligibleRules = new List<ConditionalCommand>(InitialCandidateCapacity);
        _eligibleWeights = new List<float>(InitialCandidateCapacity);
    }

    public ConditionalCommand SelectRule(
        List<ConditionalCommand> compiledRules,
        BossContext context,
        float currentTime,
        bool useEnragedRulesOnly,
        BossSelectionWeights weights,
        bool hasLastCommand,
        BossCommandType lastCommandType)
    {
        if (compiledRules == null || compiledRules.Count == 0)
        {
            return null;
        }

        bool useWeighted = true;
        if (weights != null && weights.useWeightedSelection == false)
        {
            useWeighted = false;
        }

        if (useWeighted == false)
        {
            return SelectStrictPriority(compiledRules, context, currentTime, useEnragedRulesOnly);
        }

        _eligibleRules.Clear();
        _eligibleWeights.Clear();

        float totalWeight = 0f;
        int phaseRank = 0;

        for (int i = 0; i < compiledRules.Count; i++)
        {
            ConditionalCommand rule = compiledRules[i];
            if (rule == null)
            {
                continue;
            }

            if (IsRuleInActivePhase(rule, useEnragedRulesOnly) == false)
            {
                continue;
            }

            int currentRank = phaseRank;
            phaseRank = phaseRank + 1;

            if (rule.CanExecute(context, currentTime) == false)
            {
                continue;
            }

            float ruleWeight = ComputeRuleWeight(
                rule,
                currentRank,
                context,
                weights,
                hasLastCommand,
                lastCommandType
            );

            if (ruleWeight <= 0f)
            {
                continue;
            }

            _eligibleRules.Add(rule);
            _eligibleWeights.Add(ruleWeight);
            totalWeight = totalWeight + ruleWeight;
        }

        int eligibleCount = _eligibleRules.Count;
        if (eligibleCount == 0 || totalWeight <= 0f)
        {
            return null;
        }

        if (eligibleCount == 1)
        {
            return _eligibleRules[0];
        }

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < eligibleCount; i++)
        {
            cumulative = cumulative + _eligibleWeights[i];
            if (roll <= cumulative)
            {
                return _eligibleRules[i];
            }
        }

        return _eligibleRules[eligibleCount - 1];
    }

    public float EvaluateRuleWeightPreview(
        ConditionalCommand rule,
        int phaseRank,
        BossContext context,
        BossSelectionWeights weights,
        bool hasLastCommand,
        BossCommandType lastCommandType)
    {
        return ComputeRuleWeight(rule, phaseRank, context, weights, hasLastCommand, lastCommandType);
    }

    private ConditionalCommand SelectStrictPriority(
        List<ConditionalCommand> compiledRules,
        BossContext context,
        float currentTime,
        bool useEnragedRulesOnly)
    {
        for (int i = 0; i < compiledRules.Count; i++)
        {
            ConditionalCommand rule = compiledRules[i];
            if (rule == null)
            {
                continue;
            }

            if (IsRuleInActivePhase(rule, useEnragedRulesOnly) == false)
            {
                continue;
            }

            if (rule.CanExecute(context, currentTime) == true)
            {
                return rule;
            }
        }

        return null;
    }

    private bool IsRuleInActivePhase(ConditionalCommand rule, bool useEnragedRulesOnly)
    {
        if (useEnragedRulesOnly == true)
        {
            if (rule.RequiredPhase != BossRulePhase.EnragedOnly)
            {
                return false;
            }

            return true;
        }

        if (rule.RequiredPhase == BossRulePhase.EnragedOnly)
        {
            return false;
        }

        return true;
    }

    private float ComputeRuleWeight(
        ConditionalCommand rule,
        int phaseRank,
        BossContext context,
        BossSelectionWeights weights,
        bool hasLastCommand,
        BossCommandType lastCommandType)
    {
        if (rule == null)
        {
            return 0f;
        }

        float baseWeight = 1.0f;
        float falloff = 0.78f;
        float repeatMultiplier = 0.20f;

        if (weights != null)
        {
            baseWeight = weights.GetBaseWeight(rule.CommandType);
            falloff = Mathf.Clamp(weights.priorityRankFalloff, 0.1f, 1.0f);
            repeatMultiplier = Mathf.Clamp01(weights.consecutiveRepeatMultiplier);
        }

        if (baseWeight <= 0f)
        {
            return 0f;
        }

        float rankMultiplier = ComputeRankMultiplier(phaseRank, falloff);
        float weight = baseWeight * rankMultiplier;

        if (hasLastCommand == true && rule.CommandType == lastCommandType)
        {
            weight = weight * repeatMultiplier;
        }

        if (rule.CommandType == BossCommandType.Bloom)
        {
            float bloomHazardMult = ComputeBloomHazardMultiplier(rule.AttackModifier, context, weights);
            weight = weight * bloomHazardMult;
        }

        if (weight < 0f)
        {
            return 0f;
        }

        return weight;
    }

    private float ComputeRankMultiplier(int phaseRank, float falloff)
    {
        if (phaseRank <= 0 || falloff >= 0.999f)
        {
            return 1f;
        }

        float multiplier = 1f;
        for (int i = 0; i < phaseRank; i++)
        {
            multiplier = multiplier * falloff;
        }

        return multiplier;
    }

    private float ComputeBloomHazardMultiplier(
        BossAttackModifier modifier,
        BossContext context,
        BossSelectionWeights weights)
    {
        if (context == null)
        {
            return 1f;
        }

        float activeHazardMult = 0.15f;
        int volatileHardCap = 3;
        int mineHardCap = 4;

        if (weights != null)
        {
            activeHazardMult = Mathf.Clamp01(weights.bloomActiveHazardMultiplier);
            volatileHardCap = weights.bloomHardSuppressVolatileCount;
            mineHardCap = weights.bloomHardSuppressMineCount;
            if (volatileHardCap < 1)
            {
                volatileHardCap = 1;
            }
            if (mineHardCap < 1)
            {
                mineHardCap = 1;
            }
        }

        BossVolatilePool volatilePool = context.VolatilePool;
        BossBloomVariantHazards variantHazards = context.BloomVariantHazards;

        int activeVolatiles = 0;
        if (volatilePool != null)
        {
            activeVolatiles = volatilePool.ActiveCount;
        }

        int activeMines = 0;
        bool hasPursuitOrb = false;
        if (variantHazards != null)
        {
            activeMines = variantHazards.ActiveMineCount;
            hasPursuitOrb = variantHazards.HasActivePursuitOrb;
        }

        if (modifier == BossAttackModifier.Bloom_PursuitOrb)
        {
            if (hasPursuitOrb == true)
            {
                return 0f;
            }

            if (activeVolatiles > 0 || activeMines > 0)
            {
                return activeHazardMult;
            }

            return 1f;
        }

        if (modifier == BossAttackModifier.Bloom_Minefield)
        {
            if (activeMines >= mineHardCap)
            {
                return 0f;
            }

            if (activeMines > 0)
            {
                return activeHazardMult;
            }

            return 1f;
        }

        // Base Bloom and Staggered Bloom spawn homing volatiles
        if (activeVolatiles >= volatileHardCap)
        {
            return 0f;
        }

        if (activeVolatiles > 0)
        {
            return activeHazardMult;
        }

        return 1f;
    }
}
