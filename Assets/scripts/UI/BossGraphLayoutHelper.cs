using System.Collections.Generic;
using UnityEngine;

public static class BossGraphLayoutHelper
{
    public const float TidyConditionX = -336f;
    public const float TidyActionX = -10f;
    public const float TidyModifierX = 316f;
    public const float TidyTopStartY = -142f;
    public const float TidyRowStepY = 274f;

    public static void ComputeTidyPositions(BossBlueprintData blueprint, BossRulePhase phase, Rect workspaceBounds)
    {
        if (blueprint == null || blueprint.graphBlocks == null)
        {
            return;
        }

        Dictionary<string, BossGraphBlockData> blockMap = new Dictionary<string, BossGraphBlockData>();
        List<BossGraphBlockData> phaseBlocks = new List<BossGraphBlockData>();

        for (int i = 0; i < blueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = blueprint.graphBlocks[i];
            if (block != null && block.rulePhase == phase)
            {
                phaseBlocks.Add(block);
                blockMap[block.blockId] = block;
            }
        }

        if (phaseBlocks.Count == 0)
        {
            return;
        }

        HashSet<string> placed = new HashSet<string>();
        float currentY = TidyTopStartY;
        float leftX = -Mathf.Min(336f, workspaceBounds.width * 0.34f);
        float centerX = -10f;
        float rightX = Mathf.Min(316f, workspaceBounds.width * 0.33f);

        if (blueprint.graphLinks != null)
        {
            List<BossGraphLinkData> chains = new List<BossGraphLinkData>();
            for (int i = 0; i < blueprint.graphLinks.Count; i++)
            {
                BossGraphLinkData link = blueprint.graphLinks[i];
                if (link.linkKind == BossGraphLinkKind.ConditionToAction && blockMap.ContainsKey(link.fromBlockId) == true)
                {
                    chains.Add(link);
                }
            }
            SortChainsByPriority(chains, blockMap);

            for (int i = 0; i < chains.Count; i++)
            {
                BossGraphLinkData link = chains[i];
                BossGraphBlockData cond = blockMap[link.fromBlockId];
                BossGraphBlockData act;
                if (blockMap.TryGetValue(link.toBlockId, out act) == false)
                {
                    continue;
                }

                if (placed.Contains(cond.blockId) == false)
                {
                    cond.uiPosX = leftX;
                    cond.uiPosY = currentY;
                    placed.Add(cond.blockId);
                }

                if (placed.Contains(act.blockId) == false)
                {
                    act.uiPosX = centerX;
                    act.uiPosY = currentY;
                    placed.Add(act.blockId);
                }

                BossGraphBlockData linkedMod = FindModifierForAction(act.blockId, blueprint.graphLinks, blockMap);
                if (linkedMod != null && placed.Contains(linkedMod.blockId) == false)
                {
                    linkedMod.uiPosX = rightX;
                    linkedMod.uiPosY = currentY;
                    placed.Add(linkedMod.blockId);
                }

                currentY = currentY - TidyRowStepY;
            }
        }

        for (int i = 0; i < phaseBlocks.Count; i++)
        {
            BossGraphBlockData orphan = phaseBlocks[i];
            if (placed.Contains(orphan.blockId) == true)
            {
                continue;
            }

            if (orphan.blockType == BossGraphBlockType.Condition) { orphan.uiPosX = leftX; }
            else if (orphan.blockType == BossGraphBlockType.Modifier) { orphan.uiPosX = rightX; }
            else { orphan.uiPosX = centerX; }

            orphan.uiPosY = currentY;
            placed.Add(orphan.blockId);
            currentY = currentY - 170f;
        }
    }

