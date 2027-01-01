using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossBrainCommandRunner
{
    private MonoBehaviour _coroutineHost;
    private BossRuleCompiler _compiler;
    private List<ConditionalCommand> _compiledRules;
    private BossBlueprintData _activeBlueprint;
    private BossRuleSelector _ruleSelector;
    private BossPacingController _pacingController;
    private BossBrainSpecialTriggers _specialTriggers;

    private bool _hasEnragedRuleset;
    private bool _hasLastExecutedCommand;
    private BossCommandType _lastExecutedCommandType = BossCommandType.RadialShockwave;

    private Coroutine _activeCommandCoroutine;
    private IBossCommand _activeCommand;
    private ConditionalCommand _activeConditionalRule;
    private BossCommandType _activeCommandType = BossCommandType.RadialShockwave;
    private BossAttackModifier _activeAttackModifier = BossAttackModifier.None;
    private bool _applyPostAttackLockoutOnFinish;
    private string _activeCommandName = "Idle";
    private bool _isExecutingCommand;

    public string ActiveCommandName { get { return _activeCommandName; } }
    public bool IsExecutingCommand { get { return _isExecutingCommand; } }
    public BossBlueprintData ActiveBlueprint { get { return _activeBlueprint; } }
    public BossBrainSpecialTriggers SpecialTriggers { get { return _specialTriggers; } }

    public BossPaceMode ActivePaceMode
    {
        get { if (_pacingController == null) { return BossPaceMode.Normal; } return _pacingController.PaceMode; }
    }

    public BossHealPunishMode ActiveHealPunishMode
    {
        get { if (_specialTriggers == null) { return BossHealPunishMode.Off; } return _specialTriggers.ActiveHealPunishMode; }
    }

    public bool HasCompiledRules
    {
        get { if (_compiledRules != null && _compiledRules.Count > 0) { return true; } return false; }
    }

    public void Initialize(MonoBehaviour coroutineHost)
    {
        _coroutineHost = coroutineHost;
        _compiler = new BossRuleCompiler();
        _compiledRules = new List<ConditionalCommand>();
        _ruleSelector = new BossRuleSelector();
        _pacingController = new BossPacingController();
        _specialTriggers = new BossBrainSpecialTriggers();
        _specialTriggers.Initialize();
    }

    public float GetRemainingNeutralLockout(float currentTime)
    {
        if (_pacingController == null)
        {
            return 0f;
        }

        return _pacingController.GetRemainingLockout(currentTime);
    }

    public bool IsInNeutralLockout(float currentTime)
    {
        if (_pacingController != null && _pacingController.IsInNeutralLockout(currentTime) == true)
        {
            return true;
        }

        return false;
    }

    public void StartEncounterGrace(float currentTime)
    {
        if (_pacingController != null)
        {
            _pacingController.StartEncounterGrace(currentTime);
        }

        if (_specialTriggers != null)
        {
            _specialTriggers.ArmOnFightStartMove();
        }
    }

    public void ApplyPostStaggerBreather(float currentTime)
    {
        if (_pacingController != null)
        {
            _pacingController.ApplyPostStaggerBreather(currentTime);
        }
    }

    public void LoadBlueprint(BossBlueprintData blueprint, float fallbackPhase2Ratio)
    {
        if (blueprint != null)
        {
            BossBlueprintSanitizer.SanitizeInPlace(blueprint, true);
        }

        _activeBlueprint = blueprint;

        if (_pacingController != null)
        {
            if (_activeBlueprint != null)
            {
                _pacingController.SetPaceMode(_activeBlueprint.paceMode);
            }
            else
            {
                _pacingController.SetPaceMode(BossPaceMode.Normal);
            }
        }

        _compiledRules = _compiler.Compile(blueprint);
        BossRuleData onFightStartRule = _compiler.FindOnFightStartRule(blueprint);
        BossRuleData onEnrageRule = _compiler.FindOnEnrageRule(blueprint);
        _hasEnragedRuleset = HasAnyEnragedRules(_compiledRules);
        _specialTriggers.ConfigureForBlueprint(blueprint, onFightStartRule, onEnrageRule, fallbackPhase2Ratio);
    }

    public void ResetForStop(BossContext context, BossCombatAttackRigs attackRigs)
    {
        _hasLastExecutedCommand = false;
        CancelActiveCommand(context, attackRigs);

        if (_specialTriggers != null)
        {
            _specialTriggers.ResetForStop();
        }

        if (_pacingController != null)
        {
            _pacingController.Reset();
        }

        ResetAllCooldowns();
    }

    public void CancelActiveCommand(BossContext context, BossCombatAttackRigs attackRigs)
    {
        if (_activeCommandCoroutine != null && _coroutineHost != null)
        {
            _coroutineHost.StopCoroutine(_activeCommandCoroutine);
            _activeCommandCoroutine = null;
        }

        if (_activeCommand != null && context != null)
        {
            _activeCommand.Cleanup(context);
        }

        MarkActiveRuleCooldown(context, Time.time);
        _activeConditionalRule = null;
        _applyPostAttackLockoutOnFinish = false;
        _activeCommand = null;
        _activeCommandName = "Idle";
        _isExecutingCommand = false;

        if (context != null)
        {
            context.StopBossAudioLoop();
            context.SetInterruptibleRecovery(false);
            context.SetTelegraphVisualEnabled(false);
            context.SetShockwaveVisualEnabled(false);
            context.SetOuterRingVisualEnabled(false);
        }

        if (attackRigs != null)
        {
            attackRigs.HideAll();
        }
    }

    public bool TriggerManualAttack(
        BossContext context,
        BossCombatAttackRigs attackRigs,
        BossCommandType commandType,
        BossAttackModifier overrideModifier,
        bool applyOverride)
    {
        if (_compiler == null || context == null || _coroutineHost == null || _specialTriggers == null)
        {
            return false;
        }

        BossRuleData ruleData = _specialTriggers.ResolveManualAttackRule(_activeBlueprint, commandType, overrideModifier, applyOverride);
        IBossCommand command = _compiler.CompileCommand(ruleData);
        if (command == null)
        {
            return false;
        }

        CancelActiveCommand(context, attackRigs);
        string displayName = _specialTriggers.FormatManualCommandName(commandType, ruleData.attackModifier);
        StartCompiledCommand(context, null, ruleData.commandType, ruleData.attackModifier, command, displayName);
        return true;
    }

    public bool TryExecuteSpecialMoves(BossContext context, BossCombatAttackRigs attackRigs, bool canConsiderAction)
    {
        if (_specialTriggers == null)
        {
            return false;
        }

        if (_specialTriggers.TryExecutePendingOnEnrageMove(this, _compiler, context, canConsiderAction) == true)
        {
            return true;
        }

        if (_specialTriggers.TryExecutePendingOnFightStartMove(this, _compiler, context, canConsiderAction, IsInNeutralLockout(Time.time)) == true)
        {
            return true;
        }

        if (_specialTriggers.TryExecutePendingHealPunish(this, _compiler, _activeBlueprint, context, attackRigs, canConsiderAction) == true)
        {
            return true;
        }

        return _specialTriggers.HasPendingHealPunish;
    }

    public void EvaluateRules(BossContext context, bool isPhase2, BossSelectionWeights selectionWeights)
    {
        if (_ruleSelector == null || context == null)
        {
            return;
        }

        float currentTime = Time.time;
        bool useEnragedRulesOnly = isPhase2 == true && _hasEnragedRuleset == true;

        ConditionalCommand chosenRule = _ruleSelector.SelectRule(
            _compiledRules,
            context,
            currentTime,
            useEnragedRulesOnly,
            selectionWeights,
            _hasLastExecutedCommand,
            _lastExecutedCommandType
        );

        if (chosenRule != null)
        {
            string displayName = _specialTriggers.ResolveCommandDisplayName(chosenRule.Command);
            StartCompiledCommand(context, chosenRule, chosenRule.CommandType, chosenRule.AttackModifier, chosenRule.Command, displayName);
        }
    }

    public void StartCompiledCommand(
        BossContext context,
        ConditionalCommand conditionalRule,
        BossCommandType commandType,
        BossAttackModifier attackModifier,
        IBossCommand command,
        string displayName)
    {
        _activeConditionalRule = conditionalRule;
        _activeCommandType = commandType;
        _activeAttackModifier = attackModifier;
        _applyPostAttackLockoutOnFinish = true;
        _hasLastExecutedCommand = true;
        _lastExecutedCommandType = commandType;
        _activeCommand = command;
        _activeCommandName = displayName;
        _isExecutingCommand = true;
        _activeCommandCoroutine = _coroutineHost.StartCoroutine(ExecuteCommandRoutine(command, context));
    }

    private IEnumerator ExecuteCommandRoutine(IBossCommand command, BossContext context)
    {
        if (command != null)
        {
            IEnumerator commandRoutine = command.Execute(context);
            if (commandRoutine != null)
            {
                while (commandRoutine.MoveNext() == true)
                {
                    yield return commandRoutine.Current;
                }
            }
        }

        FinalizeFinishedCommand(context);
    }

    private void FinalizeFinishedCommand(BossContext context)
    {
        float finishTime = Time.time;
        float cooldownMultiplier = GetActiveCooldownMultiplier(context);

        MarkActiveRuleCooldown(context, finishTime);

        if (_applyPostAttackLockoutOnFinish == true && _pacingController != null)
        {
            _pacingController.ApplyPostAttackLockout(_activeCommandType, _activeAttackModifier, finishTime, cooldownMultiplier);
        }

        _activeConditionalRule = null;
        _applyPostAttackLockoutOnFinish = false;
        _activeCommand = null;
        _activeCommandName = "Idle";
        _activeCommandCoroutine = null;
        _isExecutingCommand = false;

        if (context != null)
        {
            context.SetInterruptibleRecovery(false);
        }
    }

    private void MarkActiveRuleCooldown(BossContext context, float referenceTime)
    {
        if (_activeConditionalRule == null)
        {
            return;
        }

        _activeConditionalRule.MarkTriggered(referenceTime, GetActiveCooldownMultiplier(context));
    }

    private float GetActiveCooldownMultiplier(BossContext context)
    {
        if (context != null)
        {
            return context.ActiveCooldownMultiplier;
        }

        return 1f;
    }

    private void ResetAllCooldowns()
    {
        if (_compiledRules == null)
        {
            return;
        }

        for (int i = 0; i < _compiledRules.Count; i++)
        {
            ConditionalCommand rule = _compiledRules[i];
            if (rule != null)
            {
                rule.ResetCooldown();
            }
        }
    }

    private bool HasAnyEnragedRules(List<ConditionalCommand> rules)
    {
        if (rules == null)
        {
            return false;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            ConditionalCommand rule = rules[i];
            if (rule != null && rule.RequiredPhase == BossRulePhase.EnragedOnly)
            {
                return true;
            }
        }

        return false;
    }
}
