using UnityEngine;

public class BossBrainSpecialTriggers
{
    private const float FastCooldownMultiplier = 0.75f;
    private const float FastWindupMultiplier = 0.80f;

    private BossHealPunishMonitor _healPunishMonitor;
    private BossRuleData _onFightStartRule;
    private bool _hasPendingOnFightStartMove;
    private bool _hasConsumedOnFightStartMove;
    private BossRuleData _onEnrageRule;
    private bool _hasPendingOnEnrageMove;
    private bool _hasConsumedOnEnrageMove;
    private float _activeEnrageHealthRatio = 0.5f;
    private BossEnrageModifier _activeEnrageModifier = BossEnrageModifier.None;

    public BossHealPunishMode ActiveHealPunishMode
    {
        get
        {
            if (_healPunishMonitor == null)
            {
                return BossHealPunishMode.Off;
            }

            return _healPunishMonitor.Mode;
        }
    }

    public bool HasPendingHealPunish
    {
        get
        {
            if (_healPunishMonitor == null)
            {
                return false;
            }

            return _healPunishMonitor.HasPendingPunish;
        }
    }

    public void Initialize()
    {
        _healPunishMonitor = new BossHealPunishMonitor();
    }

    public void ConfigureForBlueprint(
        BossBlueprintData blueprint,
        BossRuleData onFightStartRule,
        BossRuleData onEnrageRule,
        float fallbackPhase2Ratio)
    {
        _onFightStartRule = onFightStartRule;
        _onEnrageRule = onEnrageRule;

        if (blueprint != null)
        {
            _activeEnrageHealthRatio = Mathf.Clamp01(blueprint.enrageHealthRatio);
            _activeEnrageModifier = blueprint.enrageModifier;
            if (_healPunishMonitor != null)
            {
                _healPunishMonitor.SetMode(blueprint.healPunishMode);
            }
        }
        else
        {
            _activeEnrageHealthRatio = Mathf.Clamp01(fallbackPhase2Ratio);
            _activeEnrageModifier = BossEnrageModifier.None;
            if (_healPunishMonitor != null)
            {
                _healPunishMonitor.SetMode(BossHealPunishMode.Off);
            }
        }
    }

    public void ResetForStop()
    {
        _hasPendingOnFightStartMove = false;
        _hasConsumedOnFightStartMove = false;
        _hasPendingOnEnrageMove = false;
        _hasConsumedOnEnrageMove = false;
        ResetHealPunish();
    }

    public void ArmOnFightStartMove()
    {
        if (_onFightStartRule != null && _hasConsumedOnFightStartMove == false)
        {
            _hasPendingOnFightStartMove = true;
        }
    }

    public void ResetHealPunish()
    {
        if (_healPunishMonitor != null)
        {
            _healPunishMonitor.Reset();
        }
    }

    public void NotifyPlayerHealStarted(bool canConsiderPunish, bool isExecutingCommand, BossContext context, float currentTime)
    {
        if (_healPunishMonitor == null || context == null)
        {
            return;
        }

        _healPunishMonitor.NotifyPlayerHealStarted(
            canConsiderPunish,
            isExecutingCommand,
            context.IsInInterruptibleRecovery,
            currentTime
        );
    }

    public bool ShouldTriggerPhase2(bool isAlreadyPhase2, float currentHealth, float maxHealth)
    {
        if (isAlreadyPhase2 == true || _activeEnrageHealthRatio <= 0.001f)
        {
            return false;
        }

        if (maxHealth <= 0f || currentHealth <= 0f)
        {
            return false;
        }

        float healthRatio = currentHealth / maxHealth;
        if (healthRatio <= _activeEnrageHealthRatio)
        {
            return true;
        }

        return false;
    }