    public static void SanitizeLinks(List<BossGraphLinkData> links, Dictionary<string, BossGraphBlockData> blockMap)
    {
        for (int i = links.Count - 1; i >= 0; i--)
        {
            BossGraphLinkData link = links[i];
            if (link == null)
            {
                links.RemoveAt(i);
                continue;
            }

            BossGraphBlockData from;
            BossGraphBlockData to;
            if (blockMap.TryGetValue(link.fromBlockId, out from) == false
                || blockMap.TryGetValue(link.toBlockId, out to) == false
                || from.rulePhase != to.rulePhase)
            {
                links.RemoveAt(i);
                continue;
            }

            bool validTypes = false;
            if (link.linkKind == BossGraphLinkKind.ConditionToAction
                && from.blockType == BossGraphBlockType.Condition
                && to.blockType == BossGraphBlockType.Action)
            {
                validTypes = true;
            }
            else if (link.linkKind == BossGraphLinkKind.ActionToModifier
                && from.blockType == BossGraphBlockType.Action
                && to.blockType == BossGraphBlockType.Modifier)
            {
                validTypes = true;
            }

            if (validTypes == false)
            {
                links.RemoveAt(i);
            }
        }
    }

    public static void SortChainsByPriority(List<BossGraphLinkData> chains, Dictionary<string, BossGraphBlockData> blockMap)
    {
        for (int i = 1; i < chains.Count; i++)
        {
            BossGraphLinkData current = chains[i];
            int j = i - 1;
            while (j >= 0 && IsHigherChainPriority(current, chains[j], blockMap) == true)
            {
                chains[j + 1] = chains[j];
                j = j - 1;
            }
            chains[j + 1] = current;
        }
    }

    public static bool IsOneShotTrigger(BossConditionType conditionType)
    {
        if (conditionType == BossConditionType.OnEnrage || conditionType == BossConditionType.OnFightStart)
        {
            return true;
        }

        return false;
    }

    public static int GetConditionDropdownIndex(BossRulePhase phase, BossConditionType conditionType)
    {
        if (conditionType == BossConditionType.PlayerDistanceGreaterThan)
        {
            return 1;
        }

        if (phase == BossRulePhase.EnragedOnly && conditionType == BossConditionType.OnEnrage)
        {
            return 2;
        }

        if (phase != BossRulePhase.EnragedOnly && conditionType == BossConditionType.OnFightStart)
        {
            return 2;
        }

        return 0;
    }

    public static BossConditionType GetConditionTypeFromDropdownIndex(BossRulePhase phase, int dropdownIndex)
    {
        if (dropdownIndex == 1)
        {
            return BossConditionType.PlayerDistanceGreaterThan;
        }

        if (dropdownIndex == 2)
        {
            if (phase == BossRulePhase.EnragedOnly)
            {
                return BossConditionType.OnEnrage;
            }

            return BossConditionType.OnFightStart;
        }

        return BossConditionType.PlayerDistanceLessThan;
    }

    public static string BuildEnglishSentence(BossRuleData rule, BossRulePresets presets)
    {
        if (rule == null || presets == null)
        {
            return "";
        }

        BossAttackFieldSpec spec = BossAttackTuningSpec.Resolve(rule.commandType, rule.attackModifier, rule.conditionType);
        string commandName = GetCommandLabel(rule.commandType, presets);
        string details = BuildRuleDetailSummary(rule, spec, presets);

        string modifierSuffix = "";
        if (rule.attackModifier != BossAttackModifier.None && presets.ModifierCatalog != null)
        {
            string modLabel = StripCostTag(presets.ModifierCatalog.GetDisplayLabel(rule.commandType, rule.attackModifier));
            modifierSuffix = " with " + modLabel;
        }

        if (rule.conditionType == BossConditionType.OnFightStart)
        {
            return "When the fight starts, the boss immediately uses " + commandName + modifierSuffix + " (" + details + ").";
        }

        if (rule.conditionType == BossConditionType.OnEnrage)
        {
            return "When the boss enrages, the boss immediately uses " + commandName + modifierSuffix + " (" + details + ").";
        }

        string conditionPhrase = "is within";
        if (rule.conditionType == BossConditionType.PlayerDistanceGreaterThan)
        {
            conditionPhrase = "is beyond";
        }

        string rangePhrase = GetSafeListLabel(presets.RangeLabels, presets.GetRangeIndex(rule.conditionThreshold), "Medium Range").ToLower();

        return "If the player " + conditionPhrase + " " + rangePhrase
            + ", the boss uses " + commandName + modifierSuffix
            + " (" + details + ").";
    }

