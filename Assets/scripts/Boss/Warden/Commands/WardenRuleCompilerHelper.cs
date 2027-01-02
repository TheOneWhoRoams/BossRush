public static class WardenRuleCompilerHelper
{
    public static void RegisterWardenRules(BossRuleCompiler compiler)
    {
        if (compiler == null)
        {
            return;
        }

        compiler.RegisterCondition(BossConditionType.MirrorIsActive, CreateMirrorIsActiveCondition);

        compiler.RegisterCommand(BossCommandType.WardenReflectedLaser, CreateReflectedLaserCommand);
        compiler.RegisterCommand(BossCommandType.WardenJavelinThrow, CreateJavelinThrowCommand);
        compiler.RegisterCommand(BossCommandType.WardenShardAssault, CreateShardAssaultCommand);
        compiler.RegisterCommand(BossCommandType.WardenSpearRush, CreateSpearRushCommand);
        compiler.RegisterCommand(BossCommandType.WardenTwinSwordCross, CreateTwinSwordCrossCommand);
        compiler.RegisterCommand(BossCommandType.WardenCavalryCharge, CreateCavalryChargeCommand);
        compiler.RegisterCommand(BossCommandType.WardenAscension, CreateAscensionCommand);
        compiler.RegisterCommand(BossCommandType.WardenFinalMeasure, CreateFinalMeasureCommand);
    }

    private static ICondition CreateMirrorIsActiveCondition(BossRuleData ruleData)
    {
        return new MirrorIsActiveCondition();
    }

    private static IBossCommand CreateReflectedLaserCommand(BossRuleData ruleData)
    {
        return new WardenReflectedLaserCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateJavelinThrowCommand(BossRuleData ruleData)
    {
        return new WardenJavelinThrowCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateShardAssaultCommand(BossRuleData ruleData)
    {
        return new WardenShardAssaultCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateSpearRushCommand(BossRuleData ruleData)
    {
        return new WardenSpearRushCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateTwinSwordCrossCommand(BossRuleData ruleData)
    {
        return new WardenTwinSwordCrossCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateCavalryChargeCommand(BossRuleData ruleData)
    {
        return new WardenCavalryChargeCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateAscensionCommand(BossRuleData ruleData)
    {
        return new WardenAscensionCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }

    private static IBossCommand CreateFinalMeasureCommand(BossRuleData ruleData)
    {
        return new WardenFinalMeasureCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.placesMirror,
            ruleData.attackModifier
        );
    }
}
