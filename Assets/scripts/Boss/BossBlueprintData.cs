using System;
using System.Collections.Generic;

public enum BossConditionType
{
    PlayerDistanceLessThan = 0,
    PlayerDistanceGreaterThan = 1,
    OnEnrage = 2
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

public enum BossPaceMode
{
    Normal = 0,
    Deliberate = 1,
    Aggressive = 2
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

public enum BossGraphBlockType
{
    Condition = 0,
    Action = 1,
    Modifier = 2
}

public enum BossGraphLinkKind
{
    ConditionToAction = 0,
    ActionToModifier = 1
}

[Serializable]
public class BossGraphBlockData
{
    public string blockId = "";
    public BossGraphBlockType blockType = BossGraphBlockType.Condition;
    public BossRulePhase rulePhase = BossRulePhase.Always;
    public float uiPosX = 0f;
    public float uiPosY = 0f;

    // Condition properties
    public BossConditionType conditionType = BossConditionType.PlayerDistanceLessThan;
    public float conditionThreshold = 12f;

    // Action properties
    public BossCommandType commandType = BossCommandType.RadialShockwave;
    public float windupDuration = 1.2f;
    public float recoveryDuration = 1.0f;
    public float cooldownDuration = 4.5f;
    public float damage = 25f;
    public float radius = 10f;
    public float poiseDamage = 100f;
    public float knockbackForce = 18f;
    public float knockbackUpwardForce = 6f;

    // Modifier properties
    public BossAttackModifier attackModifier = BossAttackModifier.None;
    public float[] customBurstDelays = new float[] { 0.58f, 1.18f };
}

[Serializable]
public class BossGraphLinkData
{
    public string fromBlockId = "";
    public string toBlockId = "";
    public BossGraphLinkKind linkKind = BossGraphLinkKind.ConditionToAction;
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
    public string blueprintName = "My Boss";
    public int maxThreatBudget = 100;
    public int maxEnrageThreatBudget = 150;
    public float enrageHealthRatio = 0.5f;
    public BossEnrageModifier enrageModifier = BossEnrageModifier.None;
    public int enrageThreatCost = 0;
    public BossHealPunishMode healPunishMode = BossHealPunishMode.Off;
    public int healPunishThreatCost = 0;
    public BossPaceMode paceMode = BossPaceMode.Normal;
    public List<BossRuleData> rules = new List<BossRuleData>();
    public List<BossGraphBlockData> graphBlocks = new List<BossGraphBlockData>();
    public List<BossGraphLinkData> graphLinks = new List<BossGraphLinkData>();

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
        blueprint.blueprintName = "CorruptedTree_Boss01";
        blueprint.maxThreatBudget = 100;
        blueprint.maxEnrageThreatBudget = 150;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.FasterCooldowns;
        blueprint.enrageThreatCost = 14;
        blueprint.healPunishMode = BossHealPunishMode.PunishInNeutral;
        blueprint.healPunishThreatCost = 8;
        blueprint.paceMode = BossPaceMode.Normal;
        blueprint.rules = new List<BossRuleData>();

        // Phase 1 (Base) — 8 (HealPunish) + 23 + 19 + 20 + 9 + 20 = 99 / 100
        BossRuleData p1VineLash = CreateRule(
            "node_1",
            -235f,
            290f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            12f,
            BossCommandType.VineLashCombo,
            BossAttackModifier.None,
            1.2f,
            1.50f,
            4.5f,
            25f,
            10f,
            90f,
            14f,
            4f,
            23
        );

        BossRuleData p1RootSweep = CreateRule(
            "node_2",
            235f,
            230f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.RootSweep,
            BossAttackModifier.None,
            1.2f,
            1.0f,
            4.5f,
            15f,
            10f,
            70f,
            12f,
            4f,
            19
        );

        BossRuleData p1FocusLens = CreateRule(
            "node_3",
            -235f,
            -30f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.FocusLens,
            BossAttackModifier.None,
            1.2f,
            2.15f,
            8.0f,
            25f,
            10f,
            100f,
            14f,
            4f,
            20
        );

