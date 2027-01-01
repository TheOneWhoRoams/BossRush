using UnityEngine;

public class BossHealPunishMonitor
{
    private const float ReactionDelaySeconds = 0.15f;
    private const float CloseRangeThreshold = 11.0f;
    private const float FocusLensPunishMaxWindup = 1.15f;

    private BossHealPunishMode _mode = BossHealPunishMode.Off;
    private bool _hasPendingPunish;
    private float _pendingTriggerTime;
    private bool _pendingInterruptRecovery;

    public BossHealPunishMode Mode
    {
        get { return _mode; }
    }

    public bool HasPendingPunish
    {
        get { return _hasPendingPunish; }
    }

    public void SetMode(BossHealPunishMode mode)
    {
        _mode = mode;
        Reset();
    }

    public void Reset()
    {
        _hasPendingPunish = false;
        _pendingTriggerTime = 0f;
        _pendingInterruptRecovery = false;
    }

    public void NotifyPlayerHealStarted(
        bool canConsiderPunish,
        bool isExecutingCommand,
        bool isInInterruptibleRecovery,
        float currentTime)
    {
        if (_mode == BossHealPunishMode.Off)
        {
            return;
        }

        if (canConsiderPunish == false)
        {
            return;
        }

        if (_hasPendingPunish == true)
        {
            return;
        }

        if (isExecutingCommand == false)
        {
            _hasPendingPunish = true;
            _pendingTriggerTime = currentTime + ReactionDelaySeconds;
            _pendingInterruptRecovery = false;
            return;
        }

        if (_mode == BossHealPunishMode.Strict && isInInterruptibleRecovery == true)
        {
            _hasPendingPunish = true;
            _pendingTriggerTime = currentTime + ReactionDelaySeconds;
            _pendingInterruptRecovery = true;
        }
    }

    public bool TryConsumePendingPunish(
        BossContext context,
        BossBlueprintData activeBlueprint,
        float currentTime,
        bool canConsiderPunish,
        bool isExecutingCommand,
        bool isInInterruptibleRecovery,
        out bool shouldCancelRecovery,
        out BossRuleData punishRule)
    {
        shouldCancelRecovery = false;
        punishRule = null;

        if (_hasPendingPunish == false)
        {
            return false;
        }

        if (_mode == BossHealPunishMode.Off || canConsiderPunish == false)
        {
            Reset();
            return false;
        }

        if (currentTime < _pendingTriggerTime)
        {
            return false;
        }

        if (isExecutingCommand == true)
        {
            if (_mode == BossHealPunishMode.Strict && _pendingInterruptRecovery == true && isInInterruptibleRecovery == true)
            {
                shouldCancelRecovery = true;
            }
            else
            {
                Reset();
                return false;
            }
        }

        Reset();

        BossCommandType chosenCommand = ResolvePunishCommandType(context, activeBlueprint);
        punishRule = BuildPunishRuleData(activeBlueprint, chosenCommand);
        return true;
    }

    private BossCommandType ResolvePunishCommandType(BossContext context, BossBlueprintData activeBlueprint)
    {
        BossArchetypeId archetype = BossArchetypeId.CorruptedTree;
        if (activeBlueprint != null)
        {
            archetype = activeBlueprint.bossArchetype;
        }

        BossArchetypeDefinition archetypeDef = BossArchetypeCatalog.Get(archetype);
        BossCommandType closeCommand = BossCommandType.VineLashCombo;
        BossCommandType farCommand = BossCommandType.FocusLens;
        if (archetypeDef != null)
        {
            closeCommand = archetypeDef.HealPunishCloseCommand;
            farCommand = archetypeDef.HealPunishFarCommand;
        }

        if (context == null || context.PlayerTransform == null)
        {
            return farCommand;
        }

        Vector3 trunkXZ = context.TrunkCenterXZ;
        Vector3 playerPos = context.PlayerTransform.position;
        float dx = playerPos.x - trunkXZ.x;
        float dz = playerPos.z - trunkXZ.z;
        float horizontalDist = Mathf.Sqrt((dx * dx) + (dz * dz));

        if (horizontalDist < CloseRangeThreshold)
        {
            return closeCommand;
        }

        return farCommand;
    }

    private BossRuleData BuildPunishRuleData(BossBlueprintData activeBlueprint, BossCommandType commandType)
    {
        BossRuleData source = FindMatchingRule(activeBlueprint, commandType);

        BossRuleData rule = new BossRuleData();
        rule.commandType = commandType;

        if (source != null)
        {
            rule.windupDuration = source.windupDuration;
            rule.recoveryDuration = source.recoveryDuration;
            rule.damage = source.damage;
            rule.radius = source.radius;
            rule.poiseDamage = source.poiseDamage;
            rule.knockbackForce = source.knockbackForce;
            rule.knockbackUpwardForce = source.knockbackUpwardForce;
        }
        else if (commandType == BossCommandType.FocusLens)
        {
            rule.windupDuration = FocusLensPunishMaxWindup;
            rule.recoveryDuration = 1.65f;
            rule.damage = 35f;
            rule.radius = 10f;
            rule.poiseDamage = 100f;
            rule.knockbackForce = 14f;
            rule.knockbackUpwardForce = 4f;
        }
        else
        {
            rule.windupDuration = 1.0f;
            rule.recoveryDuration = 1.0f;
            rule.damage = 25f;
            rule.radius = 10f;
            rule.poiseDamage = 90f;
            rule.knockbackForce = 14f;
            rule.knockbackUpwardForce = 4f;
        }

        // Keep Focus Lens heal punish fast enough to catch careless neutral healing inside the 1.5s flask lock
        if (commandType == BossCommandType.FocusLens && rule.windupDuration > FocusLensPunishMaxWindup)
        {
            rule.windupDuration = FocusLensPunishMaxWindup;
        }

        return rule;
    }

    private BossRuleData FindMatchingRule(BossBlueprintData blueprint, BossCommandType commandType)
    {
        if (blueprint == null || blueprint.rules == null)
        {
            return null;
        }

        for (int i = 0; i < blueprint.rules.Count; i++)
        {
            BossRuleData candidate = blueprint.rules[i];
            if (candidate != null && candidate.commandType == commandType)
            {
                return candidate;
            }
        }

        return null;
    }
}