    public void ActivatePhase2(BossContext context, BossTreeVisualController treeVisuals, WardenCombatController wardenCombat = null)
    {
        _hasPendingOnFightStartMove = false;
        _hasConsumedOnFightStartMove = true;

        if (_onEnrageRule != null && _hasConsumedOnEnrageMove == false)
        {
            _hasPendingOnEnrageMove = true;
        }

        if (context != null)
        {
            context.SetPhase2(true);
            ApplyActiveEnrageMultipliers(context);
        }

        if (treeVisuals != null) { treeVisuals.SetPhase2(true); }
        if (wardenCombat != null) { wardenCombat.SetPhase2(true); }
    }

    public bool TryExecutePendingOnFightStartMove(
        BossBrainCommandRunner runner,
        BossRuleCompiler compiler,
        BossContext context,
        bool canConsiderAction,
        bool isInNeutralLockout)
    {
        if (_hasPendingOnFightStartMove == false || _onFightStartRule == null || compiler == null || context == null)
        {
            return false;
        }

        if (canConsiderAction == false || isInNeutralLockout == true || runner.IsExecutingCommand == true)
        {
            return false;
        }

        _hasPendingOnFightStartMove = false;
        _hasConsumedOnFightStartMove = true;

        IBossCommand startCommand = compiler.CompileCommand(_onFightStartRule);
        if (startCommand == null)
        {
            return false;
        }

        context.SetInterruptibleRecovery(false);
        string displayName = ResolveCommandDisplayName(startCommand) + " (On Fight Start)";
        runner.StartCompiledCommand(context, null, _onFightStartRule.commandType, _onFightStartRule.attackModifier, startCommand, displayName);
        return true;
    }

    public bool TryExecutePendingOnEnrageMove(
        BossBrainCommandRunner runner,
        BossRuleCompiler compiler,
        BossContext context,
        bool canConsiderAction)
    {
        if (_hasPendingOnEnrageMove == false || _onEnrageRule == null || compiler == null || context == null)
        {
            return false;
        }

        if (canConsiderAction == false || runner.IsExecutingCommand == true)
        {
            return false;
        }

        _hasPendingOnEnrageMove = false;
        _hasConsumedOnEnrageMove = true;

        IBossCommand enrageCommand = compiler.CompileCommand(_onEnrageRule);
        if (enrageCommand == null)
        {
            return false;
        }

        context.SetInterruptibleRecovery(false);
        string displayName = ResolveCommandDisplayName(enrageCommand) + " (On Enrage)";
        runner.StartCompiledCommand(context, null, _onEnrageRule.commandType, _onEnrageRule.attackModifier, enrageCommand, displayName);
        return true;
    }

    public bool TryExecutePendingHealPunish(
        BossBrainCommandRunner runner,
        BossRuleCompiler compiler,
        BossBlueprintData activeBlueprint,
        BossContext context,
        BossCombatAttackRigs attackRigs,
        bool canConsiderAction)
    {
        if (_healPunishMonitor == null || compiler == null || context == null)
        {
            return false;
        }

        bool shouldCancelRecovery;
        BossRuleData punishRule;
        bool ready = _healPunishMonitor.TryConsumePendingPunish(
            context,
            activeBlueprint,
            Time.time,
            canConsiderAction,
            runner.IsExecutingCommand,
            context.IsInInterruptibleRecovery,
            out shouldCancelRecovery,
            out punishRule
        );

        if (ready == false || punishRule == null)
        {
            return false;
        }

        IBossCommand punishCommand = compiler.CompileCommand(punishRule);
        if (punishCommand == null)
        {
            return false;
        }

        if (shouldCancelRecovery == true)
        {
            runner.CancelActiveCommand(context, attackRigs);
        }

        context.SetInterruptibleRecovery(false);
        string displayName = punishRule.commandType.ToString() + " (Heal Punish)";
        runner.StartCompiledCommand(context, null, punishRule.commandType, punishRule.attackModifier, punishCommand, displayName);
        return true;
    }

