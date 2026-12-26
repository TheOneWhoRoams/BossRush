using System;
using System.Collections.Generic;

public enum BossConditionType
{
    PlayerDistanceLessThan = 0,
    PlayerDistanceGreaterThan = 1
}

public enum BossCommandType
{
    RadialShockwave = 0,
    RootSweep = 1,
    VineLashCombo = 2,
    FocusLens = 3,
    Bloom = 4,
    GlyphRupture = 5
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

public enum BossHealPunishMode
{
    Off = 0,
    PunishInNeutral = 1,
    Strict = 2
}

public enum BossAttackModifier
{
    None = 0,

    // Vine Lash Combo (100s)
    VineLash_TrunkSpin90 = 101,
    VineLash_TruncatedMixUp = 102,
    VineLash_StandaloneSlam = 103,

    // Root Sweep (200s)
    RootSweep_EchoingStrike = 201,
    RootSweep_HighSweep = 202,

    // Focus Lens (300s)
    FocusLens_ChargeMixUp = 301,
    FocusLens_BurstFire = 302,
    FocusLens_ChasingBeam = 303,

    // Bloom (400s)
    Bloom_Staggered = 401,
    Bloom_PursuitOrb = 402,
    Bloom_Minefield = 403,

    // Glyph Rupture (500s)
    GlyphRupture_Aftershock = 501,
    GlyphRupture_InvertedSequence = 502,
    GlyphRupture_CompactRepel = 503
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
    public BossAttackModifier attackModifier = BossAttackModifier.None;
    public float[] customBurstDelays = new float[] { 0.58f, 1.18f };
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
    public int maxEnrageThreatBudget = 150;
    public float enrageHealthRatio = 0.5f;
    public BossEnrageModifier enrageModifier = BossEnrageModifier.None;
    public int enrageThreatCost = 0;
    public BossHealPunishMode healPunishMode = BossHealPunishMode.Off;
    public int healPunishThreatCost = 0;
    public List<BossRuleData> rules = new List<BossRuleData>();

    public int CalculateBaseThreatCost()
    {
        int totalCost = 0;

        if (healPunishThreatCost > 0)
        {
            totalCost = totalCost + healPunishThreatCost;
        }

        if (rules == null)
        {
            return totalCost;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            BossRuleData currentRule = rules[i];
            if (currentRule == null || currentRule.rulePhase != BossRulePhase.Always)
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

    public int CalculateEnrageTotalThreatCost()
    {
        if (enrageHealthRatio <= 0.001f)
        {
            return 0;
        }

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
            if (currentRule == null || currentRule.rulePhase != BossRulePhase.EnragedOnly)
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

    public int CalculateTotalThreatCost()
    {
        return CalculateBaseThreatCost() + CalculateEnrageTotalThreatCost();
    }

    public static BossBlueprintData CreateDefaultVerticalSlice()
    {
        BossBlueprintData blueprint = new BossBlueprintData();
        blueprint.blueprintName = "Tree_Boss01_BaseKit";
        blueprint.maxThreatBudget = 100;
        blueprint.maxEnrageThreatBudget = 150;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.None;
        blueprint.enrageThreatCost = 0;
        blueprint.healPunishMode = BossHealPunishMode.PunishInNeutral;
        blueprint.healPunishThreatCost = 8;
        blueprint.rules = new List<BossRuleData>();

        BossRuleData glyphRuptureRule = CreateRule(
            "node_1",
            0f,
            180f,
            BossConditionType.PlayerDistanceLessThan,
            6f,
            BossCommandType.GlyphRupture,
            1.2f,
            1.3f,
            6.5f,
            25f,
            10f,
            100f,
            22f,
            6.5f,
            28
        );

        BossRuleData vineLashRule = CreateRule(
            "node_2",
            0f,
            60f,
            BossConditionType.PlayerDistanceLessThan,
            12f,
            BossCommandType.VineLashCombo,
            1.2f,
            1.0f,
            4.0f,
            25f,
            10f,
            90f,
            14f,
            4f,
            32
        );

        BossRuleData focusLensRule = CreateRule(
            "node_3",
            0f,
            -60f,
            BossConditionType.PlayerDistanceGreaterThan,
            18f,
            BossCommandType.FocusLens,
            1.2f,
            1.65f,
            6.5f,
            40f,
            10f,
            100f,
            14f,
            4f,
            36
        );

        BossRuleData bloomRule = CreateRule(
            "node_4",
            0f,
            -180f,
            BossConditionType.PlayerDistanceGreaterThan,
            6f,
            BossCommandType.Bloom,
            1.2f,
            1.0f,
            10.0f,
            25f,
            10f,
            40f,
            10f,
            3f,
            28
        );

        BossRuleData rootSweepRule = CreateRule(
            "node_5",
            0f,
            -300f,
            BossConditionType.PlayerDistanceGreaterThan,
            6f,
            BossCommandType.RootSweep,
            1.2f,
            1.0f,
            6.5f,
            25f,
            10f,
            70f,
            12f,
            4f,
            28
        );

        blueprint.rules.Add(glyphRuptureRule);
        blueprint.rules.Add(vineLashRule);
        blueprint.rules.Add(focusLensRule);
        blueprint.rules.Add(bloomRule);
        blueprint.rules.Add(rootSweepRule);
        return blueprint;
    }

    private static BossRuleData CreateRule(
        string nodeId,
        float posX,
        float posY,
        BossConditionType conditionType,
        float conditionThreshold,
        BossCommandType commandType,
        float windupDuration,
        float recoveryDuration,
        float cooldownDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        int threatCost)
    {
        BossRuleData rule = new BossRuleData();
        rule.nodeId = nodeId;
        rule.nextNodeId = "";
        rule.uiPosX = posX;
        rule.uiPosY = posY;
        rule.conditionType = conditionType;
        rule.conditionThreshold = conditionThreshold;
        rule.rulePhase = BossRulePhase.Always;
        rule.commandType = commandType;
        rule.attackModifier = BossAttackModifier.None;
        rule.customBurstDelays = new float[] { 0.58f, 1.18f };
        rule.windupDuration = windupDuration;
        rule.recoveryDuration = recoveryDuration;
        rule.cooldownDuration = cooldownDuration;
        rule.damage = damage;
        rule.radius = radius;
        rule.poiseDamage = poiseDamage;
        rule.knockbackForce = knockbackForce;
        rule.knockbackUpwardForce = knockbackUpwardForce;
        rule.threatCost = threatCost;
        return rule;
    }
}
