public class ConditionalCommand
{
    private readonly ICondition _condition;
    private readonly IBossCommand _command;
    private readonly float _cooldownDuration;
    private readonly BossRulePhase _requiredPhase;
    private readonly BossCommandType _commandType;
    private readonly BossAttackModifier _attackModifier;
    private float _nextReadyTime;

    public ICondition Condition
    {
        get { return _condition; }
    }

    public IBossCommand Command
    {
        get { return _command; }
    }

    public float CooldownDuration
    {
        get { return _cooldownDuration; }
    }

    public BossRulePhase RequiredPhase
    {
        get { return _requiredPhase; }
    }

    public BossCommandType CommandType
    {
        get { return _commandType; }
    }

    public BossAttackModifier AttackModifier
    {
        get { return _attackModifier; }
    }

    public ConditionalCommand(ICondition condition, IBossCommand command, float cooldownDuration)
        : this(condition, command, cooldownDuration, BossRulePhase.Always, BossCommandType.RadialShockwave, BossAttackModifier.None)
    {
    }

    public ConditionalCommand(ICondition condition, IBossCommand command, float cooldownDuration, BossRulePhase requiredPhase)
        : this(condition, command, cooldownDuration, requiredPhase, BossCommandType.RadialShockwave, BossAttackModifier.None)
    {
    }

    public ConditionalCommand(
        ICondition condition,
        IBossCommand command,
        float cooldownDuration,
        BossRulePhase requiredPhase,
        BossCommandType commandType,
        BossAttackModifier attackModifier)
    {
        _condition = condition;
        _command = command;
        _requiredPhase = requiredPhase;
        _commandType = commandType;
        _attackModifier = attackModifier;

        if (cooldownDuration < 0f)
        {
            _cooldownDuration = 0f;
        }
        else
        {
            _cooldownDuration = cooldownDuration;
        }

        _nextReadyTime = 0f;
    }

    public bool IsOffCooldown(float currentTime)
    {
        if (currentTime >= _nextReadyTime)
        {
            return true;
        }

        return false;
    }

    public bool CanExecute(BossContext context, float currentTime)
    {
        if (_condition == null)
        {
            return false;
        }

        if (_command == null)
        {
            return false;
        }

        if (IsOffCooldown(currentTime) == false)
        {
            return false;
        }

        if (_requiredPhase == BossRulePhase.EnragedOnly)
        {
            if (context == null || context.IsPhase2 == false)
            {
                return false;
            }
        }

        if (_condition.Evaluate(context) == false)
        {
            return false;
        }

        return true;
    }

    public void MarkTriggered(float currentTime)
    {
        MarkTriggered(currentTime, 1f);
    }

    public void MarkTriggered(float currentTime, float cooldownMultiplier)
    {
        float safeMultiplier = cooldownMultiplier;
        if (safeMultiplier < 0.1f)
        {
            safeMultiplier = 0.1f;
        }

        _nextReadyTime = currentTime + (_cooldownDuration * safeMultiplier);
    }

    public void ResetCooldown()
    {
        _nextReadyTime = 0f;
    }
}
