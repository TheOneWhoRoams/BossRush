using System.Collections.Generic;

public static class BossDefaultBlueprintFactory
{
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

        AddPhase1DefaultRules(blueprint.rules);
        AddPhase2DefaultRules(blueprint.rules);
        return blueprint;
    }

    private static void AddPhase1DefaultRules(List<BossRuleData> rules)
    {
        // Phase 1 (Base) — 8 (HealPunish) + 23 + 19 + 20 + 9 + 20 = 99 / 100
        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));
    }

    private static void AddPhase2DefaultRules(List<BossRuleData> rules)
    {
        // Phase 2 (Enraged at 50% Health) — 14 (FasterCooldowns) + 15 (OnEnrage) + 16 + 29 + 29 + 26 + 17 = 146 / 150
        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
        ));

        rules.Add(CreateRule(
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
