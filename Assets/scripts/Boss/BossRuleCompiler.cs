using System.Collections.Generic;
using UnityEngine;

public class BossRuleCompiler
{
    public delegate ICondition ConditionCreator(BossRuleData ruleData);
    public delegate IBossCommand CommandCreator(BossRuleData ruleData);

    private readonly Dictionary<BossConditionType, ConditionCreator> _conditionCreators;
    private readonly Dictionary<BossCommandType, CommandCreator> _commandCreators;

    public BossRuleCompiler()
    {
        _conditionCreators = new Dictionary<BossConditionType, ConditionCreator>();
        _commandCreators = new Dictionary<BossCommandType, CommandCreator>();

        RegisterDefaultConditions();
        RegisterDefaultCommands();
        WardenRuleCompilerHelper.RegisterWardenRules(this);
    }

    public void RegisterCondition(BossConditionType conditionType, ConditionCreator creator)
    {
        if (creator == null)
        {
            return;
        }

        _conditionCreators[conditionType] = creator;
    }

    public void RegisterCommand(BossCommandType commandType, CommandCreator creator)
    {
        if (creator == null)
        {
            return;
        }

        _commandCreators[commandType] = creator;
    }

    public List<ConditionalCommand> Compile(BossBlueprintData blueprint)
    {
        List<ConditionalCommand> compiledCommands = new List<ConditionalCommand>();

        if (blueprint == null)
        {
            return compiledCommands;
        }

        if (blueprint.rules == null)
        {
            return compiledCommands;
        }

        for (int i = 0; i < blueprint.rules.Count; i++)
        {
            BossRuleData ruleData = blueprint.rules[i];
            ConditionalCommand compiledRule = CompileSingleRule(ruleData, i);

            if (compiledRule != null)
            {
                compiledCommands.Add(compiledRule);
            }
        }

        return compiledCommands;
    }

    public BossRuleData FindOnFightStartRule(BossBlueprintData blueprint)
    {
        if (blueprint == null || blueprint.rules == null)
        {
            return null;
        }

        for (int i = 0; i < blueprint.rules.Count; i++)
        {
            BossRuleData rule = blueprint.rules[i];
            if (rule != null && rule.conditionType == BossConditionType.OnFightStart && rule.rulePhase == BossRulePhase.Always)
            {
                return rule;
            }
        }

        return null;
    }

    public BossRuleData FindOnEnrageRule(BossBlueprintData blueprint)
    {
        if (blueprint == null || blueprint.rules == null)
        {
            return null;
        }

        for (int i = 0; i < blueprint.rules.Count; i++)
        {
            BossRuleData rule = blueprint.rules[i];
            if (rule != null && rule.conditionType == BossConditionType.OnEnrage && rule.rulePhase == BossRulePhase.EnragedOnly)
            {
                return rule;
            }
        }

        return null;
    }

    public IBossCommand CompileCommand(BossRuleData ruleData)
    {
        if (ruleData == null)
        {
            return null;
        }

        CommandCreator commandCreator;
        bool hasCommandCreator = _commandCreators.TryGetValue(ruleData.commandType, out commandCreator);
        if (hasCommandCreator == false || commandCreator == null)
        {
            Debug.LogWarning("BossRuleCompiler: No command registered for " + ruleData.commandType.ToString() + ".");
            return null;
        }

        return commandCreator(ruleData);
    }

