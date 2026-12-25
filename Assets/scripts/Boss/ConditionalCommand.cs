public class ConditionalCommand
{
    private readonly ICondition _condition;
    private readonly IBossCommand _command;
    private readonly float _cooldownDuration;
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

    public ConditionalCommand(ICondition condition, IBossCommand command, float cooldownDuration)
    {
        _condition = condition;
        _command = command;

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

        if (_condition.Evaluate(context) == false)
        {
            return false;
        }

        return true;
    }

    public void MarkTriggered(float currentTime)
    {
        _nextReadyTime = currentTime + _cooldownDuration;
    }

    public void ResetCooldown()
    {
        _nextReadyTime = 0f;
    }
}
