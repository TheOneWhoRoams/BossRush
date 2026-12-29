using System.Collections.Generic;
using UnityEngine;

public class BossGraphBlockVisualState
{
    public bool IsActive;
    public bool IsOnEnrageRule;
    public bool IsOnFightStartRule;
    public int PriorityRank;
    public int ThreatCost;
    public bool HasLinkedCommand;
    public BossCommandType LinkedCommand;
    public BossAttackModifier LinkedModifier;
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
    public static BossGraphBlockData CreateDefaultBlock(
        string blockId,
        BossGraphBlockType blockType,
        BossRulePhase phase,
        float posX,
        float posY,
        BossRulePresets presets)
    {
        return BossGraphHydrator.CreateDefaultBlock(blockId, blockType, phase, posX, posY, presets);
    }

    public static BossGraphBlockData CloneBlock(
        BossGraphBlockData source,
        string newBlockId,
        BossRulePhase targetPhase,
        float offsetX,
        float offsetY)
    {
        return BossGraphHydrator.CloneBlock(source, newBlockId, targetPhase, offsetX, offsetY);
    }

    public static int EnsureGraphPopulated(BossBlueprintData blueprint, BossRulePresets presets)
    {
        return BossGraphHydrator.EnsureGraphPopulated(blueprint, presets);
    }

    public static void ComputeTidyPositions(BossBlueprintData blueprint, BossRulePhase phase, Rect workspaceBounds)
    {
        BossGraphLayoutHelper.ComputeTidyPositions(blueprint, phase, workspaceBounds);
    }

    public static int ClonePhase1ToPhase2(BossBlueprintData blueprint, int nextBlockNumber)
    {
        return BossGraphHydrator.ClonePhase1ToPhase2(blueprint, nextBlockNumber);
    }

    public static string BuildEnglishSentence(BossRuleData rule, BossRulePresets presets)
    {
        return BossGraphLayoutHelper.BuildEnglishSentence(rule, presets);
    }

    public static void SortChainsByPriority(List<BossGraphLinkData> chains, Dictionary<string, BossGraphBlockData> blockMap)
    {
        BossGraphLayoutHelper.SortChainsByPriority(chains, blockMap);
    }

    public static BossGraphCompileResult Compile(BossBlueprintData blueprint, BossRulePresets presets)
    {
        BossGraphCompileResult result = new BossGraphCompileResult();
        if (blueprint == null || presets == null)
        {
            return result;
        }

        if (blueprint.graphBlocks == null) { blueprint.graphBlocks = new List<BossGraphBlockData>(); }
        if (blueprint.graphLinks == null) { blueprint.graphLinks = new List<BossGraphLinkData>(); }
        if (blueprint.rules == null) { blueprint.rules = new List<BossRuleData>(); }

        Dictionary<string, BossGraphBlockData> blockMap = BuildBlockMapAndInitialStates(blueprint.graphBlocks, result);
        BossGraphLayoutHelper.SanitizeLinks(blueprint.graphLinks, blockMap);
        Dictionary<string, BossGraphBlockData> modifierByActionId = BindActionModifiers(blueprint.graphLinks, blockMap, presets, result);

        List<BossGraphLinkData> phase1Chains = new List<BossGraphLinkData>();
        List<BossGraphLinkData> phase2Chains = new List<BossGraphLinkData>();
        CollectConditionActionChains(blueprint.graphLinks, blockMap, phase1Chains, phase2Chains);

        BossGraphLayoutHelper.SortChainsByPriority(phase1Chains, blockMap);
        BossGraphLayoutHelper.SortChainsByPriority(phase2Chains, blockMap);

        blueprint.rules.Clear();
        CompilePhaseChains(phase1Chains, blockMap, modifierByActionId, presets, blueprint.rules, result);
        CompilePhaseChains(phase2Chains, blockMap, modifierByActionId, presets, blueprint.rules, result);

        result.ActiveRuleCount = blueprint.rules.Count;
        result.IncompleteBlockCount = PopulateIncompleteBlockPreviews(blueprint.graphBlocks, modifierByActionId, presets, result);
        return result;
    }