    public BossRuleData ResolveManualAttackRule(
        BossBlueprintData activeBlueprint,
        BossCommandType commandType,
        BossAttackModifier overrideModifier,
        bool applyOverride)
    {
        BossRuleData sourceRule = FindBlueprintRuleOrCreateDefault(activeBlueprint, commandType);
        if (applyOverride == true)
        {
            return CloneRuleWithModifier(sourceRule, overrideModifier);
        }

        return sourceRule;
    }

    public string FormatManualCommandName(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return commandType.ToString();
        }

        return commandType.ToString() + " [" + modifier.ToString() + "]";
    }

    public string ResolveCommandDisplayName(IBossCommand command)
    {
        if (command == null)
        {
            return "Idle";
        }

        string typeName = command.GetType().Name;
        if (typeName.EndsWith("Command") == true)
        {
            return typeName.Substring(0, typeName.Length - 7);
        }

        return typeName;
    }

    private void ApplyActiveEnrageMultipliers(BossContext context)
    {
        float cooldownMult = 1f;
        float windupMult = 1f;

        if (_activeEnrageModifier == BossEnrageModifier.FasterCooldowns)
        {
            cooldownMult = FastCooldownMultiplier;
        }
        else if (_activeEnrageModifier == BossEnrageModifier.FasterWindups)
        {
            windupMult = FastWindupMultiplier;
        }
        else if (_activeEnrageModifier == BossEnrageModifier.Relentless)
        {
            cooldownMult = FastCooldownMultiplier;
            windupMult = FastWindupMultiplier;
        }

        context.SetEnrageMultipliers(cooldownMult, windupMult);
    }

    private BossRuleData FindBlueprintRuleOrCreateDefault(BossBlueprintData activeBlueprint, BossCommandType commandType)
    {
        if (activeBlueprint != null && activeBlueprint.rules != null)
        {
            for (int i = 0; i < activeBlueprint.rules.Count; i++)
            {
                BossRuleData candidate = activeBlueprint.rules[i];
                if (candidate != null && candidate.commandType == commandType)
                {
                    return candidate;
                }
            }
        }

        BossRuleData fallback = new BossRuleData();
        fallback.commandType = commandType;
        fallback.windupDuration = 1.2f;
        fallback.recoveryDuration = 1.25f;
        fallback.cooldownDuration = 4.0f;
        fallback.damage = 25f;
        fallback.radius = 10f;
        fallback.poiseDamage = 90f;
        fallback.knockbackForce = 18f;
        fallback.knockbackUpwardForce = 6f;

        if ((int)commandType >= 100)
        {
            fallback.windupDuration = 0.85f;
            fallback.recoveryDuration = 0.90f;
            fallback.cooldownDuration = 5.0f;
            fallback.radius = 12f;
            fallback.poiseDamage = 75f;
            fallback.placesMirror = false;
        }

        return fallback;
    }

    private BossRuleData CloneRuleWithModifier(BossRuleData source, BossAttackModifier modifier)
    {
        BossRuleData copy = new BossRuleData();
        copy.commandType = source.commandType;
        copy.attackModifier = modifier;
        copy.placesMirror = source.placesMirror;
        if (source.customBurstDelays != null && source.customBurstDelays.Length > 0)
        {
            copy.customBurstDelays = new float[source.customBurstDelays.Length];
            for (int i = 0; i < source.customBurstDelays.Length; i++)
            {
                copy.customBurstDelays[i] = source.customBurstDelays[i];
            }
        }
        copy.windupDuration = source.windupDuration;
        copy.recoveryDuration = source.recoveryDuration;
        copy.cooldownDuration = source.cooldownDuration;
        copy.damage = source.damage;
        copy.radius = source.radius;
        copy.poiseDamage = source.poiseDamage;
        copy.knockbackForce = source.knockbackForce;
        copy.knockbackUpwardForce = source.knockbackUpwardForce;
        return copy;
    }
}