    private ConditionalCommand CompileSingleRule(BossRuleData ruleData, int ruleIndex)
    {
        if (ruleData == null)
        {
            return null;
        }

        if (ruleData.conditionType == BossConditionType.OnEnrage || ruleData.conditionType == BossConditionType.OnFightStart)
        {
            return null;
        }

        ConditionCreator conditionCreator;
        bool hasConditionCreator = _conditionCreators.TryGetValue(ruleData.conditionType, out conditionCreator);
        if (hasConditionCreator == false || conditionCreator == null)
        {
            Debug.LogWarning("BossRuleCompiler: No condition registered for " + ruleData.conditionType.ToString() + " at rule index " + ruleIndex.ToString() + ".");
            return null;
        }

        CommandCreator commandCreator;
        bool hasCommandCreator = _commandCreators.TryGetValue(ruleData.commandType, out commandCreator);
        if (hasCommandCreator == false || commandCreator == null)
        {
            Debug.LogWarning("BossRuleCompiler: No command registered for " + ruleData.commandType.ToString() + " at rule index " + ruleIndex.ToString() + ".");
            return null;
        }

        ICondition condition = conditionCreator(ruleData);
        IBossCommand command = commandCreator(ruleData);

        if (condition == null || command == null)
        {
            return null;
        }

        return new ConditionalCommand(
            condition,
            command,
            ruleData.cooldownDuration,
            ruleData.rulePhase,
            ruleData.commandType,
            ruleData.attackModifier
        );
    }

    private void RegisterDefaultConditions()
    {
        RegisterCondition(BossConditionType.PlayerDistanceLessThan, CreatePlayerDistanceLessThanCondition);
        RegisterCondition(BossConditionType.PlayerDistanceGreaterThan, CreatePlayerDistanceGreaterThanCondition);
    }

    private void RegisterDefaultCommands()
    {
        RegisterCommand(BossCommandType.RadialShockwave, CreateRadialShockwaveCommand);
        RegisterCommand(BossCommandType.RootSweep, CreateRootSweepCommand);
        RegisterCommand(BossCommandType.VineLashCombo, CreateVineLashComboCommand);
        RegisterCommand(BossCommandType.FocusLens, CreateFocusLensCommand);
        RegisterCommand(BossCommandType.Bloom, CreateBloomCommand);
        RegisterCommand(BossCommandType.GlyphRupture, CreateGlyphRuptureCommand);
        RegisterCommand(BossCommandType.RoundRobinBeams, CreateRoundRobinBeamsCommand);
        RegisterCommand(BossCommandType.BuzzsawCore, CreateBuzzsawCoreCommand);
    }

    private ICondition CreatePlayerDistanceLessThanCondition(BossRuleData ruleData)
    {
        return new PlayerDistanceLessThanCondition(ruleData.conditionThreshold);
    }

    private ICondition CreatePlayerDistanceGreaterThanCondition(BossRuleData ruleData)
    {
        return new PlayerDistanceGreaterThanCondition(ruleData.conditionThreshold);
    }

    private IBossCommand CreateRadialShockwaveCommand(BossRuleData ruleData)
    {
        return new RadialShockwaveCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce
        );
    }

    private IBossCommand CreateRootSweepCommand(BossRuleData ruleData)
    {
        return new RootSweepCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }

    private IBossCommand CreateVineLashComboCommand(BossRuleData ruleData)
    {
        return new VineLashComboCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }

    private IBossCommand CreateFocusLensCommand(BossRuleData ruleData)
    {
        return new FocusLensCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier,
            ruleData.customBurstDelays
        );
    }

    private IBossCommand CreateBloomCommand(BossRuleData ruleData)
    {
        return new BloomCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }

    private IBossCommand CreateGlyphRuptureCommand(BossRuleData ruleData)
    {
        return new GlyphRuptureCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }

    private IBossCommand CreateRoundRobinBeamsCommand(BossRuleData ruleData)
    {
        return new RoundRobinBeamsCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }

    private IBossCommand CreateBuzzsawCoreCommand(BossRuleData ruleData)
    {
        return new BuzzsawCoreCommand(
            ruleData.windupDuration,
            ruleData.recoveryDuration,
            ruleData.damage,
            ruleData.radius,
            ruleData.poiseDamage,
            ruleData.knockbackForce,
            ruleData.knockbackUpwardForce,
            ruleData.attackModifier
        );
    }
}
