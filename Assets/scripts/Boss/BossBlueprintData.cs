using System;
using System.Collections.Generic;

public enum BossConditionType
{
    PlayerDistanceLessThan = 0,
    PlayerDistanceGreaterThan = 1,
    OnEnrage = 2,
    OnFightStart = 3,
    MirrorIsActive = 4
}

public enum BossCommandType
{
    RadialShockwave = 0,
    RootSweep = 1,
    VineLashCombo = 2,
    FocusLens = 3,
    Bloom = 4,
    GlyphRupture = 5,
    RoundRobinBeams = 6,
    BuzzsawCore = 7,
    WardenReflectedLaser = 100,
    WardenJavelinThrow = 101,
    WardenShardAssault = 102,
    WardenSpearRush = 103,
    WardenCavalryCharge = 104,
    WardenAscension = 105,
    WardenFinalMeasure = 106,
    WardenTwinSwordCross = 107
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
    GlyphRupture_CompactRepel = 503,

    // Round-Robin Beams (600s)
    RoundRobin_TwinSpokes = 601,
    RoundRobin_ReverseSweep = 602,

    // Buzzsaw Core (700s)
    BuzzsawCore_OrbitSweep = 701,
    BuzzsawCore_DoublePass = 702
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
    public bool placesMirror = false;
}

[Serializable]
public class BossBlueprintData
{
    public string blueprintName = "My Boss";
    public BossArchetypeId bossArchetype = BossArchetypeId.CorruptedTree;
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

        return totalCost + SumRuleThreatCostForPhase(BossRulePhase.Always);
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

        return totalCost + SumRuleThreatCostForPhase(BossRulePhase.EnragedOnly);
    }

    public int CalculateTotalThreatCost()
    {
        return CalculateBaseThreatCost() + CalculateEnrageTotalThreatCost();
    }

    public static BossBlueprintData CreateDefaultVerticalSlice()
    {
        return BossDefaultBlueprintFactory.CreateDefaultVerticalSlice();
    }

    private int SumRuleThreatCostForPhase(BossRulePhase phase)
    {
        if (rules == null)
        {
            return 0;
        }

        int phaseCost = 0;
        for (int i = 0; i < rules.Count; i++)
        {
            BossRuleData currentRule = rules[i];
            if (currentRule == null || currentRule.rulePhase != phase)
            {
                continue;
            }

            if (currentRule.threatCost > 0)
            {
                phaseCost = phaseCost + currentRule.threatCost;
            }
        }

        return phaseCost;
    }
}
