using System.Collections.Generic;

public static class BossDefaultBlueprintFactory
{
    public static BossBlueprintData CreateDefaultForArchetype(BossArchetypeId archetype)
    {
        if (archetype == BossArchetypeId.CorruptedTree)
        {
            return CreateDefaultVerticalSlice();
        }

        if (archetype == BossArchetypeId.CrystallineWarden)
        {
            return CreateDefaultCrystallineWarden();
        }

        BossArchetypeDefinition def = BossArchetypeCatalog.Get(archetype);
        BossBlueprintData blueprint = new BossBlueprintData();
        blueprint.bossArchetype = archetype;
        if (def != null && string.IsNullOrEmpty(def.DefaultBlueprintName) == false)
        {
            blueprint.blueprintName = def.DefaultBlueprintName;
        }
        else
        {
            blueprint.blueprintName = "My Boss";
        }
        blueprint.maxThreatBudget = 100;
        blueprint.maxEnrageThreatBudget = 150;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.None;
        blueprint.enrageThreatCost = 0;
        blueprint.healPunishMode = BossHealPunishMode.Off;
        blueprint.healPunishThreatCost = 0;
        blueprint.paceMode = BossPaceMode.Normal;
        blueprint.rules = new List<BossRuleData>();
        return blueprint;
    }

    public static BossBlueprintData CreateDefaultCrystallineWarden()
    {
        return WardenDefaultBlueprintFactory.CreateDefaultCrystallineWarden();
    }

    public static BossBlueprintData CreateDefaultVerticalSlice()
    {
        BossBlueprintData blueprint = new BossBlueprintData();
        blueprint.blueprintName = "CorruptedTree_Boss01";
        blueprint.bossArchetype = BossArchetypeId.CorruptedTree;
        blueprint.maxThreatBudget = 100;
        blueprint.maxEnrageThreatBudget = 150;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.FasterCooldowns;
        blueprint.enrageThreatCost = 14;
        blueprint.healPunishMode = BossHealPunishMode.PunishInNeutral;
        blueprint.healPunishThreatCost = 8;
        blueprint.paceMode = BossPaceMode.Normal;
        blueprint.rules = new List<BossRuleData>();

        AddPhase1DefaultRules(blueprint.rules);
        AddPhase2DefaultRules(blueprint.rules);
        return blueprint;
    }

    private static void AddPhase1DefaultRules(List<BossRuleData> rules)
    {
        // Phase 1 (Base) — 8 (HealPunish) + 20 + 16 + 17 + 13 + 16 + 9 = 99 / 100
        rules.Add(CreateRule(
            "node_1",
            -235f,
            310f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            12f,
            BossCommandType.VineLashCombo,
            BossAttackModifier.None,
            1.2f,
            1.50f,
            8.0f,
            25f,
            10f,
            90f,
            14f,
            4f,
            20
        ));

        rules.Add(CreateRule(
            "node_2",
            235f,
            250f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.RootSweep,
            BossAttackModifier.None,
            1.2f,
            1.0f,
            8.0f,
            15f,
            10f,
            70f,
            12f,
            4f,
            16
        ));

        rules.Add(CreateRule(
            "node_3",
            -235f,
            40f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.BuzzsawCore,
            BossAttackModifier.None,
            1.2f,
            1.15f,
            8.0f,
            25f,
            6f,
            85f,
            16f,
            5f,
            17
        ));

        rules.Add(CreateRule(
            "node_4",
            235f,
            -20f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            6f,
            BossCommandType.RoundRobinBeams,
            BossAttackModifier.None,
            1.9f,
            1.45f,
            8.0f,
            25f,
            6f,
            90f,
            14f,
            4f,
            13
        ));

        rules.Add(CreateRule(
            "node_5",
            -235f,
            -230f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.FocusLens,
            BossAttackModifier.None,
            1.9f,
            2.15f,
            8.0f,
            25f,
            10f,
            100f,
            14f,
            4f,
            16
        ));

        rules.Add(CreateRule(
            "node_6",
            235f,
            -290f,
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
        ));
    }

    private static void AddPhase2DefaultRules(List<BossRuleData> rules)
    {
        // Phase 2 (Enraged at 50% Health) — 14 (FasterCooldowns) + 14 (OnEnrage) + 26 + 22 + 28 + 23 + 21 = 148 / 150
        rules.Add(CreateRule(
            "node_7",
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
            14
        ));

        rules.Add(CreateRule(
            "node_8",
            235f,
            300f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            12f,
            BossCommandType.VineLashCombo,
            BossAttackModifier.VineLash_TrunkSpin90,
            1.2f,
            1.50f,
            8.0f,
            25f,
            10f,
            90f,
            14f,
            4f,
            26
        ));

        rules.Add(CreateRule(
            "node_9",
            -235f,
            90f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.RootSweep,
            BossAttackModifier.RootSweep_HighSweep,
            1.2f,
            1.0f,
            8.0f,
            15f,
            10f,
            70f,
            12f,
            4f,
            22
        ));

        rules.Add(CreateRule(
            "node_10",
            235f,
            30f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.BuzzsawCore,
            BossAttackModifier.BuzzsawCore_OrbitSweep,
            1.2f,
            1.15f,
            8.0f,
            25f,
            10f,
            85f,
            16f,
            5f,
            28
        ));

        rules.Add(CreateRule(
            "node_11",
            -235f,
            -180f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            6f,
            BossCommandType.RoundRobinBeams,
            BossAttackModifier.RoundRobin_ReverseSweep,
            1.9f,
            1.45f,
            8.0f,
            25f,
            10f,
            90f,
            14f,
            4f,
            23
        ));

        rules.Add(CreateRule(
            "node_12",
            235f,
            -240f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            12f,
            BossCommandType.FocusLens,
            BossAttackModifier.FocusLens_ChargeMixUp,
            1.9f,
            2.15f,
            8.0f,
            25f,
            10f,
            100f,
            14f,
            4f,
            21
        ));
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