    private static string BuildRuleDetailSummary(BossRuleData rule, BossAttackFieldSpec spec, BossRulePresets presets)
    {
        List<string> parts = new List<string>(4);

        if (spec.ShowWindup == true)
        {
            string windupWord = GetSafeListLabel(presets.WindupLabels, presets.GetWindupIndex(rule.windupDuration), "Medium").ToLower();
            parts.Add(windupWord + " wind-up");
        }

        string damageWord = GetSafeListLabel(presets.DamageLabels, presets.GetDamageIndex(rule.damage), "Medium").ToLower();
        parts.Add(damageWord + " damage");

        if (spec.ShowSize == true)
        {
            int sizeIdx = presets.GetRadiusIndex(rule.radius);
            string sizePhrase = BossAttackTuningSpec.GetSizePhraseForSentence(spec, sizeIdx);
            if (rule.commandType == BossCommandType.Bloom || rule.commandType == BossCommandType.RoundRobinBeams)
            {
                parts.Add(sizePhrase);
            }
            else if (rule.commandType == BossCommandType.VineLashCombo)
            {
                parts.Add(sizePhrase + " reach");
            }
            else if (rule.commandType == BossCommandType.BuzzsawCore)
            {
                parts.Add(sizePhrase + " saw");
            }
            else
            {
                parts.Add(sizePhrase + " blast");
            }
        }

        if (spec.ShowCooldown == true)
        {
            string cooldownWord = GetSafeListLabel(presets.CooldownLabels, presets.GetCooldownIndex(rule.cooldownDuration), "Normal").ToLower();
            parts.Add(cooldownWord + " cooldown");
        }

        string joined = "";
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                joined = joined + ", ";
            }
            joined = joined + parts[i];
        }
        return joined;
    }

    public static BossGraphBlockData FindModifierForAction(
        string actionBlockId,
        List<BossGraphLinkData> links,
        Dictionary<string, BossGraphBlockData> blockMap)
    {
        for (int i = 0; i < links.Count; i++)
        {
            BossGraphLinkData link = links[i];
            if (link.linkKind == BossGraphLinkKind.ActionToModifier && link.fromBlockId == actionBlockId)
            {
                BossGraphBlockData modifierBlock;
                if (blockMap.TryGetValue(link.toBlockId, out modifierBlock) == true)
                {
                    return modifierBlock;
                }
            }
        }
        return null;
    }

    public static string GetDefaultUnwiredHint(BossGraphBlockType blockType)
    {
        if (blockType == BossGraphBlockType.Condition) { return "Connect THEN to an Action block."; }
        if (blockType == BossGraphBlockType.Modifier) { return "Connect an Action's WITH pin here."; }
        return "Connect a Condition's THEN pin here to activate.";
    }

    public static string GetCommandLabel(BossCommandType commandType, BossRulePresets presets)
    {
        if (presets != null)
        {
            return presets.GetCommandLabel(commandType);
        }

        return BossArchetypeCatalog.GetCommandLabelGlobal(commandType);
    }

    public static string GetSafeListLabel(List<string> labels, int index, string fallback)
    {
        if (labels == null || index < 0 || index >= labels.Count)
        {
            return fallback;
        }
        return labels[index];
    }

    public static string StripCostTag(string label)
    {
        if (string.IsNullOrEmpty(label) == true)
        {
            return "";
        }
        int parenIdx = label.LastIndexOf(" (");
        if (parenIdx > 0)
        {
            return label.Substring(0, parenIdx);
        }
        return label;
    }

    private static bool IsHigherChainPriority(
        BossGraphLinkData candidate,
        BossGraphLinkData other,
        Dictionary<string, BossGraphBlockData> blockMap)
    {
        BossGraphBlockData cCond = blockMap[candidate.fromBlockId];
        BossGraphBlockData oCond = blockMap[other.fromBlockId];
        bool cOneShot = IsOneShotTrigger(cCond.conditionType);
        bool oOneShot = IsOneShotTrigger(oCond.conditionType);
        if (cOneShot != oOneShot)
        {
            return cOneShot;
        }

        BossGraphBlockData cAct = blockMap[candidate.toBlockId];
        BossGraphBlockData oAct = blockMap[other.toBlockId];
        float yDiff = cAct.uiPosY - oAct.uiPosY;
        if (Mathf.Abs(yDiff) > 1f)
        {
            return yDiff > 0f;
        }
        return cAct.uiPosX < oAct.uiPosX;
    }
}
