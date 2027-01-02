using System.Collections.Generic;

public static class WardenDefaultBlueprintFactory
{
    public static BossBlueprintData CreateDefaultCrystallineWarden()
    {
        BossBlueprintData blueprint = new BossBlueprintData();
        blueprint.blueprintName = "CrystallineWarden_Boss02";
        blueprint.bossArchetype = BossArchetypeId.CrystallineWarden;
        blueprint.maxThreatBudget = 100;
        blueprint.maxEnrageThreatBudget = 150;
        blueprint.enrageHealthRatio = 0.5f;
        blueprint.enrageModifier = BossEnrageModifier.FasterCooldowns;
        blueprint.enrageThreatCost = 14;
        blueprint.healPunishMode = BossHealPunishMode.PunishInNeutral;
        blueprint.healPunishThreatCost = 8;
        blueprint.paceMode = BossPaceMode.Normal;
        blueprint.rules = new List<BossRuleData>();

        AddPhase1Rules(blueprint.rules);
        AddPhase2Rules(blueprint.rules);
        return blueprint;
    }

    private static void AddPhase1Rules(List<BossRuleData> rules)
    {
        // Phase 1 (Base) — 8 (HealPunish) + 17 + 9 + 19 + 17 + 20 + 9 = 99 / 100
        rules.Add(CreateRule(
            "warden_p1_spear",
            -235f,
            310f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            10f,
            BossCommandType.WardenSpearRush,
            1.0f,
            1.05f,
            6.5f,
            22f,
            6f,
            85f,
            16f,
            4f,
            17,
            true
        ));

        rules.Add(CreateRule(
            "warden_p1_twin_cross",
            -235f,
            180f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceLessThan,
            10f,
            BossCommandType.WardenTwinSwordCross,
            1.9f,
            0.90f,
            8.0f,
            15f,
            6f,
            75f,
            15f,
            4f,
            9,
            false
        ));

        rules.Add(CreateRule(
            "warden_p1_javelin",
            235f,
            250f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            11f,
            BossCommandType.WardenJavelinThrow,
            1.15f,
            1.0f,
            7.0f,
            22f,
            10f,
            80f,
            14f,
            4f,
            19,
            true
        ));

        rules.Add(CreateRule(
            "warden_p1_cavalry",
            -235f,
            40f,
            BossRulePhase.Always,
            BossConditionType.PlayerDistanceGreaterThan,
            14f,
            BossCommandType.WardenCavalryCharge,
            1.35f,
            1.35f,
            9.5f,
            28f,
            7f,
            100f,
            22f,
            6f,
            17,
            true
        ));

        rules.Add(CreateRule(
            "warden_p1_laser",
            235f,
            -20f,
            BossRulePhase.Always,
            BossConditionType.MirrorIsActive,
            0f,
            BossCommandType.WardenReflectedLaser,
            1.2f,
            1.25f,
            8.5f,
            26f,
            10f,
            95f,
            16f,
            4f,
            20,
            false
        ));

        rules.Add(CreateRule(
            "warden_p1_shards",
            -235f,
            -230f,
            BossRulePhase.Always,
            BossConditionType.MirrorIsActive,
            0f,
            BossCommandType.WardenShardAssault,
            1.6f,
            1.40f,
            10.0f,
            18f,
            6f,
            70f,
            12f,
            3f,
            9,
            false
        ));
    }

    private static void AddPhase2Rules(List<BossRuleData> rules)
    {
        // Phase 2 (Enraged at 50% HP) — 14 (FasterCooldowns) + 11 + 13 + 17 + 9 + 19 + 17 + 20 + 9 + 21 = 150 / 150
        rules.Add(CreateRule(
            "warden_p2_enrage_finale",
            -235f,
            380f,
            BossRulePhase.EnragedOnly,
            BossConditionType.OnEnrage,
            0f,
            BossCommandType.WardenFinalMeasure,
            1.9f,
            1.60f,
            28.0f,
            35f,
            10f,
            120f,
            26f,
            7f,
            11,
            false
        ));

        rules.Add(CreateRule(
            "warden_p2_ascension",
            235f,
            320f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.WardenAscension,
            1.9f,
            1.50f,
            26.0f,
            30f,
            6f,
            110f,
            22f,
            6f,
            13,
            false
        ));

        rules.Add(CreateRule(
            "warden_p2_spear",
            -235f,
            140f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            10f,
            BossCommandType.WardenSpearRush,
            1.0f,
            1.00f,
            6.5f,
            25f,
            6f,
            90f,
            18f,
            4f,
            17,
            true
        ));

        rules.Add(CreateRule(
            "warden_p2_twin_cross",
            -235f,
            30f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            10f,
            BossCommandType.WardenTwinSwordCross,
            1.9f,
            0.85f,
            8.0f,
            15f,
            6f,
            80f,
            17f,
            4f,
            9,
            false
        ));

        rules.Add(CreateRule(
            "warden_p2_javelin",
            235f,
            80f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            11f,
            BossCommandType.WardenJavelinThrow,
            1.1f,
            1.00f,
            7.0f,
            25f,
            10f,
            85f,
            16f,
            4f,
            19,
            true
        ));

        rules.Add(CreateRule(
            "warden_p2_cavalry",
            -235f,
            -80f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceGreaterThan,
            14f,
            BossCommandType.WardenCavalryCharge,
            1.35f,
            1.30f,
            9.0f,
            28f,
            7f,
            105f,
            24f,
            6f,
            17,
            true
        ));

        rules.Add(CreateRule(
            "warden_p2_laser",
            235f,
            -140f,
            BossRulePhase.EnragedOnly,
            BossConditionType.MirrorIsActive,
            0f,
            BossCommandType.WardenReflectedLaser,
            1.2f,
            1.20f,
            8.0f,
            28f,
            10f,
            100f,
            18f,
            4f,
            20,
            false
        ));

        rules.Add(CreateRule(
            "warden_p2_shards",
            -235f,
            -280f,
            BossRulePhase.EnragedOnly,
            BossConditionType.MirrorIsActive,
            0f,
            BossCommandType.WardenShardAssault,
            1.6f,
            1.35f,
            9.5f,
            18f,
            6f,
            75f,
            14f,
            3f,
            9,
            false
        ));

        rules.Add(CreateRule(
            "warden_p2_final_measure",
            235f,
            -340f,
            BossRulePhase.EnragedOnly,
            BossConditionType.PlayerDistanceLessThan,
            18f,
            BossCommandType.WardenFinalMeasure,
            1.9f,
            1.60f,
            28.0f,
            35f,
            6f,
            120f,
            26f,
            7f,
            21,
            false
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
        float windupDuration,
        float recoveryDuration,
        float cooldownDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce,
        int threatCost,
        bool placesMirror)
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
        rule.placesMirror = placesMirror;
        return rule;
    }
}
