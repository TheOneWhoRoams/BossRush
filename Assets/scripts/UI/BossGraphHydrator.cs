using System.Collections.Generic;

public static class BossGraphHydrator
{
    public static BossGraphBlockData CreateDefaultBlock(
        string blockId,
        BossGraphBlockType blockType,
        BossRulePhase phase,
        float posX,
        float posY,
        BossRulePresets presets)
    {
        BossGraphBlockData block = new BossGraphBlockData();
        block.blockId = blockId;
        block.blockType = blockType;
        block.rulePhase = phase;
        block.uiPosX = posX;
        block.uiPosY = posY;

        block.conditionType = BossConditionType.PlayerDistanceLessThan;
        block.conditionThreshold = presets.GetRangeValue(1);

        block.commandType = BossCommandType.RadialShockwave;
        block.windupDuration = presets.GetWindupValue(1);
        block.recoveryDuration = 1.0f;
        block.cooldownDuration = presets.GetCooldownValue(1);
        block.damage = presets.GetDamageValue(1);
        block.radius = presets.GetRadiusValue(1);
        block.poiseDamage = 100f;
        block.knockbackForce = 18f;
        block.knockbackUpwardForce = 6f;

        block.attackModifier = BossAttackModifier.None;
        block.customBurstDelays = new float[] { 0.58f, 1.18f };
        return block;
    }

    public static BossGraphBlockData CloneBlock(
        BossGraphBlockData source,
        string newBlockId,
        BossRulePhase targetPhase,
        float offsetX,
        float offsetY)
    {
        BossGraphBlockData copy = new BossGraphBlockData();
        copy.blockId = newBlockId;
        copy.blockType = source.blockType;
        copy.rulePhase = targetPhase;
        copy.uiPosX = source.uiPosX + offsetX;
        copy.uiPosY = source.uiPosY + offsetY;

        copy.conditionType = source.conditionType;
        copy.conditionThreshold = source.conditionThreshold;

        copy.commandType = source.commandType;
        copy.windupDuration = source.windupDuration;
        copy.recoveryDuration = source.recoveryDuration;
        copy.cooldownDuration = source.cooldownDuration;
        copy.damage = source.damage;
        copy.radius = source.radius;
        copy.poiseDamage = source.poiseDamage;
        copy.knockbackForce = source.knockbackForce;
        copy.knockbackUpwardForce = source.knockbackUpwardForce;

        copy.attackModifier = source.attackModifier;
        copy.customBurstDelays = CopyBurstDelays(source.customBurstDelays, true);
        return copy;
    }

    public static int EnsureGraphPopulated(BossBlueprintData blueprint, BossRulePresets presets)
    {
        if (blueprint == null)
        {
            return 1;
        }

        if (blueprint.graphBlocks == null)
        {
            blueprint.graphBlocks = new List<BossGraphBlockData>();
        }

        if (blueprint.graphLinks == null)
        {
            blueprint.graphLinks = new List<BossGraphLinkData>();
        }

        if (blueprint.graphBlocks.Count > 0)
        {
            return FindNextBlockNumber(blueprint.graphBlocks);
        }

        if (blueprint.rules == null || blueprint.rules.Count == 0)
        {
            return 1;
        }

        int nextId = 1;
        int phase1Row = 0;
        int phase2Row = 0;

        for (int i = 0; i < blueprint.rules.Count; i++)
        {
            BossRuleData rule = blueprint.rules[i];
            if (rule == null)
            {
                continue;
            }

            int rowIndex = phase1Row;
            if (rule.rulePhase == BossRulePhase.EnragedOnly)
            {
                rowIndex = phase2Row;
                phase2Row = phase2Row + 1;
            }
            else
            {
                phase1Row = phase1Row + 1;
            }

            float rowY = BossGraphLayoutHelper.TidyTopStartY - (rowIndex * BossGraphLayoutHelper.TidyRowStepY);
            nextId = HydrateSingleRuleRow(blueprint, rule, rowY, nextId, presets);
        }

        return nextId;
    }

    public static int ClonePhase1ToPhase2(BossBlueprintData blueprint, int nextBlockNumber)
    {
        if (blueprint == null || blueprint.graphBlocks == null)
        {
            return nextBlockNumber;
        }

        for (int i = blueprint.graphBlocks.Count - 1; i >= 0; i--)
        {
            if (blueprint.graphBlocks[i] != null && blueprint.graphBlocks[i].rulePhase == BossRulePhase.EnragedOnly)
            {
                blueprint.graphBlocks.RemoveAt(i);
            }
        }

        Dictionary<string, string> idRemap = new Dictionary<string, string>();
        List<BossGraphBlockData> sourceBlocks = new List<BossGraphBlockData>();
        for (int i = 0; i < blueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = blueprint.graphBlocks[i];
            if (block != null && block.rulePhase == BossRulePhase.Always)
            {
                sourceBlocks.Add(block);
            }
        }

        for (int i = 0; i < sourceBlocks.Count; i++)
        {
            string newId = "block_" + nextBlockNumber.ToString();
            nextBlockNumber = nextBlockNumber + 1;
            idRemap[sourceBlocks[i].blockId] = newId;
            BossGraphBlockData cloned = CloneBlock(sourceBlocks[i], newId, BossRulePhase.EnragedOnly, 0f, 0f);
            if (cloned.blockType == BossGraphBlockType.Condition && cloned.conditionType == BossConditionType.OnFightStart)
            {
                cloned.conditionType = BossConditionType.OnEnrage;
            }
            blueprint.graphBlocks.Add(cloned);
        }

        if (blueprint.graphLinks != null)
        {
            ClonePhase1LinksToPhase2(blueprint.graphLinks, idRemap);
        }

        return nextBlockNumber;
    }

