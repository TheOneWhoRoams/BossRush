using System;
using System.Collections.Generic;

public enum BossConditionType
{
    PlayerDistanceLessThan = 0
}

public enum BossCommandType
{
    RadialShockwave = 0
}

public enum BossRulePhase
{
    Always = 0,
    EnragedOnly = 1
}

public enum BossEnrageModifier
{
    None = 0,
    FasterCooldowns = 1,
    FasterWindups = 2,
    Relentless = 3
}

[Serializable]
public class BossRuleData
{
    public string nodeId = "";
    public string nextNodeId = "";
    public float uiPosX = 0f;
    public float uiPosY = 0f;

    public BossConditionType conditionType = BossConditionType.PlayerDistanceLessThan;
    public float conditionThreshold = 12f;
    public BossRulePhase rulePhase = BossRulePhase.Always;
    public BossCommandType commandType = BossCommandType.RadialShockwave;
    public float windupDuration = 1.2f;
    public float recoveryDuration = 1.0f;
    public float cooldownDuration = 4.0f;
    public float damage = 25f;
    public float radius = 10f;
    public float poiseDamage = 100f;
    public float knockbackForce = 18f;
    public float knockbackUpwardForce = 6f;
    public int threatCost = 10;
}

[Serializable]
public class BossBlueprintData
{
    public string blueprintName = "Default_Boss_Blueprint";
    public int maxThreatBudget = 100;
    public float enrageHealthRatio = 0.5f;
    public BossEnrageModifier enrageModifier = BossEnrageModifier.None;
    public int enrageThreatCost = 0;
    public List<BossRuleData> rules = new List<BossRuleData>();

    public int CalculateTotalThreatCost()
    {
        int totalCost = 0;

        if (enrageThreatCost > 0)
        {
            totalCost = totalCost + enrageThreatCost;
        }

        if (rules == null)
        {
            return totalCost;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            BossRuleData currentRule = rules[i];
            if (currentRule == null)
            {
                continue;
            }

            if (currentRule.threatCost > 0)
            {
                totalCost = totalCost + currentRule.threatCost;
            }
        }

        return totalCost;
    }

    public static BossBlueprintData CreateDefaultVerticalSlice()
    {
        BossBlueprintData blueprint = new BossBlueprintData();
        blueprint.blueprintName = "Tree_VerticalSlice";
        blueprint.maxThreatBudget = 100;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.None;
        blueprint.enrageThreatCost = 0;
        blueprint.rules = new List<BossRuleData>();

        BossRuleData shockwaveRule = new BossRuleData();
        shockwaveRule.nodeId = "node_1";
        shockwaveRule.nextNodeId = "";
        shockwaveRule.uiPosX = 0f;
        shockwaveRule.uiPosY = 0f;
        shockwaveRule.conditionType = BossConditionType.PlayerDistanceLessThan;
        shockwaveRule.conditionThreshold = 12f;
        shockwaveRule.commandType = BossCommandType.RadialShockwave;
        shockwaveRule.windupDuration = 1.2f;
        shockwaveRule.recoveryDuration = 1.0f;
        shockwaveRule.cooldownDuration = 4.0f;
        shockwaveRule.damage = 25f;
        shockwaveRule.radius = 10f;
        shockwaveRule.poiseDamage = 100f;
        shockwaveRule.knockbackForce = 18f;
        shockwaveRule.knockbackUpwardForce = 6f;
        shockwaveRule.threatCost = 10;

        blueprint.rules.Add(shockwaveRule);
        return blueprint;
    }
}
