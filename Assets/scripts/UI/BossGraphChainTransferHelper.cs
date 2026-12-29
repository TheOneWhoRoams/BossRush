using System.Collections.Generic;
using UnityEngine;

public static class BossGraphChainTransferHelper
{
    public static List<BossGraphBlockData> CollectConnectedChain(BossBlueprintData blueprint, string startBlockId)
    {
        List<BossGraphBlockData> result = new List<BossGraphBlockData>();
        if (blueprint == null || blueprint.graphBlocks == null || string.IsNullOrEmpty(startBlockId) == true)
        {
            return result;
        }

        Dictionary<string, BossGraphBlockData> byId = new Dictionary<string, BossGraphBlockData>();
        for (int i = 0; i < blueprint.graphBlocks.Count; i++)
        {
            BossGraphBlockData block = blueprint.graphBlocks[i];
            if (block != null && string.IsNullOrEmpty(block.blockId) == false)
            {
                byId[block.blockId] = block;
            }
        }

        if (byId.ContainsKey(startBlockId) == false)
        {
            return result;
        }

        HashSet<string> visited = new HashSet<string>();
        Queue<string> queue = new Queue<string>();
        visited.Add(startBlockId);
        queue.Enqueue(startBlockId);

        while (queue.Count > 0)
        {
            string currentId = queue.Dequeue();
            BossGraphBlockData currentBlock;
            if (byId.TryGetValue(currentId, out currentBlock) == true)
            {
                result.Add(currentBlock);
            }

            if (blueprint.graphLinks == null)
            {
                continue;
            }

            for (int i = 0; i < blueprint.graphLinks.Count; i++)
            {
                BossGraphLinkData link = blueprint.graphLinks[i];
                if (link == null)
                {
                    continue;
                }

                string neighborId = null;
                if (link.fromBlockId == currentId)
                {
                    neighborId = link.toBlockId;
                }
                else if (link.toBlockId == currentId)
                {
                    neighborId = link.fromBlockId;
                }

                if (string.IsNullOrEmpty(neighborId) == false && visited.Contains(neighborId) == false)
                {
                    visited.Add(neighborId);
                    queue.Enqueue(neighborId);
                }
            }
        }

        return result;
    }

    public static void ApplyPhaseAndOffset(
        List<BossGraphBlockData> chain,
        string anchorBlockId,
        BossRulePhase targetPhase,
        Vector2 originalAnchorPos,
        Vector2 dropLocalPos)
    {
        if (chain == null || chain.Count == 0)
        {
            return;
        }

        Vector2 delta = dropLocalPos - originalAnchorPos;

        for (int i = 0; i < chain.Count; i++)
        {
            BossGraphBlockData block = chain[i];
            block.rulePhase = targetPhase;
            ConvertPhaseSpecificCondition(block, targetPhase);

            if (block.blockId == anchorBlockId)
            {
                block.uiPosX = dropLocalPos.x;
                block.uiPosY = dropLocalPos.y;
            }
            else
            {
                block.uiPosX = block.uiPosX + delta.x;
                block.uiPosY = block.uiPosY + delta.y;
            }
        }
    }

    public static void ConvertPhaseSpecificCondition(BossGraphBlockData block, BossRulePhase targetPhase)
    {
        if (block == null || block.blockType != BossGraphBlockType.Condition)
        {
            return;
        }

        if (targetPhase == BossRulePhase.EnragedOnly && block.conditionType == BossConditionType.OnFightStart)
        {
            block.conditionType = BossConditionType.OnEnrage;
        }
        else if (targetPhase == BossRulePhase.Always && block.conditionType == BossConditionType.OnEnrage)
        {
            block.conditionType = BossConditionType.OnFightStart;
        }
    }

    public static string FormatPhaseName(BossRulePhase phase)
    {
        if (phase == BossRulePhase.EnragedOnly)
        {
            return "Phase 2 (Enraged)";
        }
        return "Phase 1 (Standard)";
    }
}