    public static float[] CopyBurstDelays(float[] source, bool useDefaultIfEmpty)
    {
        if (source != null && source.Length > 0)
        {
            float[] copy = new float[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i];
            }
            return copy;
        }

        if (useDefaultIfEmpty == true)
        {
            return new float[] { 0.58f, 1.18f };
        }
        return null;
    }

    private static int HydrateSingleRuleRow(
        BossBlueprintData blueprint,
        BossRuleData rule,
        float rowY,
        int nextId,
        BossRulePresets presets)
    {
        BossGraphBlockData condBlock = CreateDefaultBlock(
            "block_" + nextId.ToString(),
            BossGraphBlockType.Condition,
            rule.rulePhase,
            BossGraphLayoutHelper.TidyConditionX,
            rowY,
            presets
        );
        nextId = nextId + 1;
        condBlock.conditionType = rule.conditionType;
        condBlock.conditionThreshold = rule.conditionThreshold;
        blueprint.graphBlocks.Add(condBlock);

        BossGraphBlockData actionBlock = CreateDefaultBlock(
            "block_" + nextId.ToString(),
            BossGraphBlockType.Action,
            rule.rulePhase,
            BossGraphLayoutHelper.TidyActionX,
            rowY,
            presets
        );
        nextId = nextId + 1;
        actionBlock.commandType = rule.commandType;
        actionBlock.windupDuration = rule.windupDuration;
        actionBlock.recoveryDuration = rule.recoveryDuration;
        actionBlock.cooldownDuration = rule.cooldownDuration;
        actionBlock.damage = rule.damage;
        actionBlock.radius = rule.radius;
        actionBlock.poiseDamage = rule.poiseDamage;
        actionBlock.knockbackForce = rule.knockbackForce;
        actionBlock.knockbackUpwardForce = rule.knockbackUpwardForce;
        blueprint.graphBlocks.Add(actionBlock);

        BossGraphLinkData condLink = new BossGraphLinkData();
        condLink.fromBlockId = condBlock.blockId;
        condLink.toBlockId = actionBlock.blockId;
        condLink.linkKind = BossGraphLinkKind.ConditionToAction;
        blueprint.graphLinks.Add(condLink);

        if (rule.attackModifier != BossAttackModifier.None)
        {
            BossGraphBlockData modBlock = CreateDefaultBlock(
                "block_" + nextId.ToString(),
                BossGraphBlockType.Modifier,
                rule.rulePhase,
                BossGraphLayoutHelper.TidyModifierX,
                rowY,
                presets
            );
            nextId = nextId + 1;
            modBlock.attackModifier = rule.attackModifier;
            if (rule.customBurstDelays != null && rule.customBurstDelays.Length > 0)
            {
                modBlock.customBurstDelays = CopyBurstDelays(rule.customBurstDelays, false);
            }
            blueprint.graphBlocks.Add(modBlock);

            BossGraphLinkData modLink = new BossGraphLinkData();
            modLink.fromBlockId = actionBlock.blockId;
            modLink.toBlockId = modBlock.blockId;
            modLink.linkKind = BossGraphLinkKind.ActionToModifier;
            blueprint.graphLinks.Add(modLink);
        }

        return nextId;
    }

    private static void ClonePhase1LinksToPhase2(List<BossGraphLinkData> links, Dictionary<string, string> idRemap)
    {
        List<BossGraphLinkData> keptLinks = new List<BossGraphLinkData>();
        List<BossGraphLinkData> clonedLinks = new List<BossGraphLinkData>();

        for (int i = 0; i < links.Count; i++)
        {
            BossGraphLinkData link = links[i];
            if (link == null)
            {
                continue;
            }

            string newFrom;
            string newTo;
            if (idRemap.TryGetValue(link.fromBlockId, out newFrom) == true
                && idRemap.TryGetValue(link.toBlockId, out newTo) == true)
            {
                keptLinks.Add(link);
                BossGraphLinkData copy = new BossGraphLinkData();
                copy.fromBlockId = newFrom;
                copy.toBlockId = newTo;
                copy.linkKind = link.linkKind;
                clonedLinks.Add(copy);
            }
        }

        links.Clear();
        for (int i = 0; i < keptLinks.Count; i++)
        {
            links.Add(keptLinks[i]);
        }
        for (int i = 0; i < clonedLinks.Count; i++)
        {
            links.Add(clonedLinks[i]);
        }
    }

    private static int FindNextBlockNumber(List<BossGraphBlockData> blocks)
    {
        int highest = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            BossGraphBlockData block = blocks[i];
            if (block == null || string.IsNullOrEmpty(block.blockId) == true)
            {
                continue;
            }
            if (block.blockId.StartsWith("block_") == true)
            {
                string suffix = block.blockId.Substring(6);
                int parsed;
                if (int.TryParse(suffix, out parsed) == true && parsed > highest)
                {
                    highest = parsed;
                }
            }
        }
        return highest + 1;
    }
}
