using System.Collections.Generic;
using UnityEngine;

public class BossGraphBlockVisualState
{
    public bool IsActive;
    public bool IsOnEnrageRule;
    public int PriorityRank;
    public int ThreatCost;
    public bool HasLinkedCommand;
    public BossCommandType LinkedCommand;
    public string StatusHint = "";
    public string EnglishSentence = "";
}

public class BossGraphCompileResult
{
    public readonly Dictionary<string, BossGraphBlockVisualState> BlockStates = new Dictionary<string, BossGraphBlockVisualState>();
    public int ActiveRuleCount;
    public int IncompleteBlockCount;
}

public static class BossGraphCompiler
{
    private const float TidyConditionX = -336f;
    private const float TidyActionX = -10f;
    private const float TidyModifierX = 316f;
    private const float TidyTopStartY = -142f;
    private const float TidyRowStepY = 274f;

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

    public static BossGraphBlockData CloneBlock(BossGraphBlockData source, string newBlockId, BossRulePhase targetPhase, float offsetX, float offsetY)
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
        if (source.customBurstDelays != null && source.customBurstDelays.Length > 0)
        {
            copy.customBurstDelays = new float[source.customBurstDelays.Length];
            for (int i = 0; i < source.customBurstDelays.Length; i++)
            {
                copy.customBurstDelays[i] = source.customBurstDelays[i];
            }
        }
        else
        {
            copy.customBurstDelays = new float[] { 0.58f, 1.18f };
        }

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

            float rowY = TidyTopStartY - (rowIndex * TidyRowStepY);

            BossGraphBlockData condBlock = CreateDefaultBlock(
                "block_" + nextId.ToString(),
                BossGraphBlockType.Condition,
                rule.rulePhase,
                TidyConditionX,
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
                TidyActionX,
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
                    TidyModifierX,
                    rowY,
                    presets
                );
                nextId = nextId + 1;
                modBlock.attackModifier = rule.attackModifier;
                if (rule.customBurstDelays != null && rule.customBurstDelays.Length > 0)
                {
                    modBlock.customBurstDelays = new float[rule.customBurstDelays.Length];
                    for (int d = 0; d < rule.customBurstDelays.Length; d++)
                    {
                        modBlock.customBurstDelays[d] = rule.customBurstDelays[d];
                    }
                }
                blueprint.graphBlocks.Add(modBlock);