    private static Dictionary<string, BossGraphBlockData> BuildBlockMapAndInitialStates(
        List<BossGraphBlockData> blocks,
        BossGraphCompileResult result)
    {
        Dictionary<string, BossGraphBlockData> blockMap = new Dictionary<string, BossGraphBlockData>();
        for (int i = 0; i < blocks.Count; i++)
        {
            BossGraphBlockData block = blocks[i];
            if (block == null || string.IsNullOrEmpty(block.blockId) == true)
            {
                continue;
            }

            if (block.blockType == BossGraphBlockType.Condition)
            {
                if (block.rulePhase != BossRulePhase.EnragedOnly && block.conditionType == BossConditionType.OnEnrage)
                {
                    block.conditionType = BossConditionType.PlayerDistanceLessThan;
                }
                else if (block.rulePhase == BossRulePhase.EnragedOnly && block.conditionType == BossConditionType.OnFightStart)
                {
                    block.conditionType = BossConditionType.PlayerDistanceLessThan;
                }
            }

            blockMap[block.blockId] = block;
            BossGraphBlockVisualState state = new BossGraphBlockVisualState();
            state.IsActive = false;
            state.IsOnEnrageRule = block.blockType == BossGraphBlockType.Condition && block.conditionType == BossConditionType.OnEnrage;
            state.IsOnFightStartRule = block.blockType == BossGraphBlockType.Condition && block.conditionType == BossConditionType.OnFightStart;
            state.PriorityRank = 0;
            state.ThreatCost = 0;
            state.HasLinkedCommand = false;
            state.LinkedCommand = BossCommandType.RadialShockwave;
            state.LinkedModifier = BossAttackModifier.None;
            state.StatusHint = BossGraphLayoutHelper.GetDefaultUnwiredHint(block.blockType);
            state.EnglishSentence = "";
            result.BlockStates[block.blockId] = state;
        }
        return blockMap;
    }