        BossRuleData p1Bloom = CreateRule(
            "node_4",
            235f,
            -90f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.Bloom,
            BossAttackModifier.None,
            1.9f,
            1.0f,
            8.0f,
            15f,
            6f,
            40f,
            10f,
            3f,
            9
        );

        BossRuleData p1Shockwave = CreateRule(
            "node_5",
            -235f,
            -260f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            6f,
            BossCommandType.RadialShockwave,
            BossAttackModifier.None,
            1.2f,
            1.0f,
            4.5f,
            25f,
            6f,
            90f,
            18f,
            6f,
            20
        );

        // Phase 2 (Enraged at 50% Health) — 14 (FasterCooldowns) + 15 (OnEnrage) + 16 + 29 + 29 + 26 + 17 = 146 / 150
        BossRuleData p2OnEnrageOpener = CreateRule(
            "node_6",
            -235f,
            360f,
            BossRulePhase.EnragedOnly,
            BossConditionType.OnEnrage,
            12f,
            BossCommandType.GlyphRupture,
            BossAttackModifier.None,
            1.9f,
            1.3f,
            8.0f,
            40f,
            14f,
            110f,
            28f,
            7f,
            15
        );

        BossRuleData p2GlyphRupture = CreateRule(
            "node_7",
            -235f,
            315f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            6f,
            BossCommandType.GlyphRupture,
            BossAttackModifier.None,
            1.9f,
            1.3f,
            8.0f,
            25f,
            10f,
            100f,
            26f,
            7f,
            16
        );

        BossRuleData p2VineLashSpin = CreateRule(
            "node_8",
            235f,
            275f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            12f,
            BossCommandType.VineLashCombo,
            BossAttackModifier.VineLash_TrunkSpin90,
            1.2f,
            1.50f,
            4.5f,
            25f,
            10f,
            90f,
            14f,
            4f,
            29
        );

        BossRuleData p2HighSweep = CreateRule(
            "node_9",
            -235f,
            25f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.RootSweep,
            BossAttackModifier.RootSweep_HighSweep,
            1.2f,
            1.0f,
            4.5f,
            25f,
            10f,
            70f,
            12f,
            4f,
            29
        );

        BossRuleData p2FocusBurst = CreateRule(
            "node_10",
            235f,
            -35f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.FocusLens,
            BossAttackModifier.FocusLens_BurstFire,
            1.9f,
            2.15f,
            8.0f,
            25f,
            10f,
            100f,
            14f,
            4f,
            26
        );

        BossRuleData p2BloomMinefield = CreateRule(
            "node_11",
            -235f,
            -265f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.Bloom,
            BossAttackModifier.Bloom_Minefield,
            1.9f,
            0.45f,
            8.0f,
            15f,
            10f,
            40f,
            10f,
            3f,
            17
        );

        blueprint.rules.Add(p1VineLash);
        blueprint.rules.Add(p1RootSweep);
        blueprint.rules.Add(p1FocusLens);
        blueprint.rules.Add(p1Bloom);
        blueprint.rules.Add(p1Shockwave);
        blueprint.rules.Add(p2OnEnrageOpener);
        blueprint.rules.Add(p2GlyphRupture);
        blueprint.rules.Add(p2VineLashSpin);
        blueprint.rules.Add(p2HighSweep);
        blueprint.rules.Add(p2FocusBurst);
        blueprint.rules.Add(p2BloomMinefield);
        return blueprint;
    }

    private static BossRuleData CreateRule(
        string nodeId,
        float posX,
        float posY,
        BossRulePhase rulePhase,
        BossConditionType conditionType,
        float conditionThreshold,
        BossCommandType commandType,
        BossAttackModifier attackModifier,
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
        rule.rulePhase = rulePhase;
        rule.commandType = commandType;
        rule.attackModifier = attackModifier;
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
