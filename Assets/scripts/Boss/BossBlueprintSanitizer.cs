using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class BossBlueprintSanitizer
{
    public const int MaxBlueprintBytes = 131072;
    public const int MaxBlueprintNameLength = 48;
    public const int MaxIdLength = 40;
    public const int MaxRulesCount = 64;
    public const int MaxGraphBlocksCount = 128;
    public const int MaxGraphLinksCount = 256;
    public const int MaxBurstDelayCount = 3;

    private const float MinRecovery = 0.50f;
    private const float MaxRecovery = 2.50f;
    private const float MinPoiseDamage = 20f;
    private const float MaxPoiseDamage = 140f;
    private const float MinKnockbackForce = 4f;
    private const float MaxKnockbackForce = 32f;
    private const float MinKnockbackUpward = 1f;
    private const float MaxKnockbackUpward = 10f;
    private const float MinBurstDelay = 0.25f;
    private const float MaxBurstDelay = 2.00f;
    private const float MaxUiCoordinate = 4000f;

    public static void SanitizeInPlace(BossBlueprintData blueprint, bool enforceCombatBudget)
    {
        if (blueprint == null) { return; }

        blueprint.blueprintName = SanitizeText(blueprint.blueprintName, MaxBlueprintNameLength, "Untitled Boss");
        blueprint.bossArchetype = SanitizeArchetype(blueprint.bossArchetype);
        blueprint.enrageModifier = SanitizeEnrageModifier(blueprint.enrageModifier);
        blueprint.healPunishMode = SanitizeHealPunishMode(blueprint.healPunishMode);
        blueprint.paceMode = SanitizePaceMode(blueprint.paceMode);

        BossRulePresets presets = new BossRulePresets();
        presets.SetActiveArchetype(blueprint.bossArchetype);

        float safeRatio = SanitizeFloat(blueprint.enrageHealthRatio, 0.5f, 0f, 1f);
        blueprint.enrageHealthRatio = presets.GetEnrageThresholdValue(presets.GetEnrageThresholdIndex(safeRatio));

        if (blueprint.rules == null) { blueprint.rules = new List<BossRuleData>(); }
        if (blueprint.graphBlocks == null) { blueprint.graphBlocks = new List<BossGraphBlockData>(); }
        if (blueprint.graphLinks == null) { blueprint.graphLinks = new List<BossGraphLinkData>(); }

        TrimListToMax(blueprint.graphBlocks, MaxGraphBlocksCount);
        TrimListToMax(blueprint.graphLinks, MaxGraphLinksCount);
        TrimListToMax(blueprint.rules, MaxRulesCount);

        SanitizeGraphBlocks(blueprint.graphBlocks, blueprint.bossArchetype, presets);
        SanitizeGraphLinks(blueprint.graphLinks);

        if (blueprint.graphBlocks.Count > 0)
        {
            // Keep combat rules authoritatively derived from the visible node graph
            BossGraphCompiler.Compile(blueprint, presets);
            TrimListToMax(blueprint.rules, MaxRulesCount);
        }

        SanitizeRules(blueprint.rules, blueprint.bossArchetype, presets);
        RecalculateAuthoritativeBudgets(blueprint, presets);

        if (enforceCombatBudget == true)
        {
            EnforcePhaseBudgets(blueprint, presets);
        }
    }

    public static bool IsWithinLegalThreatBudget(BossBlueprintData blueprint, out string violationReason)
    {
        violationReason = "";
        if (blueprint == null)
        {
            violationReason = "Blueprint is null.";
            return false;
        }

        int baseCost = blueprint.CalculateBaseThreatCost();
        if (baseCost > blueprint.maxThreatBudget)
        {
            violationReason = "Phase 1 threat (" + baseCost.ToString() + ") exceeds legal budget (" + blueprint.maxThreatBudget.ToString() + ").";
            return false;
        }

        if (blueprint.enrageHealthRatio > 0.001f)
        {
            int enrageCost = blueprint.CalculateEnrageTotalThreatCost();
            if (enrageCost > blueprint.maxEnrageThreatBudget)
            {
                violationReason = "Phase 2 threat (" + enrageCost.ToString() + ") exceeds legal budget (" + blueprint.maxEnrageThreatBudget.ToString() + ").";
                return false;
            }
        }

        return true;
    }

    public static string SanitizeText(string raw, int maxLength, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw) == true) { return fallback; }

        StringBuilder sb = new StringBuilder(Mathf.Min(raw.Length, maxLength));
        for (int i = 0; i < raw.Length; i++)
        {
            if (sb.Length >= maxLength) { break; }
            char c = raw[i];
            if (c < 32 || c == 127 || c == '<' || c == '>') { continue; }
            sb.Append(c);
        }

        string cleaned = sb.ToString().Trim();
        if (string.IsNullOrEmpty(cleaned) == true) { return fallback; }
        return cleaned;
    }

    private static void SanitizeGraphBlocks(List<BossGraphBlockData> blocks, BossArchetypeId archetype, BossRulePresets presets)
    {
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            BossGraphBlockData block = blocks[i];
            if (block == null) { blocks.RemoveAt(i); continue; }

            block.blockId = SanitizeText(block.blockId, MaxIdLength, "block_" + (i + 1).ToString());
            if (block.blockType != BossGraphBlockType.Condition && block.blockType != BossGraphBlockType.Action && block.blockType != BossGraphBlockType.Modifier)
            {
                block.blockType = BossGraphBlockType.Action;
            }

            block.rulePhase = SanitizePhase(block.rulePhase);
            block.uiPosX = SanitizeFloat(block.uiPosX, 0f, -MaxUiCoordinate, MaxUiCoordinate);
            block.uiPosY = SanitizeFloat(block.uiPosY, 0f, -MaxUiCoordinate, MaxUiCoordinate);
            block.conditionType = SanitizeConditionForPhase(block.conditionType, block.rulePhase);
            block.conditionThreshold = presets.GetRangeValue(presets.GetRangeIndex(SanitizeFloat(block.conditionThreshold, 12f, 0f, 100f)));
            block.commandType = BossArchetypeCatalog.SanitizeCommandForArchetype(archetype, block.commandType);
            block.windupDuration = presets.GetWindupValue(presets.GetWindupIndex(SanitizeFloat(block.windupDuration, 1.2f, 0f, 10f)));
            block.recoveryDuration = SanitizeFloat(block.recoveryDuration, 1.0f, MinRecovery, MaxRecovery);
            block.cooldownDuration = presets.GetCooldownValue(presets.GetCooldownIndex(SanitizeFloat(block.cooldownDuration, 4.5f, 0f, 30f)));
            block.damage = presets.GetDamageValue(presets.GetDamageIndex(SanitizeFloat(block.damage, 25f, 0f, 200f)));
            block.radius = presets.GetRadiusValue(presets.GetRadiusIndex(SanitizeFloat(block.radius, 10f, 0f, 50f)));
            block.poiseDamage = SanitizeFloat(block.poiseDamage, 90f, MinPoiseDamage, MaxPoiseDamage);
            block.knockbackForce = SanitizeFloat(block.knockbackForce, 16f, MinKnockbackForce, MaxKnockbackForce);
            block.knockbackUpwardForce = SanitizeFloat(block.knockbackUpwardForce, 5f, MinKnockbackUpward, MaxKnockbackUpward);
            block.customBurstDelays = SanitizeBurstDelays(block.customBurstDelays);

            if (block.blockType != BossGraphBlockType.Modifier && presets.ModifierCatalog != null)
            {
                block.attackModifier = presets.ModifierCatalog.SanitizeModifierForCommand(block.commandType, block.attackModifier);
            }
        }
    }

    private static void SanitizeGraphLinks(List<BossGraphLinkData> links)
    {
        for (int i = links.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = links[i];
            if (link == null) { links.RemoveAt(i); continue; }

            link.fromBlockId = SanitizeText(link.fromBlockId, MaxIdLength, "");
            link.toBlockId = SanitizeText(link.toBlockId, MaxIdLength, "");
            if (string.IsNullOrEmpty(link.fromBlockId) == true || string.IsNullOrEmpty(link.toBlockId) == true)
            {
                links.RemoveAt(i);
                continue;
            }

            if (link.linkKind != BossGraphLinkKind.ConditionToAction && link.linkKind != BossGraphLinkKind.ActionToModifier)
            {
                links.RemoveAt(i);
            }
        }
    }

    private static void SanitizeRules(List<BossRuleData> rules, BossArchetypeId archetype, BossRulePresets presets)
    {
        for (int i = rules.Count - 1; i >= 0; i--)
        {
            BossRuleData rule = rules[i];
            if (rule == null) { rules.RemoveAt(i); continue; }

            rule.nodeId = SanitizeText(rule.nodeId, MaxIdLength, "node_" + (i + 1).ToString());
            rule.nextNodeId = SanitizeText(rule.nextNodeId, MaxIdLength, "");
            rule.uiPosX = SanitizeFloat(rule.uiPosX, 0f, -MaxUiCoordinate, MaxUiCoordinate);
            rule.uiPosY = SanitizeFloat(rule.uiPosY, 0f, -MaxUiCoordinate, MaxUiCoordinate);

            rule.rulePhase = SanitizePhase(rule.rulePhase);
            rule.conditionType = SanitizeConditionForPhase(rule.conditionType, rule.rulePhase);
            rule.conditionThreshold = presets.GetRangeValue(presets.GetRangeIndex(SanitizeFloat(rule.conditionThreshold, 12f, 0f, 100f)));
            rule.commandType = BossArchetypeCatalog.SanitizeCommandForArchetype(archetype, rule.commandType);

            if (presets.ModifierCatalog != null)
            {
                rule.attackModifier = presets.ModifierCatalog.SanitizeModifierForCommand(rule.commandType, rule.attackModifier);
            }
            else
            {
                rule.attackModifier = BossAttackModifier.None;
            }

            rule.windupDuration = presets.GetWindupValue(presets.GetWindupIndex(SanitizeFloat(rule.windupDuration, 1.2f, 0f, 10f)));
            rule.recoveryDuration = SanitizeFloat(rule.recoveryDuration, 1.0f, MinRecovery, MaxRecovery);
            if (rule.commandType == BossCommandType.WardenAscension || rule.commandType == BossCommandType.WardenFinalMeasure)
            {
                rule.cooldownDuration = SanitizeFloat(rule.cooldownDuration, 26.0f, 16.0f, 36.0f);
            }
            else
            {
                rule.cooldownDuration = presets.GetCooldownValue(presets.GetCooldownIndex(SanitizeFloat(rule.cooldownDuration, 4.5f, 0f, 30f)));
            }
            rule.damage = presets.GetDamageValue(presets.GetDamageIndex(SanitizeFloat(rule.damage, 25f, 0f, 200f)));
            rule.radius = presets.GetRadiusValue(presets.GetRadiusIndex(SanitizeFloat(rule.radius, 10f, 0f, 50f)));
            rule.poiseDamage = SanitizeFloat(rule.poiseDamage, 90f, MinPoiseDamage, MaxPoiseDamage);
            rule.knockbackForce = SanitizeFloat(rule.knockbackForce, 16f, MinKnockbackForce, MaxKnockbackForce);
            rule.knockbackUpwardForce = SanitizeFloat(rule.knockbackUpwardForce, 5f, MinKnockbackUpward, MaxKnockbackUpward);
            rule.customBurstDelays = SanitizeBurstDelays(rule.customBurstDelays);
            rule.threatCost = presets.CalculateThreatCost(rule);
        }
    }

    private static void RecalculateAuthoritativeBudgets(BossBlueprintData blueprint, BossRulePresets presets)
    {
        blueprint.maxThreatBudget = presets.GetBaseThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);
        blueprint.maxEnrageThreatBudget = presets.GetEnrageThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);
        blueprint.enrageThreatCost = presets.CalculateEnrageThreatCost(blueprint);
        blueprint.healPunishThreatCost = presets.CalculateHealPunishThreatCost(blueprint);
    }

    private static void EnforcePhaseBudgets(BossBlueprintData blueprint, BossRulePresets presets)
    {
        TrimPhaseRulesToCap(blueprint.rules, BossRulePhase.Always, blueprint.maxThreatBudget, blueprint.healPunishThreatCost);
        if (blueprint.CalculateBaseThreatCost() > blueprint.maxThreatBudget)
        {
            blueprint.healPunishMode = BossHealPunishMode.Off;
            blueprint.healPunishThreatCost = 0;
        }

        if (blueprint.enrageHealthRatio > 0.001f)
        {
            TrimPhaseRulesToCap(blueprint.rules, BossRulePhase.EnragedOnly, blueprint.maxEnrageThreatBudget, blueprint.enrageThreatCost);
            if (blueprint.CalculateEnrageTotalThreatCost() > blueprint.maxEnrageThreatBudget)
            {
                blueprint.enrageModifier = BossEnrageModifier.None;
                blueprint.enrageThreatCost = 0;
            }
        }
    }

    private static void TrimPhaseRulesToCap(List<BossRuleData> rules, BossRulePhase phase, int cap, int fixedPhaseCost)
    {
        int runningCost = fixedPhaseCost;
        for (int i = 0; i < rules.Count; i++)
        {
            BossRuleData rule = rules[i];
            if (rule != null && rule.rulePhase == phase && rule.threatCost > 0)
            {
                runningCost = runningCost + rule.threatCost;
            }
        }

        for (int i = rules.Count - 1; i >= 0 && runningCost > cap; i--)
        {
            BossRuleData rule = rules[i];
            if (rule != null && rule.rulePhase == phase)
            {
                if (rule.threatCost > 0) { runningCost = runningCost - rule.threatCost; }
                rules.RemoveAt(i);
            }
        }
    }

    private static float[] SanitizeBurstDelays(float[] raw)
    {
        if (raw == null || raw.Length == 0) { return new float[] { 0.58f, 1.18f }; }

        int count = raw.Length;
        if (count > MaxBurstDelayCount) { count = MaxBurstDelayCount; }

        float[] clean = new float[count];
        for (int i = 0; i < count; i++)
        {
            clean[i] = SanitizeFloat(raw[i], 0.58f, MinBurstDelay, MaxBurstDelay);
        }
        return clean;
    }

    private static float SanitizeFloat(float value, float fallback, float min, float max)
    {
        if (float.IsNaN(value) == true || float.IsInfinity(value) == true) { return fallback; }
        if (value < min) { return min; }
        if (value > max) { return max; }
        return value;
    }

    private static BossArchetypeId SanitizeArchetype(BossArchetypeId candidate)
    {
        List<BossArchetypeDefinition> all = BossArchetypeCatalog.GetAll();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].Id == candidate) { return candidate; }
        }
        return BossArchetypeId.CorruptedTree;
    }

    private static BossRulePhase SanitizePhase(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly) { return BossRulePhase.EnragedOnly; }
        return BossRulePhase.Always;
    }

    private static BossConditionType SanitizeConditionForPhase(BossConditionType cond, BossRulePhase phase)
    {
        if (cond == BossConditionType.PlayerDistanceLessThan
            || cond == BossConditionType.PlayerDistanceGreaterThan
            || cond == BossConditionType.MirrorIsActive)
        {
            return cond;
        }

        if (cond == BossConditionType.OnFightStart && phase == BossRulePhase.Always)
        {
            return cond;
        }

        if (cond == BossConditionType.OnEnrage && phase == BossRulePhase.EnragedOnly)
        {
            return cond;
        }

        return BossConditionType.PlayerDistanceLessThan;
    }

    private static BossEnrageModifier SanitizeEnrageModifier(BossEnrageModifier mod)
    {
        if (mod == BossEnrageModifier.FasterCooldowns || mod == BossEnrageModifier.FasterWindups || mod == BossEnrageModifier.Relentless) { return mod; }
        return BossEnrageModifier.None;
    }

    private static BossHealPunishMode SanitizeHealPunishMode(BossHealPunishMode mode)
    {
        if (mode == BossHealPunishMode.PunishInNeutral || mode == BossHealPunishMode.Strict) { return mode; }
        return BossHealPunishMode.Off;
    }

    private static BossPaceMode SanitizePaceMode(BossPaceMode mode)
    {
        if (mode == BossPaceMode.Deliberate || mode == BossPaceMode.Aggressive) { return mode; }
        return BossPaceMode.Normal;
    }

    private static void TrimListToMax<T>(List<T> list, int maxCount)
    {
        if (list == null || list.Count <= maxCount) { return; }
        list.RemoveRange(maxCount, list.Count - maxCount);
    }
}