    private static Dictionary<string, BossGraphBlockData> BindActionModifiers(
        List<BossGraphLinkData> links,
        Dictionary<string, BossGraphBlockData> blockMap,
        BossRulePresets presets,
        BossGraphCompileResult result)
    {
        Dictionary<string, BossGraphBlockData> modifierByActionId = new Dictionary<string, BossGraphBlockData>();
        for (int i = 0; i < links.Count; i++)
        {
            BossGraphLinkData link = links[i];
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
                modState.StatusHint = "Linked to " + BossGraphLayoutHelper.GetCommandLabel(actionBlock.commandType, presets) + ".";

                BossGraphBlockVisualState actionState = result.BlockStates[actionBlock.blockId];
                actionState.LinkedModifier = modBlock.attackModifier;
            }
        }
        return modifierByActionId;
    }

    private static void CollectConditionActionChains(
        List<BossGraphLinkData> links,
        Dictionary<string, BossGraphBlockData> blockMap,
        List<BossGraphLinkData> phase1Chains,
        List<BossGraphLinkData> phase2Chains)
    {
        for (int i = 0; i < links.Count; i++)
        {
            BossGraphLinkData link = links[i];
            if (link.linkKind != BossGraphLinkKind.ConditionToAction)
            {
                continue;
            }

            BossGraphBlockData condBlock;
            if (blockMap.TryGetValue(link.fromBlockId, out condBlock) == false)
            {
                continue;
            }

            if (condBlock.rulePhase == BossRulePhase.EnragedOnly) { phase2Chains.Add(link); }
            else { phase1Chains.Add(link); }
        }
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

            BossRuleData rule = CreateRuleFromChain(cond, act, mod, presets);
            outputRules.Add(rule);

            bool isOnEnrage = rule.conditionType == BossConditionType.OnEnrage;
            bool isOnFightStart = rule.conditionType == BossConditionType.OnFightStart;
            bool isOneShot = isOnEnrage == true || isOnFightStart == true;
            int rank = 0;
            if (isOneShot == false)
            {
                normalPriorityCounter = normalPriorityCounter + 1;
                rank = normalPriorityCounter;
            }

            ApplyCompiledChainStates(cond, act, mod, rule, isOnEnrage, isOnFightStart, rank, presets, result);
        }
    }

    private static BossRuleData CreateRuleFromChain(
        BossGraphBlockData cond,
        BossGraphBlockData act,
        BossGraphBlockData mod,
        BossRulePresets presets)
    {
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
                rule.customBurstDelays = BossGraphHydrator.CopyBurstDelays(mod.customBurstDelays, false);
            }
        }
        else
        {
            rule.attackModifier = BossAttackModifier.None;
        }

        rule.threatCost = presets.CalculateThreatCost(rule);
        return rule;
    }

    private static void ApplyCompiledChainStates(
        BossGraphBlockData cond,
        BossGraphBlockData act,
        BossGraphBlockData mod,
        BossRuleData rule,
        bool isOnEnrage,
        bool isOnFightStart,
        int rank,
        BossRulePresets presets,
        BossGraphCompileResult result)
    {
        bool isOneShot = isOnEnrage == true || isOnFightStart == true;
        string sentence = BossGraphLayoutHelper.BuildEnglishSentence(rule, presets);

        BossGraphBlockVisualState condState = result.BlockStates[cond.blockId];
        condState.IsActive = true;
        condState.IsOnEnrageRule = isOnEnrage;
        condState.IsOnFightStartRule = isOnFightStart;
        if (isOnEnrage == true)
        {
            condState.StatusHint = "Fires once on Enrage.";
        }
        else if (isOnFightStart == true)
        {
            condState.StatusHint = "Fires once at fight start.";
        }
        else
        {
            if (condState.PriorityRank == 0 || rank < condState.PriorityRank) { condState.PriorityRank = rank; }
            condState.StatusHint = "Active rule (Priority " + condState.PriorityRank.ToString() + ").";
        }

        BossGraphBlockVisualState actState = result.BlockStates[act.blockId];
        actState.IsActive = true;
        actState.IsOnEnrageRule = isOnEnrage;
        actState.IsOnFightStartRule = isOnFightStart;
        actState.LinkedModifier = rule.attackModifier;
        actState.ThreatCost = rule.threatCost;
        actState.EnglishSentence = sentence;
        if (isOnEnrage == true)
        {
            actState.StatusHint = "Phase 2 opener (fires once).";
        }
        else if (isOnFightStart == true)
        {
            actState.StatusHint = "Fight start opener (fires once).";
        }
        else
        {
            if (actState.PriorityRank == 0 || rank < actState.PriorityRank) { actState.PriorityRank = rank; }
            actState.StatusHint = "Active rule (Priority " + actState.PriorityRank.ToString() + ").";
        }

        if (mod != null)
        {
            BossGraphBlockVisualState modState = result.BlockStates[mod.blockId];
            modState.IsActive = true;
            modState.IsOnEnrageRule = isOnEnrage;
            modState.IsOnFightStartRule = isOnFightStart;
            if (isOneShot == false && (modState.PriorityRank == 0 || rank < modState.PriorityRank))
            {
                modState.PriorityRank = rank;
            }
        }
    }

    private static int PopulateIncompleteBlockPreviews(
        List<BossGraphBlockData> blocks,
        Dictionary<string, BossGraphBlockData> modifierByActionId,
        BossRulePresets presets,
        BossGraphCompileResult result)
    {
        int incompleteCount = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            BossGraphBlockData block = blocks[i];
            if (block == null) { continue; }

            BossGraphBlockVisualState state;
            if (result.BlockStates.TryGetValue(block.blockId, out state) == true && state.IsActive == false)
            {
                incompleteCount = incompleteCount + 1;
                if (block.blockType == BossGraphBlockType.Action)
                {
                    BossRuleData previewRule = new BossRuleData();
                    previewRule.commandType = block.commandType;
                    previewRule.windupDuration = block.windupDuration;
                    previewRule.cooldownDuration = block.cooldownDuration;
                    previewRule.damage = block.damage;
                    previewRule.radius = block.radius;
                    BossGraphBlockData mod;
                    if (modifierByActionId.TryGetValue(block.blockId, out mod) == true && mod != null)
                    {
                        previewRule.attackModifier = mod.attackModifier;
                    }
                    state.ThreatCost = presets.CalculateThreatCost(previewRule);
                }
            }
        }
        return incompleteCount;
    }
}