                BossGraphLinkData modLink = new BossGraphLinkData();
                modLink.fromBlockId = actionBlock.blockId;
                modLink.toBlockId = modBlock.blockId;
                modLink.linkKind = BossGraphLinkKind.ActionToModifier;
                blueprint.graphLinks.Add(modLink);
            }
        }

        return nextId;
    }

    public static BossGraphCompileResult Compile(BossBlueprintData blueprint, BossRulePresets presets)
    {
        BossGraphCompileResult result = new BossGraphCompileResult();
        if (blueprint == null || presets == null)
        {
            return result;
        }

        if (blueprint.graphBlocks == null)
        {
            blueprint.graphBlocks = new List<BossGraphBlockData>();
        }

        if (blueprint.graphLinks == null)
        {
            blueprint.graphLinks = new List<BossGraphLinkData>();
        }

        if (blueprint.rules == null)
        {
            blueprint.rules = new List<BossRuleData>();
        }

        Dictionary<string, BossGraphBlockData> blockMap = new Dictionary<string, BossGraphBlockData>();
        for (int i = 0; i < blueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = blueprint.graphBlocks[i];
            if (block != null && string.IsNullOrEmpty(block.blockId) == false)
            {
                if (block.blockType == BossGraphBlockType.Condition
                    && block.rulePhase != BossRulePhase.EnragedOnly
                    && block.conditionType == BossConditionType.OnEnrage)
                {
                    block.conditionType = BossConditionType.PlayerDistanceLessThan;
                }

                blockMap[block.blockId] = block;
                BossGraphBlockVisualState state = new BossGraphBlockVisualState();
                state.IsActive = false;
                state.IsOnEnrageRule = block.blockType == BossGraphBlockType.Condition && block.conditionType == BossConditionType.OnEnrage;
                state.PriorityRank = 0;
                state.ThreatCost = 0;
                state.HasLinkedCommand = false;
                state.LinkedCommand = BossCommandType.RadialShockwave;
                state.StatusHint = GetDefaultUnwiredHint(block.blockType);
                state.EnglishSentence = "";
                result.BlockStates[block.blockId] = state;
            }
        }

        SanitizeLinks(blueprint.graphLinks, blockMap);

        Dictionary<string, BossGraphBlockData> modifierByActionId = new Dictionary<string, BossGraphBlockData>();
        for (int i = 0; i < blueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            if (link.linkKind != BossGraphLinkKind.ActionToModifier)
            {
                continue;
            }

            BossGraphBlockData actionBlock;
            BossGraphBlockData modBlock;
            if (blockMap.TryGetValue(link.fromBlockId, out actionBlock) == true
                && blockMap.TryGetValue(link.toBlockId, out modBlock) == true)
            {
                modifierByActionId[actionBlock.blockId] = modBlock;

                if (presets.ModifierCatalog != null)
                {
                    modBlock.attackModifier = presets.ModifierCatalog.SanitizeModifierForCommand(
                        actionBlock.commandType,
                        modBlock.attackModifier
                    );
                }

                BossGraphBlockVisualState modState = result.BlockStates[modBlock.blockId];
                modState.HasLinkedCommand = true;
                modState.LinkedCommand = actionBlock.commandType;
                modState.StatusHint = "Linked to " + GetCommandLabel(actionBlock.commandType, presets) + ".";
            }
        }

        List<BossGraphLinkData> phase1Chains = new List<BossGraphLinkData>();
        List<BossGraphLinkData> phase2Chains = new List<BossGraphLinkData>();

        for (int i = 0; i < blueprint.graphLinks.Count; i++)
        {
            BossGraphLinkData link = blueprint.graphLinks[i];
            if (link.linkKind != BossGraphLinkKind.ConditionToAction)
            {
                continue;
            }

            BossGraphBlockData condBlock;
            if (blockMap.TryGetValue(link.fromBlockId, out condBlock) == false)
            {
                continue;
            }

            if (condBlock.rulePhase == BossRulePhase.EnragedOnly)
            {
                phase2Chains.Add(link);
            }
            else
            {
                phase1Chains.Add(link);
            }
        }

        SortChainsByPriority(phase1Chains, blockMap);
        SortChainsByPriority(phase2Chains, blockMap);

        blueprint.rules.Clear();
        CompilePhaseChains(phase1Chains, blockMap, modifierByActionId, presets, blueprint.rules, result);
        CompilePhaseChains(phase2Chains, blockMap, modifierByActionId, presets, blueprint.rules, result);

        int incompleteCount = 0;
        for (int i = 0; i < blueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = blueprint.graphBlocks[i];
            if (block == null)
            {
                continue;
            }

            BossGraphBlockVisualState state;
            if (result.BlockStates.TryGetValue(block.blockId, out state) == true)
            {
                if (state.IsActive == false)
                {
                    incompleteCount = incompleteCount + 1;
                    if (block.blockType == BossGraphBlockType.Action)
                    {
                        BossRuleData previewRule = BuildPreviewRuleForUnwiredAction(block, modifierByActionId, presets);
                        state.ThreatCost = presets.CalculateThreatCost(previewRule);
                    }
                }
            }
        }

        result.ActiveRuleCount = blueprint.rules.Count;
        result.IncompleteBlockCount = incompleteCount;
        return result;
    }

    public static string BuildEnglishSentence(BossRuleData rule, BossRulePresets presets)
    {
        if (rule == null || presets == null)
        {
            return "";
        }

        string commandName = GetCommandLabel(rule.commandType, presets);

        int windupIdx = presets.GetWindupIndex(rule.windupDuration);
        string windupWord = GetSafeListLabel(presets.WindupLabels, windupIdx, "Medium").ToLower();

        int dmgIdx = presets.GetDamageIndex(rule.damage);
        string dmgWord = GetSafeListLabel(presets.DamageLabels, dmgIdx, "Medium").ToLower();

        int cdIdx = presets.GetCooldownIndex(rule.cooldownDuration);
        string cdWord = GetSafeListLabel(presets.CooldownLabels, cdIdx, "Normal").ToLower();

        string modifierSuffix = "";
        if (rule.attackModifier != BossAttackModifier.None && presets.ModifierCatalog != null)
        {
            string modLabel = StripCostTag(presets.ModifierCatalog.GetDisplayLabel(rule.commandType, rule.attackModifier));
            modifierSuffix = " with " + modLabel;
        }

        if (rule.conditionType == BossConditionType.OnEnrage)
        {
            return "When the boss enrages, the boss immediately uses " + commandName + modifierSuffix
                + " (" + windupWord + " wind-up, " + dmgWord + " damage).";
        }

        string conditionPhrase = "is within";
        if (rule.conditionType == BossConditionType.PlayerDistanceGreaterThan)
        {
            conditionPhrase = "is beyond";
        }

        int rangeIdx = presets.GetRangeIndex(rule.conditionThreshold);
        string rangePhrase = GetSafeListLabel(presets.RangeLabels, rangeIdx, "Medium Range").ToLower();

        return "If the player " + conditionPhrase + " " + rangePhrase
            + ", the boss uses " + commandName + modifierSuffix
            + " (" + windupWord + " wind-up, " + dmgWord + " damage, " + cdWord + " cooldown).";
    }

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
            BossGraphBlockData b = blueprint.graphBlocks[i];
            if (b != null && b.rulePhase == phase)
            {
                phaseBlocks.Add(b);
                blockMap[b.blockId] = b;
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

            if (orphan.blockType == BossGraphBlockType.Condition)
            {
                orphan.uiPosX = leftX;
            }
            else if (orphan.blockType == BossGraphBlockType.Modifier)
            {
                orphan.uiPosX = rightX;
            }
            else
            {
                orphan.uiPosX = centerX;
            }

            orphan.uiPosY = currentY;
            placed.Add(orphan.blockId);
            currentY = currentY - 170f;
        }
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
            BossGraphBlockData b = blueprint.graphBlocks[i];
            if (b != null && b.rulePhase == BossRulePhase.Always)
            {
                sourceBlocks.Add(b);
            }
        }

        for (int i = 0; i < sourceBlocks.Count; i++)
        {
            string newId = "block_" + nextBlockNumber.ToString();
            nextBlockNumber = nextBlockNumber + 1;
            idRemap[sourceBlocks[i].blockId] = newId;
            blueprint.graphBlocks.Add(CloneBlock(sourceBlocks[i], newId, BossRulePhase.EnragedOnly, 0f, 0f));
        }

        if (blueprint.graphLinks != null)
        {
            List<BossGraphLinkData> keptLinks = new List<BossGraphLinkData>();
            List<BossGraphLinkData> clonedLinks = new List<BossGraphLinkData>();

            for (int i = 0; i < blueprint.graphLinks.Count; i++)
            {
                BossGraphLinkData link = blueprint.graphLinks[i];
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

            blueprint.graphLinks.Clear();
            for (int i = 0; i < keptLinks.Count; i++)
            {
                blueprint.graphLinks.Add(keptLinks[i]);
            }
            for (int i = 0; i < clonedLinks.Count; i++)
            {
                blueprint.graphLinks.Add(clonedLinks[i]);
            }
        }

        return nextBlockNumber;
    }

    private static void CompilePhaseChains(
        List<BossGraphLinkData> chains,
        Dictionary<string, BossGraphBlockData> blockMap,
        Dictionary<string, BossGraphBlockData> modifierByActionId,
        BossRulePresets presets,
        List<BossRuleData> outputRules,
        BossGraphCompileResult result)
    {
        int normalPriorityCounter = 0;
        for (int i = 0; i < chains.Count; i++)
        {
            BossGraphLinkData link = chains[i];
            BossGraphBlockData cond = blockMap[link.fromBlockId];
            BossGraphBlockData act = blockMap[link.toBlockId];

            BossGraphBlockData mod = null;
            modifierByActionId.TryGetValue(act.blockId, out mod);

            BossRuleData rule = new BossRuleData();
            rule.nodeId = act.blockId;
            rule.nextNodeId = "";
            rule.uiPosX = act.uiPosX;
            rule.uiPosY = act.uiPosY;
            rule.rulePhase = cond.rulePhase;
            rule.conditionType = cond.conditionType;
            rule.conditionThreshold = cond.conditionThreshold;
            rule.commandType = act.commandType;
            rule.windupDuration = act.windupDuration;
            rule.recoveryDuration = act.recoveryDuration;
            rule.cooldownDuration = act.cooldownDuration;
            rule.damage = act.damage;
            rule.radius = act.radius;
            rule.poiseDamage = act.poiseDamage;
            rule.knockbackForce = act.knockbackForce;
            rule.knockbackUpwardForce = act.knockbackUpwardForce;

            if (mod != null)
            {
                rule.attackModifier = mod.attackModifier;
                if (mod.customBurstDelays != null && mod.customBurstDelays.Length > 0)
                {
                    rule.customBurstDelays = new float[mod.customBurstDelays.Length];
                    for (int d = 0; d < mod.customBurstDelays.Length; d++)
                    {
                        rule.customBurstDelays[d] = mod.customBurstDelays[d];
                    }
                }
            }
            else
            {
                rule.attackModifier = BossAttackModifier.None;
            }

            rule.threatCost = presets.CalculateThreatCost(rule);
            outputRules.Add(rule);

            bool isOnEnrage = rule.conditionType == BossConditionType.OnEnrage;
            int rank = 0;
            if (isOnEnrage == false)
            {
                normalPriorityCounter = normalPriorityCounter + 1;
                rank = normalPriorityCounter;
            }

            string sentence = BuildEnglishSentence(rule, presets);

            BossGraphBlockVisualState condState = result.BlockStates[cond.blockId];
            condState.IsActive = true;
            condState.IsOnEnrageRule = isOnEnrage;
            if (isOnEnrage == true)
            {
                condState.StatusHint = "Fires once on Enrage.";
            }
            else
            {
                if (condState.PriorityRank == 0 || rank < condState.PriorityRank)
                {
                    condState.PriorityRank = rank;
                }
                condState.StatusHint = "Active rule (Priority " + condState.PriorityRank.ToString() + ").";
            }

            BossGraphBlockVisualState actState = result.BlockStates[act.blockId];
            actState.IsActive = true;
            actState.IsOnEnrageRule = isOnEnrage;
            actState.ThreatCost = rule.threatCost;
            actState.EnglishSentence = sentence;
            if (isOnEnrage == true)
            {
                actState.StatusHint = "Phase 2 opener (fires once).";
            }
            else
            {
                if (actState.PriorityRank == 0 || rank < actState.PriorityRank)
                {
                    actState.PriorityRank = rank;
                }
                actState.StatusHint = "Active rule (Priority " + actState.PriorityRank.ToString() + ").";
            }

            if (mod != null)
            {
                BossGraphBlockVisualState modState = result.BlockStates[mod.blockId];
                modState.IsActive = true;
                modState.IsOnEnrageRule = isOnEnrage;
                if (isOnEnrage == false && (modState.PriorityRank == 0 || rank < modState.PriorityRank))
                {
                    modState.PriorityRank = rank;
                }
            }
        }
    }

    private static BossRuleData BuildPreviewRuleForUnwiredAction(
        BossGraphBlockData act,
        Dictionary<string, BossGraphBlockData> modifierByActionId,
        BossRulePresets presets)
    {
        BossRuleData preview = new BossRuleData();
        preview.commandType = act.commandType;
        preview.windupDuration = act.windupDuration;
        preview.cooldownDuration = act.cooldownDuration;
        preview.damage = act.damage;
        preview.radius = act.radius;
        BossGraphBlockData mod;
        if (modifierByActionId.TryGetValue(act.blockId, out mod) == true && mod != null)
        {
            preview.attackModifier = mod.attackModifier;
        }
        return preview;
    }

    private static void SanitizeLinks(List<BossGraphLinkData> links, Dictionary<string, BossGraphBlockData> blockMap)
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
                || blockMap.TryGetValue(link.toBlockId, out to) == false)
            {
                links.RemoveAt(i);
                continue;
            }

            if (from.rulePhase != to.rulePhase)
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

    private static void SortChainsByPriority(List<BossGraphLinkData> chains, Dictionary<string, BossGraphBlockData> blockMap)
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

    private static bool IsHigherChainPriority(
        BossGraphLinkData candidate,
        BossGraphLinkData other,
        Dictionary<string, BossGraphBlockData> blockMap)
    {
        BossGraphBlockData cCond = blockMap[candidate.fromBlockId];
        BossGraphBlockData oCond = blockMap[other.fromBlockId];
        bool cEnrage = cCond.conditionType == BossConditionType.OnEnrage;
        bool oEnrage = oCond.conditionType == BossConditionType.OnEnrage;
        if (cEnrage != oEnrage)
        {
            return cEnrage;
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

    private static BossGraphBlockData FindModifierForAction(
        string actionBlockId,
        List<BossGraphLinkData> links,
        Dictionary<string, BossGraphBlockData> blockMap)
    {
        for (int i = 0; i < links.Count; i++)
        {
            BossGraphLinkData link = links[i];
            if (link.linkKind == BossGraphLinkKind.ActionToModifier && link.fromBlockId == actionBlockId)
            {
                BossGraphBlockData mod;
                if (blockMap.TryGetValue(link.toBlockId, out mod) == true)
                {
                    return mod;
                }
            }
        }
        return null;
    }

    private static int FindNextBlockNumber(List<BossGraphBlockData> blocks)
    {
        int highest = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            BossGraphBlockData b = blocks[i];
            if (b == null || string.IsNullOrEmpty(b.blockId) == true)
            {
                continue;
            }
            if (b.blockId.StartsWith("block_") == true)
            {
                string suffix = b.blockId.Substring(6);
                int parsed;
                if (int.TryParse(suffix, out parsed) == true && parsed > highest)
                {
                    highest = parsed;
                }
            }
        }
        return highest + 1;
    }

    private static string GetDefaultUnwiredHint(BossGraphBlockType blockType)
    {
        if (blockType == BossGraphBlockType.Condition)
        {
            return "Connect THEN to an Action block.";
        }
        if (blockType == BossGraphBlockType.Modifier)
        {
            return "Connect an Action's WITH pin here.";
        }
        return "Connect a Condition's THEN pin here to activate.";
    }

    private static string GetCommandLabel(BossCommandType commandType, BossRulePresets presets)
    {
        return GetSafeListLabel(presets.CommandLabels, (int)commandType, "Attack");
    }

    private static string GetSafeListLabel(List<string> labels, int index, string fallback)
    {
        if (labels == null || index < 0 || index >= labels.Count)
        {
            return fallback;
        }
        return labels[index];
    }

    private static string StripCostTag(string label)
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
}
